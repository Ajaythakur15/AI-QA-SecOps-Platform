using System.Net.Http.Json;
using AIQASecOps.ApiTests.Authentication;
using AIQASecOps.ApiTests.Client;
using AIQASecOps.ApiTests.Configuration;
using AIQASecOps.ApiTests.Reporting;
using NUnit.Framework;
using NUnit.Framework.Interfaces;

namespace AIQASecOps.ApiTests;

[NonParallelizable]
public abstract class BaseApiTest
{
    protected ApiTestSettings Settings { get; private set; } = null!;
    protected HttpClient HttpClient { get; private set; } = null!;
    protected ApiClient Api { get; private set; } = null!;

    [OneTimeSetUp]
    public void BeginReport() => ApiRunReporter.BeginRun();

    [SetUp]
    public void CreateClient()
    {
        Settings = ApiTestSettings.Load();
        HttpClient = new HttpClient { BaseAddress = Settings.BaseUrl, Timeout = TimeSpan.FromSeconds(Settings.RequestTimeoutSeconds) };
        Api = new ApiClient(HttpClient, Settings, RequestAuthenticationFactory.Create(Settings));
    }

    [TearDown]
    public async Task RecordTestAndDisposeAsync()
    {
        var result = TestContext.CurrentContext.Result;
        ApiRunReporter.RecordTest(new ApiTestOutcomeRecord(TestContext.CurrentContext.Test.Name, result.Outcome.Status.ToString(), SafeFailure(result.Message), DateTime.UtcNow));
        HttpClient?.Dispose();
        if (Settings is not null) await ApiRunReporter.WriteAsync(Settings);
    }

    private static string? SafeFailure(string? message)
    {
        if (message is null) return null;
        foreach (var secret in new[] { Environment.GetEnvironmentVariable("AIQA_API_BEARER_TOKEN"), Environment.GetEnvironmentVariable("AIQA_API_KEY") })
            if (!string.IsNullOrEmpty(secret)) message = message.Replace(secret, "[REDACTED]", StringComparison.Ordinal);
        return ApiResponseRedactor.Redact(System.Text.Json.JsonSerializer.Serialize(new { message }));
    }
}
