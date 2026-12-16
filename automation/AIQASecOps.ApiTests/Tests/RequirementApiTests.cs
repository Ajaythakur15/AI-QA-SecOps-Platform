using System.Net;
using AIQASecOps.ApiTests.Assertions;
using AIQASecOps.ApiTests.Client;
using AIQASecOps.ApiTests.Reporting;
using AIQASecOps.ApiTests.TestData;
using NUnit.Framework;

namespace AIQASecOps.ApiTests.Tests;

[TestFixture]
public sealed class RequirementApiTests : BaseApiTest
{
    private const string Endpoint = "/api/requirements/analyze";

    [Test]
    [Category("Api")]
    [ApiTraceability("REQ-LOGIN-001", "AC-001", "TC-001", "Positive", "High")]
    public async Task Analyze_valid_requirement_returns_response_contract()
    {
        var response = await Api.PostAsync(Endpoint, RequirementPayloads.Valid());
        ApiAssert.Status(response, HttpStatusCode.OK);
        ApiAssert.RequiredProperties(response, "requirementId", "requirementTitle", "acceptanceCriteriaCount", "analysisStatus", "analysisSummary");
        ApiAssert.IntegerProperty(response, "acceptanceCriteriaCount", 3);
        ApiAssert.StringProperty(response, "analysisStatus", "Valid");
        ApiAssert.ContentType(response, "application/json");
        ApiAssert.ResponseTime(response, Settings.ResponseTimeThresholdMilliseconds);
    }

    [Test]
    [Category("Api")]
    [ApiTraceability("REQ-LOGIN-001", "AC-001", "TC-002", "Negative", "High")]
    public async Task Analyze_missing_title_returns_field_validation_problem()
    {
        var body = new { title = (string?)null, description = "A valid description.", acceptanceCriteria = new[] { "A criterion." } };
        var response = await Api.PostAsync(Endpoint, body);
        ApiAssert.Status(response, HttpStatusCode.BadRequest);
        ApiAssert.ValidationField(response, "title");
    }

    [Test]
    [Category("Api")]
    [ApiTraceability("REQ-LOGIN-001", "AC-001", "TC-003", "Negative", "High")]
    public async Task Analyze_missing_description_returns_field_validation_problem()
    {
        var body = new { title = "Missing description", description = (string?)null, acceptanceCriteria = new[] { "A criterion." } };
        var response = await Api.PostAsync(Endpoint, body);
        ApiAssert.Status(response, HttpStatusCode.BadRequest);
        ApiAssert.ValidationField(response, "description");
    }

    [Test]
    [Category("Api")]
    [ApiTraceability("REQ-LOGIN-001", "AC-003", "TC-004", "Boundary", "Medium")]
    public async Task Analyze_empty_acceptance_criteria_is_supported()
    {
        var response = await Api.PostAsync(Endpoint, RequirementPayloads.Valid(criteria: Array.Empty<string?>()));
        ApiAssert.Status(response, HttpStatusCode.OK);
        ApiAssert.IntegerProperty(response, "acceptanceCriteriaCount", 0);
    }

    [Test]
    [Category("Api")]
    [ApiTraceability("REQ-LOGIN-001", "AC-003", "TC-005", "Boundary", "Medium")]
    public async Task Analyze_null_acceptance_criteria_is_normalized_to_empty()
    {
        var body = new { title = "No criteria", description = "A valid description.", acceptanceCriteria = (string[]?)null };
        var response = await Api.PostAsync(Endpoint, body);
        ApiAssert.Status(response, HttpStatusCode.OK);
        ApiAssert.IntegerProperty(response, "acceptanceCriteriaCount", 0);
    }

    [Test]
    [Category("Api")]
    [ApiTraceability("REQ-LOGIN-001", "AC-001", "TC-006", "Boundary", "Medium")]
    public async Task Analyze_maximum_valid_field_limits_are_accepted()
    {
        var criteria = Enumerable.Range(1, 50).Select(index => new string((char)('A' + index % 20), 1000)).ToArray();
        var response = await Api.PostAsync(Endpoint, RequirementPayloads.Valid(new string('T', 200), new string('D', 10_000), criteria));
        ApiAssert.Status(response, HttpStatusCode.OK);
        ApiAssert.IntegerProperty(response, "acceptanceCriteriaCount", 50);
    }

    [Test]
    [Category("Api")]
    [ApiTraceability("REQ-LOGIN-001", "AC-001", "TC-007", "Negative", "High")]
    public async Task Analyze_oversized_title_returns_validation_error()
    {
        var response = await Api.PostAsync(Endpoint, RequirementPayloads.Valid(new string('T', 201)));
        ApiAssert.Status(response, HttpStatusCode.BadRequest);
        ApiAssert.ValidationField(response, "title");
    }

    [Test]
    [Category("Api")]
    [ApiTraceability("REQ-LOGIN-001", "AC-001", "TC-008", "Negative", "High")]
    public async Task Analyze_oversized_description_returns_validation_error()
    {
        var response = await Api.PostAsync(Endpoint, RequirementPayloads.Valid(description: new string('D', 10_001)));
        ApiAssert.Status(response, HttpStatusCode.BadRequest);
        ApiAssert.ValidationField(response, "description");
    }

    [Test]
    [Category("Api")]
    [ApiTraceability("REQ-LOGIN-001", "AC-001", "TC-009", "Negative", "High")]
    public async Task Analyze_more_than_50_acceptance_criteria_returns_validation_error()
    {
        var criteria = Enumerable.Range(1, 51).Select(index => $"Criterion {index}").ToArray();
        var response = await Api.PostAsync(Endpoint, RequirementPayloads.Valid(criteria: criteria));
        ApiAssert.Status(response, HttpStatusCode.BadRequest);
        ApiAssert.ValidationField(response, "acceptanceCriteria");
    }

    [Test]
    [Category("Api")]
    [ApiTraceability("REQ-LOGIN-001", "AC-001", "TC-010", "Security", "High")]
    public async Task Analyze_malformed_json_returns_sanitized_client_error()
    {
        var response = await Api.SendAsync(new ApiRequestBuilder(HttpMethod.Post, Endpoint).WithRawBody("{ broken json", "application/json"));
        ApiAssert.Status(response, HttpStatusCode.BadRequest);
        Assert.That(response.Body, Does.Not.Contain("StackTrace").And.Not.Contain(" at "));
    }

    [Test]
    [Category("Security")]
    [ApiTraceability("REQ-LOGIN-001", "AC-001", "TC-011", "Security", "Medium")]
    public async Task Analyze_unsupported_content_type_is_rejected()
    {
        var response = await Api.SendAsync(new ApiRequestBuilder(HttpMethod.Post, Endpoint).WithRawBody("not json", "text/plain"));
        ApiAssert.Status(response, HttpStatusCode.UnsupportedMediaType);
    }

    [Test]
    [Category("Security")]
    [ApiTraceability("REQ-LOGIN-001", "AC-001", "TC-012", "Security", "High")]
    public async Task Analyze_request_body_above_server_limit_is_rejected()
    {
        var response = await Api.SendAsync(new ApiRequestBuilder(HttpMethod.Post, Endpoint)
            .WithJsonBody(new { title = new string('X', 132 * 1024), description = "body limit", acceptanceCriteria = Array.Empty<string>() }));
        ApiAssert.StatusIn(response, HttpStatusCode.BadRequest, HttpStatusCode.RequestEntityTooLarge);
        Assert.That(response.Body, Does.Not.Contain("StackTrace"));
    }

    [Test]
    [Category("Security")]
    [ApiTraceability("REQ-LOGIN-001", "AC-001", "TC-013", "Security", "Low")]
    public async Task Analyze_route_rejects_unsupported_http_methods()
    {
        foreach (var method in new[] { HttpMethod.Get, HttpMethod.Put, HttpMethod.Patch, HttpMethod.Delete })
        {
            var response = await Api.SendAsync(new ApiRequestBuilder(method, Endpoint));
            ApiAssert.Status(response, HttpStatusCode.MethodNotAllowed);
        }
    }
}
