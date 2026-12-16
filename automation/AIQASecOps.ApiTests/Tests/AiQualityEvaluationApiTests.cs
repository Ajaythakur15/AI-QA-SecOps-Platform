using System.Net;
using System.Text.Json;
using AIQASecOps.ApiTests.Assertions;
using AIQASecOps.ApiTests.Reporting;
using AIQASecOps.ApiTests.TestData;
using NUnit.Framework;

namespace AIQASecOps.ApiTests.Tests;

[TestFixture]
public sealed class AiQualityEvaluationApiTests : BaseApiTest
{
    private const string Endpoint = "/api/ai/quality/evaluate";

    [Test]
    [Category("Api")]
    [ApiTraceability("REQ-LOGIN-001", "AC-001", "TC-014", "Positive", "High")]
    public async Task Evaluate_complete_analysis_returns_scored_contract()
    {
        var response = await Api.PostAsync(Endpoint, RequirementPayloads.Evaluation());
        ApiAssert.Status(response, HttpStatusCode.OK);
        ApiAssert.RequiredProperties(response, "overallScore", "passed", "status", "dimensionScores", "findings", "missingCoverage", "unsupportedClaims", "recommendations", "evaluatedProvider", "evaluationTimestampUtc");
        var root = response.Json!.Value;
        Assert.That(root.GetProperty("overallScore").GetInt32(), Is.InRange(0, 100));
        Assert.That(root.GetProperty("dimensionScores").GetArrayLength(), Is.GreaterThan(0));
        Assert.That(root.GetProperty("evaluatedProvider").GetString(), Is.EqualTo("Curated API test fixture"));
        ApiAssert.ContentType(response, "application/json");
    }

    [Test]
    [Category("Api")]
    [ApiTraceability("REQ-LOGIN-001", "AC-002", "TC-015", "Negative", "High")]
    public async Task Evaluate_missing_negative_boundary_and_security_sections_reports_gaps()
    {
        var response = await Api.PostAsync(Endpoint, RequirementPayloads.Evaluation(includeNegative: false, includeBoundary: false, includeSecurityRisk: false));
        ApiAssert.Status(response, HttpStatusCode.OK);
        var gaps = response.Json!.Value.GetProperty("missingCoverage").EnumerateArray().Select(item => item.GetString()).ToArray();
        Assert.That(gaps, Does.Contain("negativeTestScenarios"));
        Assert.That(gaps, Does.Contain("boundaryTestScenarios"));
        Assert.That(gaps, Does.Contain("securityRisks"));
        Assert.That(response.Json.Value.GetProperty("overallScore").GetInt32(), Is.LessThan(100));
    }

    [Test]
    [Category("Api")]
    [ApiTraceability("REQ-LOGIN-001", "AC-002", "TC-016", "Negative", "Medium")]
    public async Task Evaluate_duplicate_scenarios_are_reported_as_findings()
    {
        var response = await Api.PostAsync(Endpoint, RequirementPayloads.Evaluation(duplicateScenario: true));
        ApiAssert.Status(response, HttpStatusCode.OK);
        var codes = response.Json!.Value.GetProperty("findings").EnumerateArray().Select(item => item.GetProperty("code").GetString()).ToArray();
        Assert.That(codes, Does.Contain("structure.scenario.duplicate"));
    }

    [Test]
    [Category("Api")]
    [ApiTraceability("REQ-LOGIN-001", "AC-003", "TC-017", "Security", "High")]
    public async Task Evaluate_unsupported_explicit_claim_is_classified()
    {
        var response = await Api.PostAsync(Endpoint, RequirementPayloads.Evaluation(unsupportedClaim: true));
        ApiAssert.Status(response, HttpStatusCode.OK);
        var claims = response.Json!.Value.GetProperty("unsupportedClaims").EnumerateArray().ToArray();
        Assert.That(claims, Is.Not.Empty);
        Assert.That(claims.Any(item => item.GetProperty("classification").GetString() == "UnsupportedAssumption"), Is.True);
    }

    [Test]
    [Category("Api")]
    [ApiTraceability("REQ-LOGIN-001", "AC-001", "TC-018", "Regression", "Medium")]
    public async Task Evaluate_score_is_repeatable_for_identical_input()
    {
        var payload = RequirementPayloads.Evaluation();
        var first = await Api.PostAsync(Endpoint, payload);
        var second = await Api.PostAsync(Endpoint, payload);
        ApiAssert.Status(first, HttpStatusCode.OK);
        ApiAssert.Status(second, HttpStatusCode.OK);
        Assert.That(second.Json!.Value.GetProperty("overallScore").GetInt32(), Is.EqualTo(first.Json!.Value.GetProperty("overallScore").GetInt32()));
        var dimensionTotal = first.Json.Value.GetProperty("dimensionScores").EnumerateArray().Sum(item => item.GetProperty("score").GetInt32());
        Assert.That(dimensionTotal, Is.EqualTo(first.Json.Value.GetProperty("overallScore").GetInt32()));
    }

    [Test]
    [Category("Api")]
    [ApiTraceability("REQ-LOGIN-001", "AC-001", "TC-019", "Negative", "High")]
    public async Task Evaluate_missing_analysis_returns_validation_problem()
    {
        var body = new { requirement = RequirementPayloads.Valid(), analysisResult = (object?)null };
        var response = await Api.PostAsync(Endpoint, body);
        ApiAssert.Status(response, HttpStatusCode.BadRequest);
        ApiAssert.ValidationField(response, "analysisResult");
    }
}
