using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AIQASecOps.Application.AI;
using AIQASecOps.Application.AI.QualityEvaluation;
using AIQASecOps.Application.AI.TestDesign;
using AIQASecOps.Application.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace AIQASecOps.IntegrationTests;

[TestFixture]
public sealed class TestDesignEndpointTests
{
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Environments.Development);
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["AI:Provider"] = "Ollama", ["AI:OpenAI:Enabled"] = "false", ["AI:AzureOpenAI:Enabled"] = "false", ["AI:Ollama:Enabled"] = "false"
            }));
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IAiProvider>();
                services.AddScoped<IAiProvider>(_ => new StubProvider());
            });
        });
        _client = _factory.CreateClient();
    }

    [TearDown]
    public void TearDown() { _client.Dispose(); _factory.Dispose(); }

    [Test]
    public async Task PostGenerate_ValidContext_ReturnsStructuredTraceableDesign()
    {
        var response = await _client.PostAsJsonAsync("/api/ai/test-design/generate", Request());
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(body.GetProperty("manualTestCases").GetArrayLength(), Is.GreaterThan(0));
            Assert.That(body.GetProperty("coverageSummary").GetProperty("acceptanceCriteriaCount").GetInt32(), Is.EqualTo(2));
            Assert.That(body.GetProperty("traceabilityMatrix").GetArrayLength(), Is.EqualTo(2));
            Assert.That(body.GetProperty("provider").GetString(), Is.EqualTo("TestProvider"));
            Assert.That(body.GetProperty("model").GetString(), Is.EqualTo("local-test-model"));
            Assert.That(body.GetProperty("nUnitCodeSkeletons").GetArrayLength(), Is.EqualTo(1));
        });
    }

    [TestCase("requirement")]
    [TestCase("analysisResult")]
    [TestCase("evaluationResult")]
    public async Task PostGenerate_WhenRequiredContextMissing_ReturnsValidationProblem(string field)
    {
        var body = Request();
        if (field == "requirement") body["requirement"] = null;
        if (field == "analysisResult") body["analysisResult"] = null;
        if (field == "evaluationResult") body["evaluationResult"] = null;
        var response = await _client.PostAsJsonAsync("/api/ai/test-design/generate", body);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(problem?.Errors.Keys.Any(key => key.Contains(field, StringComparison.OrdinalIgnoreCase)), Is.True);
        });
    }

    [TestCase("title")]
    [TestCase("description")]
    [TestCase("criterion")]
    public async Task PostGenerate_WhenRequirementFieldIsInvalid_ReturnsFieldValidation(string field)
    {
        var body = Request();
        if (field == "title") body["requirement"] = new { title = " ", description = "Registered users sign in.", acceptanceCriteria = new[] { "A valid registered user can sign in.", "Invalid passwords are rejected." } };
        if (field == "description") body["requirement"] = new { title = "Login", description = " ", acceptanceCriteria = new[] { "A valid registered user can sign in.", "Invalid passwords are rejected." } };
        if (field == "criterion") body["requirement"] = new { title = "Login", description = "Registered users sign in securely.", acceptanceCriteria = new[] { " " } };
        var response = await _client.PostAsJsonAsync("/api/ai/test-design/generate", body);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(problem?.Errors.Keys.Any(key => key.Contains(field == "criterion" ? "acceptanceCriteria" : field, StringComparison.OrdinalIgnoreCase)), Is.True);
        });
    }
    [Test]
    public async Task PostGenerate_WhenProviderFails_ReturnsSanitizedProblemDetails()
    {
        var request = Request();
        request["requirement"] = new { title = "Provider failure", description = "A valid registered user can sign in. Invalid passwords are rejected.", acceptanceCriteria = new[] { "A valid registered user can sign in.", "Invalid passwords are rejected." } };
        var response = await _client.PostAsJsonAsync("/api/ai/test-design/generate", request);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadGateway));
            Assert.That(body, Does.Contain("AI analysis is temporarily unavailable"));
            Assert.That(body, Does.Not.Contain("Exception"));
        });
    }
    [Test]
    public async Task OpenApiDocument_ContainsTestDesignEndpoint()
    {
        var response = await _client.GetAsync("/openapi/v1.json");
        Assert.That(await response.Content.ReadAsStringAsync(), Does.Contain("/api/ai/test-design/generate"));
    }

    private static Dictionary<string, object?> Request() => new()
    {
        ["requirement"] = new { title = "Login", description = "Registered users sign in securely.", acceptanceCriteria = new[] { "A valid registered user can sign in.", "Invalid passwords are rejected." } },
        ["analysisResult"] = Analysis(), ["evaluationResult"] = Evaluation()
    };

    private static RequirementIntelligenceResult Analysis() => new(
        "Registered users sign in securely.", [new FunctionalRequirement("Allow registered login", EvidenceBasis.ExplicitFromInput, "A valid registered user can sign in.")],
        [], [], [new TestScenario("Valid login", "Submit valid credentials.", "Sign-in succeeds.", ScenarioPriority.High)],
        [new TestScenario("Invalid password", "Submit an invalid password.", "Sign-in is rejected.", ScenarioPriority.High)], [], [], [], [], true);

    private static AiQualityEvaluationResult Evaluation() => new(90, true, EvaluationStatus.Passed, [], [], [], [], [], "TestProvider", DateTime.UtcNow);

    private sealed class StubProvider : IAiProvider
    {
        public string ProviderName => "TestProvider";
        public string ModelName => "local-test-model";
        public Task<RequirementIntelligenceResult> AnalyzeRequirementAsync(RequirementIntelligenceRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<TestDesignDraft> GenerateTestDesignAsync(TestDesignProviderRequest request, CancellationToken cancellationToken)
        {
            if (request.Requirement.Title == "Provider failure") return Task.FromException<TestDesignDraft>(new AiProviderException(AiProviderFailureKind.Unavailable));
            return Task.FromResult(new TestDesignDraft(
            "Login users with valid credentials and reject invalid passwords.",
            [new TestCaseDraft("Valid registered user signs in", TestDesignType.Positive, TestDesignPriority.High, ["AC-001"], ["A registered test account is available."], [new TestStepDraft(1, "Submit valid credentials.", "The user is authenticated.")], [], true, TestAutomationType.HttpClientApi, "Stable API behavior is suitable for repeatable verification.", ["Approved test identity fixture"], ["API host and fixture setup"]),
             new TestCaseDraft("Invalid password is rejected", TestDesignType.Negative, TestDesignPriority.High, ["AC-002"], ["A registered test account is available."], [new TestStepDraft(1, "Submit an incorrect password.", "Authentication is rejected.")], [], false, TestAutomationType.ManualOnly, "", [], [])], [], []));
    }
}




}



