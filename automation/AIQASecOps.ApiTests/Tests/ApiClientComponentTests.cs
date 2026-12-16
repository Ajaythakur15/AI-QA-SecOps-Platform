using System.Net;
using System.Text;
using AIQASecOps.ApiTests.Authentication;
using AIQASecOps.ApiTests.Client;
using AIQASecOps.ApiTests.Configuration;
using NUnit.Framework;

namespace AIQASecOps.ApiTests.Tests;

[TestFixture]
public sealed class ApiClientComponentTests
{
    [Test]
    public async Task Request_builder_applies_query_headers_json_and_bearer_authentication()
    {
        // Arrange
        var handler = new CapturingHandler();
        using var http = new HttpClient(handler) { BaseAddress = new Uri("http://localhost:5233/") };
        var settings = Settings();
        var client = new ApiClient(http, settings, new BearerTokenAuthentication("test-only-token"));

        // Act
        var response = await client.SendAsync(new ApiRequestBuilder(HttpMethod.Post, "/probe")
            .WithQueryParameter("name", "login flow")
            .WithHeader("X-Test-Id", "fixture-1")
            .WithJsonBody(new { requirementTitle = "Fixture requirement" }));

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(handler.RequestUri!.Query, Does.Contain("name=login%20flow"));
        Assert.That(handler.Authorization, Is.EqualTo("Bearer test-only-token"));
        Assert.That(handler.TestId, Is.EqualTo("fixture-1"));
        Assert.That(handler.ContentType, Does.StartWith("application/json"));
        Assert.That(handler.RequestBody, Does.Contain("requirementTitle"));
    }

    [Test]
    public void Response_wrapper_handles_malformed_and_empty_json_safely()
    {
        var malformed = ApiResponse.Create(HttpStatusCode.BadRequest, new Dictionary<string, string[]>(), "application/json", "{bad", TimeSpan.FromMilliseconds(3));
        var empty = ApiResponse.Create(HttpStatusCode.NoContent, new Dictionary<string, string[]>(), null, string.Empty, TimeSpan.Zero);
        Assert.Multiple(() =>
        {
            Assert.That(malformed.IsJson, Is.False);
            Assert.That(malformed.SafeDiagnosticBody(), Is.EqualTo("[non-JSON response omitted]"));
            Assert.That(empty.IsJson, Is.False);
            Assert.That(empty.Deserialize<object>(), Is.Null);
        });
    }

    [Test]
    public void Response_redaction_removes_secret_properties_and_values()
    {
        var safe = Reporting.ApiResponseRedactor.Redact("{\"accessToken\":\"never-log-this\",\"password\":\"hidden\",\"status\":\"ok\"}");
        Assert.That(safe, Does.Not.Contain("never-log-this").And.Not.Contain("hidden"));
        Assert.That(safe, Does.Contain("[REDACTED]").And.Contain("ok"));
    }

    [Test]
    public void Test_configuration_reads_environment_overrides_and_rejects_bad_url()
    {
        var values = new Dictionary<string, string?>
        {
            ["AIQA_API_BASE_URL"] = "https://127.0.0.1:7040",
            ["AIQA_API_TIMEOUT_SECONDS"] = "12",
            ["AIQA_API_RESPONSE_THRESHOLD_MS"] = "1800",
            ["AIQA_API_AUTH_MODE"] = "ApiKey",
            ["AIQA_API_KEY"] = "fixture-key",
            ["AIQA_API_KEY_HEADER"] = "X-Test-Key"
        };
        var configured = ApiTestSettings.Load(key => values.GetValueOrDefault(key));
        Assert.Multiple(() =>
        {
            Assert.That(configured.BaseUrl, Is.EqualTo(new Uri("https://127.0.0.1:7040")));
            Assert.That(configured.RequestTimeoutSeconds, Is.EqualTo(12));
            Assert.That(configured.ResponseTimeThresholdMilliseconds, Is.EqualTo(1800));
            Assert.That(configured.AuthenticationMode, Is.EqualTo("ApiKey"));
            Assert.That(configured.ApiKeyHeaderName, Is.EqualTo("X-Test-Key"));
        });
        Assert.Throws<InvalidOperationException>(() => ApiTestSettings.Load(key => key == "AIQA_API_BASE_URL" ? "ftp://example.test" : null));
    }

    private static ApiTestSettings Settings() => new(new Uri("http://localhost:5233"), "Test", 10, 5000, "Anonymous", null, null, "X-API-Key");

    private sealed class CapturingHandler : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }
        public string? Authorization { get; private set; }
        public string? TestId { get; private set; }
        public string? ContentType { get; private set; }
        public string? RequestBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            Authorization = request.Headers.Authorization?.ToString();
            TestId = request.Headers.GetValues("X-Test-Id").FirstOrDefault();
            ContentType = request.Content?.Headers.ContentType?.ToString();
            RequestBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"ok\":true}", Encoding.UTF8, "application/json") };
        }
    }
}
