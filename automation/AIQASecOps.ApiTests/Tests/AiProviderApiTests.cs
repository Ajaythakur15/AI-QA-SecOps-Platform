using System.Net;
using System.Text.Json.Nodes;
using AIQASecOps.ApiTests.Assertions;
using AIQASecOps.ApiTests.Client;
using AIQASecOps.ApiTests.Reporting;
using AIQASecOps.ApiTests.TestData;
using NUnit.Framework;

namespace AIQASecOps.ApiTests.Tests;

[TestFixture]
public sealed class AiProviderApiTests : BaseApiTest
{
    [TestCase("title")]
    [TestCase("description")]
    [TestCase("criterion")]
    [Category("Api")]
    [ApiTraceability("REQ-LOGIN-001", "AC-001", "TC-020", "Negative", "High")]
    public async Task Ai_requirement_analysis_rejects_invalid_input_without_provider_call(string field)
    {
        object body = field switch
        {
            "title" => new { title = " ", description = "A nonempty login description.", acceptanceCriteria = new[] { "A valid criterion." } },
            "description" => new { title = "Login requirement", description = " ", acceptanceCriteria = new[] { "A valid criterion." } },
            _ => new { title = "Login requirement", description = "A valid login description.", acceptanceCriteria = new[] { " " } }
        };
        var response = await Api.PostAsync("/api/ai/requirements/analyze", body);
        ApiAssert.Status(response, HttpStatusCode.BadRequest);
        ApiAssert.ValidationField(response, field == "criterion" ? "acceptanceCriteria" : field);
    }

    [TestCase("requirement")]
    [TestCase("analysisResult")]
    [TestCase("evaluationResult")]
    [Category("Api")]
    [ApiTraceability("REQ-LOGIN-001", "AC-001", "TC-021", "Negative", "High")]
    public async Task Test_design_rejects_missing_required_context_before_provider_call(string field)
    {
        var body = JsonNode.Parse(System.Text.Json.JsonSerializer.Serialize(RequirementPayloads.TestDesign()))!.AsObject();
        body[field] = null;
        var response = await Api.PostAsync("/api/ai/test-design/generate", body);
        ApiAssert.Status(response, HttpStatusCode.BadRequest);
        ApiAssert.ValidationField(response, field);
    }

    [Test]
    [Category("Api")]
    [ApiTraceability("REQ-LOGIN-001", "AC-001", "TC-022", "Security", "High")]
    public async Task Test_design_rejects_empty_criteria_without_provider_call()
    {
        var body = new
        {
            requirement = new { title = "Login", description = "Users can log in.", acceptanceCriteria = Array.Empty<string>() },
            analysisResult = new { }, evaluationResult = new { }
        };
        var response = await Api.PostAsync("/api/ai/test-design/generate", body);
        ApiAssert.Status(response, HttpStatusCode.BadRequest);
        ApiAssert.ValidationField(response, "acceptanceCriteria");
    }

    [Test]
    [Category("OllamaSmoke")]
    [ApiTraceability("REQ-LOGIN-001", "AC-001", "TC-023", "Positive", "High")]
    public async Task Test_design_generation_with_local_ollama_is_opt_in()
    {
        if (!bool.TryParse(Environment.GetEnvironmentVariable("AIQA_API_OLLAMA_SMOKE"), out var enabled) || !enabled)
            Assert.Ignore("Set AIQA_API_OLLAMA_SMOKE=true after confirming the API is configured for the local Ollama provider to run this smoke test.");
        if (!string.Equals(Environment.GetEnvironmentVariable("AIQA_API_EXPECTED_AI_PROVIDER"), "Ollama", StringComparison.Ordinal))
            Assert.Ignore("Set AIQA_API_EXPECTED_AI_PROVIDER=Ollama to confirm this opt-in request targets local Ollama.");

        using var ollama = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        HttpResponseMessage availability;
        try { availability = await ollama.GetAsync("http://localhost:11434/api/tags"); }
        catch (HttpRequestException) { Assert.Ignore("Local Ollama is not available at http://localhost:11434."); return; }
        using (availability)
        {
            if (!availability.IsSuccessStatusCode) Assert.Ignore("Local Ollama tags endpoint did not report availability.");
        }

        var response = await Api.PostAsync("/api/ai/test-design/generate", RequirementPayloads.TestDesign());
        ApiAssert.Status(response, HttpStatusCode.OK);
        ApiAssert.RequiredProperties(response, "requirementSummary", "manualTestCases", "coverageSummary", "traceabilityMatrix", "automationRecommendations", "nUnitCodeSkeletons", "provider", "model");
        ApiAssert.StringProperty(response, "provider", "Ollama");
        var root = response.Json!.Value;
        Assert.That(root.GetProperty("manualTestCases").GetArrayLength(), Is.GreaterThan(0));
        Assert.That(root.GetProperty("coverageSummary").GetProperty("acceptanceCriteriaCount").GetInt32(), Is.EqualTo(3));
    }

    [Test]
    [Category("AiDisabledConfiguration")]
    [ApiTraceability("REQ-LOGIN-001", "AC-001", "TC-024", "Security", "High")]
    public async Task Configured_disabled_ai_provider_returns_sanitized_service_unavailable()
    {
        if (!bool.TryParse(Environment.GetEnvironmentVariable("AIQA_API_EXPECT_AI_DISABLED"), out var confirmed) || !confirmed)
            Assert.Ignore("Set AIQA_API_EXPECT_AI_DISABLED=true only when the target API's selected AI provider is disabled; this test submits a valid request to verify its configured-provider response.");
        var response = await Api.PostAsync("/api/ai/requirements/analyze", RequirementPayloads.Valid());
        ApiAssert.Status(response, HttpStatusCode.ServiceUnavailable);
        Assert.That(response.Body, Does.Not.Contain("ApiKey").And.Not.Contain("OPENAI_API_KEY").And.Not.Contain("StackTrace"));
        Assert.That(response.Json!.Value.GetProperty("detail").GetString(), Does.Not.Contain("secret"));
    }
}
