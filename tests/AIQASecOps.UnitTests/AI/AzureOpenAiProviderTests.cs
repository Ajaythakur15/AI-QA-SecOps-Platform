using System.Text.Json;
using System.Text.Json.Serialization;
using AIQASecOps.Application.AI;
using AIQASecOps.Infrastructure.AI.AzureOpenAI;
using AIQASecOps.Infrastructure.AI.OpenAI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Primitives;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace AIQASecOps.UnitTests.AI;

public sealed class AzureOpenAiProviderTests
{
    [Test]
    public async Task AnalyzeRequirementAsync_WhenTransportReturnsStructuredJson_UsesDeploymentName()
    {
        var expected = ValidResult();
        var transport = CreateTransport(new OpenAiTransportResponse(Serialize(expected), false, false));
        var provider = CreateProvider(transport);

        var result = await provider.AnalyzeRequirementAsync(Request(), CancellationToken.None);

        Assert.That(result.RequirementSummary, Is.EqualTo(expected.RequirementSummary));
        await transport.Received(1).CreateStructuredResponseAsync(
            Arg.Any<string>(), Arg.Any<string>(), "qa-deployment", "requirement_intelligence",
            Arg.Any<BinaryData>(), 1200, Arg.Any<CancellationToken>());
    }

    [Test]
    public void AnalyzeRequirementAsync_WhenResponseIsMalformed_ReportsInvalidResponse()
    {
        var provider = CreateProvider(CreateTransport(new OpenAiTransportResponse("{bad", false, false)));

        var exception = Assert.ThrowsAsync<AiProviderException>(async () =>
            await provider.AnalyzeRequirementAsync(Request(), CancellationToken.None));

        Assert.That(exception!.FailureKind, Is.EqualTo(AiProviderFailureKind.InvalidResponse));
    }

    [Test]
    public void AnalyzeRequirementAsync_WhenTransportTimesOut_ReportsTimeout()
    {
        var transport = Substitute.For<IOpenAiResponsesTransport>();
        transport.CreateStructuredResponseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<BinaryData>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromException<OpenAiTransportResponse>(new OperationCanceledException()));

        var exception = Assert.ThrowsAsync<AiProviderException>(async () =>
            await CreateProvider(transport).AnalyzeRequirementAsync(Request(), CancellationToken.None));

        Assert.That(exception!.FailureKind, Is.EqualTo(AiProviderFailureKind.Timeout));
    }

    [Test]
    public void AnalyzeRequirementAsync_WhenAzureConfigurationIsInvalid_FailsClosed()
    {
        var provider = new AzureOpenAiProvider(
            Substitute.For<IOpenAiResponsesTransport>(),
            Options.Create(new AzureOpenAiOptions { Enabled = true }));

        var exception = Assert.ThrowsAsync<AiProviderException>(async () =>
            await provider.AnalyzeRequirementAsync(Request(), CancellationToken.None));

        Assert.That(exception!.FailureKind, Is.EqualTo(AiProviderFailureKind.Configuration));
    }

    [Test]
    public void Transport_WhenAzureIsDisabled_DoesNotCreateClientAndReportsConfigurationFailure()
    {
        var transport = new AzureOpenAiResponsesTransport(Options.Create(new AzureOpenAiOptions()));

        var exception = Assert.ThrowsAsync<AiProviderException>(async () =>
            await transport.CreateStructuredResponseAsync("", "", "", "", BinaryData.FromString("{}"), 1, CancellationToken.None));

        Assert.That(exception!.FailureKind, Is.EqualTo(AiProviderFailureKind.Configuration));
    }
    private static AzureOpenAiProvider CreateProvider(IOpenAiResponsesTransport transport) => new(
        transport,
        Options.Create(new AzureOpenAiOptions
        {
            Enabled = true,
            Endpoint = "https://example.openai.azure.com/openai/v1/",
            DeploymentName = "qa-deployment",
            AuthenticationMode = "ApiKey",
            ApiKey = "test-only-placeholder",
            MaximumOutputTokens = 1200
        }));

    private static IOpenAiResponsesTransport CreateTransport(OpenAiTransportResponse response)
    {
        var transport = Substitute.For<IOpenAiResponsesTransport>();
        transport.CreateStructuredResponseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<BinaryData>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(response));
        return transport;
    }

    private static RequirementIntelligenceRequest Request() => new("Login", "Users can log in", ["Valid users can log in"]);

    private static RequirementIntelligenceResult ValidResult() => new(
        "Users can log in.",
        [new FunctionalRequirement("Valid users can log in", EvidenceBasis.ExplicitFromInput, "Valid users can log in")],
        [], [], [], [], [], [], [], [], true);

    private static string Serialize(RequirementIntelligenceResult value)
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return JsonSerializer.Serialize(value, options);
    }
}

public sealed class AzureOpenAiOptionsValidatorTests
{
    private readonly AzureOpenAiOptionsValidator _validator = new();

    [Test]
    public void Validate_WhenDisabled_AllowsIncompleteSettings()
    {
        var result = _validator.Validate(null, new AzureOpenAiOptions());

        Assert.That(result.Succeeded, Is.True);
    }

    [Test]
    public void Validate_WhenEntraConfigurationIsValid_SucceedsWithoutApiKey()
    {
        var result = _validator.Validate(null, new AzureOpenAiOptions
        {
            Enabled = true,
            Endpoint = "https://example.openai.azure.com/openai/v1/",
            DeploymentName = "gpt4o-prod",
            AuthenticationMode = "EntraId"
        });

        Assert.That(result.Succeeded, Is.True);
    }

    [TestCase("http://example.openai.azure.com/openai/v1/")]
    [TestCase("https://example.openai.azure.com/")]
    public void Validate_WhenEndpointIsNotAzureV1Https_Fails(string endpoint)
    {
        var result = _validator.Validate(null, new AzureOpenAiOptions
        {
            Enabled = true,
            Endpoint = endpoint,
            DeploymentName = "deployment",
            AuthenticationMode = "EntraId"
        });

        Assert.That(result.Failed, Is.True);
    }

    [Test]
    public void Validate_WhenApiKeyModeHasNoKey_Fails()
    {
        var result = _validator.Validate(null, new AzureOpenAiOptions
        {
            Enabled = true,
            Endpoint = "https://example.openai.azure.com/openai/v1/",
            DeploymentName = "deployment",
            AuthenticationMode = "ApiKey"
        });

        Assert.That(result.Failed, Is.True);
        Assert.That(string.Join(" ", result.Failures ?? []), Does.Contain("ApiKey"));
    }

    [Test]
    public void Validate_WhenDeploymentOrTimeoutIsInvalid_Fails()
    {
        var result = _validator.Validate(null, new AzureOpenAiOptions
        {
            Enabled = true,
            Endpoint = "https://example.openai.azure.com/openai/v1/",
            AuthenticationMode = "Unknown",
            RequestTimeoutSeconds = 301
        });

        Assert.That(result.Failed, Is.True);
        Assert.That((result.Failures ?? []).Count(), Is.GreaterThanOrEqualTo(3));
    }
}

public sealed class AiProviderRegistrationTests
{
    [TestCase("AzureOpenAI", typeof(AzureOpenAiProvider))]
    [TestCase("OpenAI", typeof(OpenAiProvider))]
    public void AddRequirementIntelligence_SelectsConfiguredProvider(string providerName, Type expectedType)
    {
        IConfiguration configuration = new DictionaryConfiguration(new Dictionary<string, string?>
        {
            ["AI:Provider"] = providerName,
            ["AI:OpenAI:Enabled"] = "true",
            ["AI:OpenAI:Model"] = "gpt-test",
            ["AI:OpenAI:ApiKey"] = "test-only-placeholder",
            ["AI:AzureOpenAI:Enabled"] = "true",
            ["AI:AzureOpenAI:Endpoint"] = "https://example.openai.azure.com/openai/v1/",
            ["AI:AzureOpenAI:DeploymentName"] = "qa-deployment",
            ["AI:AzureOpenAI:AuthenticationMode"] = "ApiKey",
            ["AI:AzureOpenAI:ApiKey"] = "test-only-placeholder"
        });
        var services = new ServiceCollection();
        services.AddRequirementIntelligence(configuration);

        var registration = services.Last(descriptor =>
            descriptor.ServiceType == typeof(AIQASecOps.Application.Interfaces.IAiProvider));

        Assert.That(registration.ImplementationType, Is.EqualTo(expectedType));
    }
}


internal sealed class DictionaryConfiguration(IDictionary<string, string?> values) : IConfiguration
{
    public string? this[string key]
    {
        get => values.TryGetValue(key, out var value) ? value : null;
        set => values[key] = value;
    }

    public IEnumerable<IConfigurationSection> GetChildren() => [];

    public IChangeToken GetReloadToken() => new CancellationChangeToken(CancellationToken.None);

    public IConfigurationSection GetSection(string key) => throw new NotSupportedException();
}






