using System.Net;
using System.Net.Http.Json;
using System.Text;
using AIQASecOps.Application.Interfaces;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace AIQASecOps.IntegrationTests;

[TestFixture]
public sealed class RequirementAnalysisEndpointTests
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
    public async Task PostAnalyze_ValidRequest_ReturnsOkAndExpectedResponseContract()
    {
        var response = await _client.PostAsJsonAsync("/api/requirements/analyze", ValidRequest());
        var body = await response.Content.ReadFromJsonAsync<AnalyzeResponse>();

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(body, Is.Not.Null);
            Assert.That(body!.RequirementId, Is.Not.EqualTo(Guid.Empty));
            Assert.That(body.RequirementTitle, Is.EqualTo("User Login"));
            Assert.That(body.AcceptanceCriteriaCount, Is.EqualTo(2));
            Assert.That(body.AnalysisStatus, Is.EqualTo("Valid"));
            Assert.That(body.AnalysisSummary, Does.Contain("2 acceptance criteria"));
        });
    }

    [Test]
    public async Task PostAnalyze_MissingTitle_ReturnsFieldValidationProblem()
    {
        var response = await _client.PostAsJsonAsync("/api/requirements/analyze", new { title = " ", description = "Description" });
        await AssertValidationField(response, "title");
    }

    [Test]
    public async Task PostAnalyze_MissingDescription_ReturnsFieldValidationProblem()
    {
        var response = await _client.PostAsJsonAsync("/api/requirements/analyze", new { title = "Title", description = "" });
        await AssertValidationField(response, "description");
    }

    [Test]
    public async Task PostAnalyze_TitleOver200Characters_ReturnsFieldValidationProblem()
    {
        var response = await _client.PostAsJsonAsync("/api/requirements/analyze", ValidRequest(title: new string('T', 201)));
        await AssertValidationField(response, "title");
    }

    [Test]
    public async Task PostAnalyze_DescriptionOver10000Characters_ReturnsFieldValidationProblem()
    {
        var response = await _client.PostAsJsonAsync("/api/requirements/analyze", ValidRequest(description: new string('D', 10001)));
        await AssertValidationField(response, "description");
    }

    [Test]
    public async Task PostAnalyze_MoreThan50Criteria_ReturnsFieldValidationProblem()
    {
        var response = await _client.PostAsJsonAsync("/api/requirements/analyze", ValidRequest(criteria: Enumerable.Repeat("Criterion", 51).ToArray()));
        await AssertValidationField(response, "acceptanceCriteria");
    }

    [Test]
    public async Task PostAnalyze_CriterionOver1000Characters_ReturnsIndexedFieldValidationProblem()
    {
        var response = await _client.PostAsJsonAsync("/api/requirements/analyze", ValidRequest(criteria: [new string('C', 1001)]));
        await AssertValidationField(response, "acceptanceCriteria[0]");
    }

    [Test]
    public async Task PostAnalyze_MalformedJson_ReturnsSanitizedBadRequestProblem()
    {
        using var content = new StringContent("{\"title\":", Encoding.UTF8, "application/json");
        var response = await _client.PostAsync("/api/requirements/analyze", content);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(problem?.Title, Is.Not.Empty);
            Assert.That(problem?.Detail, Does.Not.Contain("JsonException"));
            Assert.That(problem?.Extensions.ContainsKey("traceId"), Is.True);
        });
    }

    [Test]
    public async Task PostAnalyze_NullCriteria_IsAcceptedAsEmptyCollection()
    {
        var response = await _client.PostAsJsonAsync("/api/requirements/analyze", new { title = "Title", description = "Description", acceptanceCriteria = (string[]?)null });
        var body = await response.Content.ReadFromJsonAsync<AnalyzeResponse>();

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(body?.AcceptanceCriteriaCount, Is.Zero);
        });
    }

    [Test]
    public async Task PostAnalyze_ResolvesUseCaseAndExecutesEndpoint()
    {
        using var scope = _factory.Services.CreateScope();
        Assert.That(scope.ServiceProvider.GetRequiredService<IRequirementAnalysisUseCase>(), Is.Not.Null);

        var response = await _client.PostAsJsonAsync("/api/requirements/analyze", ValidRequest());
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task PostAiAnalyze_WithoutCredentials_ReturnsSanitizedServiceUnavailable()
    {
        var response = await _client.PostAsJsonAsync("/api/ai/requirements/analyze", ValidRequest());
        var body = await response.Content.ReadAsStringAsync();

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.ServiceUnavailable));
            Assert.That(body, Does.Contain("AI analysis is not configured"));
            Assert.That(body, Does.Not.Contain("OPENAI_API_KEY"));
            Assert.That(body, Does.Not.Contain("stackTrace"));
        });
    }

    [Test]
    public async Task OpenApiDocument_ContainsAiRequirementIntelligenceEndpoint()
    {
        var response = await _client.GetAsync("/openapi/v1.json");
        var document = await response.Content.ReadAsStringAsync();

        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            Assert.That(document, Does.Contain("/api/ai/requirements/analyze"));
            Assert.That(document, Does.Contain("/api/requirements/analyze"));
        });
    }

    private static object ValidRequest(string title = "User Login", string description = "Users can log in securely.", string[]? criteria = null) => new
    {
        title,
        description,
        acceptanceCriteria = criteria ?? ["Valid users can log in.", "Invalid credentials are rejected."]
    };

    private static async Task AssertValidationField(HttpResponseMessage response, string expectedField)
    {
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Multiple(() =>
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(problem, Is.Not.Null);
            Assert.That(problem!.Errors.ContainsKey(expectedField), Is.True, $"Expected validation error for '{expectedField}'.");
            Assert.That(problem.Errors[expectedField], Is.Not.Empty);
        });
    }

    private sealed record AnalyzeResponse(Guid RequirementId, string RequirementTitle, int AcceptanceCriteriaCount, string AnalysisStatus, string AnalysisSummary);
}


