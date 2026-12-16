using System.Text.Json;
using System.Text.Json.Serialization;
using AIQASecOps.Application.AI;
using AIQASecOps.Application.Interfaces;
using AIQASecOps.Infrastructure.AI.OpenAI;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace AIQASecOps.UnitTests.AI;

public sealed class OpenAiProviderTests
{
    [Test]
    public async Task AnalyzeRequirementAsync_WhenTransportReturnsStructuredJson_DeserializesResult()
    {
        var expected = ValidResult();
        var transport = Substitute.For<IOpenAiResponsesTransport>();
        transport.CreateStructuredResponseAsync(
                Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<BinaryData>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new OpenAiTransportResponse(Serialize(expected), false, false)));
        var provider = CreateProvider(transport);

        var result = await provider.AnalyzeRequirementAsync(Request(), CancellationToken.None);

        Assert.That(result.FunctionalRequirements, Has.Count.EqualTo(1));
        await transport.Received(1).CreateStructuredResponseAsync(
            Arg.Is<string>(instructions => instructions.Contains("Do not invent", StringComparison.Ordinal)),
            Arg.Any<string>(), "gpt-test", "requirement_intelligence", Arg.Any<BinaryData>(), 1000, Arg.Any<CancellationToken>());
    }

    [Test]
    public void AnalyzeRequirementAsync_WhenTransportReturnsMalformedJson_ReportsInvalidResponse()
    {
        var provider = CreateProvider(Returning(new OpenAiTransportResponse("not-json", false, false)));

        var exception = Assert.ThrowsAsync<AiProviderException>(async () => await provider.AnalyzeRequirementAsync(Request(), CancellationToken.None));

        Assert.That(exception!.FailureKind, Is.EqualTo(AiProviderFailureKind.InvalidResponse));
    }

    [Test]
    public void AnalyzeRequirementAsync_WhenTransportTimesOut_ReportsTimeout()
    {
        var transport = Substitute.For<IOpenAiResponsesTransport>();
        transport.CreateStructuredResponseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<BinaryData>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromException<OpenAiTransportResponse>(new OperationCanceledException()));
        var provider = CreateProvider(transport);

        var exception = Assert.ThrowsAsync<AiProviderException>(async () => await provider.AnalyzeRequirementAsync(Request(), CancellationToken.None));

        Assert.That(exception!.FailureKind, Is.EqualTo(AiProviderFailureKind.Timeout));
    }

    [Test]
    public void AnalyzeRequirementAsync_WhenTransportFails_ReportsProviderFailure()
    {
        var transport = Substitute.For<IOpenAiResponsesTransport>();
        transport.CreateStructuredResponseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<BinaryData>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromException<OpenAiTransportResponse>(new HttpRequestException("private transport details")));
        var provider = CreateProvider(transport);

        var exception = Assert.ThrowsAsync<AiProviderException>(async () => await provider.AnalyzeRequirementAsync(Request(), CancellationToken.None));

        Assert.That(exception!.FailureKind, Is.EqualTo(AiProviderFailureKind.Unavailable));
        Assert.That(exception.Message, Does.Not.Contain("private transport details"));
    }

    [Test]
    public void AnalyzeRequirementAsync_WhenModelRefuses_ReportsRefusal()
    {
        var provider = CreateProvider(Returning(new OpenAiTransportResponse(null, true, false)));

        var exception = Assert.ThrowsAsync<AiProviderException>(async () => await provider.AnalyzeRequirementAsync(Request(), CancellationToken.None));

        Assert.That(exception!.FailureKind, Is.EqualTo(AiProviderFailureKind.Refusal));
    }

    [Test]
    public void AnalyzeRequirementAsync_WhenResponseIsIncomplete_ReportsIncomplete()
    {
        var provider = CreateProvider(Returning(new OpenAiTransportResponse("", false, true)));

        var exception = Assert.ThrowsAsync<AiProviderException>(async () => await provider.AnalyzeRequirementAsync(Request(), CancellationToken.None));

        Assert.That(exception!.FailureKind, Is.EqualTo(AiProviderFailureKind.Incomplete));
    }

    [Test]
    public void AnalyzeRequirementAsync_WhenCallerCancels_PropagatesCancellation()
    {
        using var source = new CancellationTokenSource();
        var transport = Substitute.For<IOpenAiResponsesTransport>();
        transport.CreateStructuredResponseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<BinaryData>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                source.Cancel();
                return Task.FromCanceled<OpenAiTransportResponse>(source.Token);
            });
        var provider = CreateProvider(transport);

        Assert.CatchAsync<OperationCanceledException>(async () => await provider.AnalyzeRequirementAsync(Request(), source.Token));
    }

    [Test]
    public void AnalyzeRequirementAsync_WhenProviderIsDisabled_FailsClosedOnUse()
    {
        var provider = new OpenAiProvider(
            Substitute.For<IOpenAiResponsesTransport>(),
            Options.Create(new OpenAiProviderOptions { Enabled = false }));

        var exception = Assert.ThrowsAsync<AiProviderException>(async () =>
            await provider.AnalyzeRequirementAsync(Request(), CancellationToken.None));

        Assert.That(exception!.FailureKind, Is.EqualTo(AiProviderFailureKind.Configuration));
    }
    private static OpenAiProvider CreateProvider(IOpenAiResponsesTransport transport) => new(
        transport,
        Options.Create(new OpenAiProviderOptions
        {
            Enabled = true,
            Model = "gpt-test",
            ApiKey = "test-only-placeholder",
            RequestTimeoutSeconds = 15,
            MaximumOutputTokens = 1000
        }));

    private static IOpenAiResponsesTransport Returning(OpenAiTransportResponse response)
    {
        var transport = Substitute.For<IOpenAiResponsesTransport>();
        transport.CreateStructuredResponseAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<BinaryData>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(response));
        return transport;
    }

    private static RequirementIntelligenceRequest Request() => new("Login", "Users can log in", ["Valid users are accepted"]);

    private static RequirementIntelligenceResult ValidResult() => new(
        "Users can log in.",
        [new FunctionalRequirement("Valid users can log in", EvidenceBasis.SuggestionForReview, "")],
        [], [],
        [new TestScenario("Positive", "Test valid user", "User is logged in", ScenarioPriority.High)],
        [], [], [], [], [], true);

    private static string Serialize(RequirementIntelligenceResult value)
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return JsonSerializer.Serialize(value, options);
    }
}
