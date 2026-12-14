using System.Net;
using System.Net.Http.Json;
using AIQASecOps.Api.Contracts;
using AIQASecOps.Application.AI;
using AIQASecOps.Application.AI.QualityEvaluation;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace AIQASecOps.IntegrationTests;

[TestFixture]
public sealed class AiQualityEvaluationEndpointTests
{
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    [SetUp]
    public void SetUp()
    {
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(Environments.Development);
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["AI:Provider"] = "Ollama",
                    ["AI:OpenAI:Enabled"] = "false",
                    ["AI:AzureOpenAI:Enabled"] = "false",
                    ["AI:Ollama:Enabled"] = "false"
                }));
        });
        _client = _factory.CreateClient();
    }

    [TearDown]
    public void TearDown()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Test]
    public async Task PostEvaluate_ValidRequirementAndAnalysis_ReturnsEvaluationWithoutCallingProvider()
    {
        var response = await _client.PostAsJsonAsync("/api/ai/quality/evaluate", ValidRequest());
        var body = await response.Content.ReadFromJsonAsync<AiQualityEvaluationResult>();

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(body, Is.Not.Null);
            Assert.That(body!.OverallScore, Is.InRange(0, 100));
            Assert.That(body.DimensionScores.Sum(item => item.MaximumScore), Is.EqualTo(100));
            Assert.That(body.EvaluatedProvider, Is.EqualTo("Ollama"));
            Assert.That(body.Recommendations.Any(item => item.Code == "evaluation.human_review"), Is.True);
        });
    }

    [Test]
    public async Task PostEvaluate_WhenTitleIsMissing_ReturnsFieldValidationProblem()
    {
        var request = ValidRequest() with
        {
            Requirement = new AnalyzeRequirementRequest(" ", "A valid description", ["One criterion"])
        };
        var response = await _client.PostAsJsonAsync("/api/ai/quality/evaluate", request);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(problem?.Errors.ContainsKey("title"), Is.True);
        });
    }

    [Test]
    public async Task PostEvaluate_WhenAnalysisResultIsMissing_ReturnsValidationProblem()
    {
        var request = ValidRequest() with { AnalysisResult = null };
        var response = await _client.PostAsJsonAsync("/api/ai/quality/evaluate", request);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(problem?.Errors.ContainsKey("analysisResult"), Is.True);
        });
    }

    [Test]
    public async Task OpenApiDocument_ContainsQualityEvaluationEndpoint()
    {
        var response = await _client.GetAsync("/openapi/v1.json");
        var document = await response.Content.ReadAsStringAsync();

        Assert.That(document, Does.Contain("/api/ai/quality/evaluate"));
    }

    private static AiQualityEvaluationApiRequest ValidRequest() => new(
        new AnalyzeRequirementRequest("User Login Security", "Registered users can log in with valid credentials. Invalid passwords are rejected. Password values must never be returned in API responses or logs. Repeated unsuccessful login attempts are a security risk.",
        [
            "Registered users can log in with valid credentials.",
            "Invalid passwords are rejected.",
            "Password values must never be returned in API responses."
        ]),
        new RequirementIntelligenceResult(
            "Registered users can log in with valid credentials while password values remain private.",
            [new FunctionalRequirement("Accept valid credentials", EvidenceBasis.ExplicitFromInput, "Registered users can log in with valid credentials.")],
            [new RequirementAmbiguity("Retry policy is unspecified", "Threshold and time window are not provided.")],
            ["What retry threshold and time window should apply?"],
            [new TestScenario("Valid login", "Registered user submits valid credentials.", "Login succeeds.", ScenarioPriority.High)],
            [new TestScenario("Invalid password", "Incorrect password is submitted.", "Login is rejected.", ScenarioPriority.High)],
            [new TestScenario("Empty credentials", "Empty username and password are submitted.", "Request is rejected.", ScenarioPriority.Medium)],
            [],
            [new RiskAssessment("Credential disclosure can compromise accounts.", RiskClassification.High)],
            [new AutomationCandidate("Login API", "Verify response and credential secrecy.")],
            true),
        "Ollama");
}
