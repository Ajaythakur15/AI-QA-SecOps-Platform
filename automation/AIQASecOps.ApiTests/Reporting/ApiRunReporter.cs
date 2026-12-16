using System.Collections.Concurrent;
using System.Xml.Linq;
using AIQASecOps.ApiTests.Configuration;

namespace AIQASecOps.ApiTests.Reporting;

public static class ApiRunReporter
{
    private static ConcurrentQueue<ApiRequestRecord> _requests = new();
    private static ConcurrentQueue<ApiTestOutcomeRecord> _tests = new();
    private static DateTime _startedAtUtc;
    private static string _runId = "";

    public static void BeginRun()
    {
        _requests = new ConcurrentQueue<ApiRequestRecord>();
        _tests = new ConcurrentQueue<ApiTestOutcomeRecord>();
        _startedAtUtc = DateTime.UtcNow;
        _runId = $"api-{_startedAtUtc:yyyyMMddTHHmmssfffZ}-{Guid.NewGuid():N}";
    }
    public static void RecordRequest(ApiRequestRecord record) => _requests.Enqueue(record);
    public static void RecordTest(ApiTestOutcomeRecord record) => _tests.Enqueue(record);

    public static async Task<string> WriteAsync(ApiTestSettings settings)
    {
        var directory = Path.Combine(FindRepositoryRoot(), "test-results", "api-tests");
        Directory.CreateDirectory(directory);
        var summary = new ApiTestRunSummary(_runId, settings.EnvironmentName, settings.BaseUrl.GetLeftPart(UriPartial.Authority), _startedAtUtc,
            _tests.ToArray(), _requests.ToArray());
        var jsonPath = Path.Combine(directory, $"{_runId}.json");
        await File.WriteAllTextAsync(jsonPath, System.Text.Json.JsonSerializer.Serialize(summary, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));

        var tests = summary.Tests;
        var failed = tests.Count(item => item.Outcome is "Failed" or "Error");
        var skipped = tests.Count(item => item.Outcome is "Skipped" or "Ignored" or "Inconclusive");
        var xml = new XDocument(new XElement("test-run",
            new XAttribute("id", _runId), new XAttribute("name", "AIQASecOps API automation"), new XAttribute("result", failed == 0 ? "Passed" : "Failed"),
            new XAttribute("total", tests.Count), new XAttribute("passed", tests.Count - failed - skipped), new XAttribute("failed", failed), new XAttribute("skipped", skipped),
            new XAttribute("start-time", _startedAtUtc.ToString("O")), new XAttribute("end-time", DateTime.UtcNow.ToString("O")),
            new XElement("test-cases", tests.Select(item => new XElement("test-case",
                new XAttribute("name", item.TestName), new XAttribute("result", item.Outcome),
                item.SafeFailureMessage is null ? null : new XElement("failure", new XElement("message", item.SafeFailureMessage)))))));
        var xmlPath = Path.Combine(directory, $"{_runId}.nunit.xml");
        xml.Save(xmlPath);
        return jsonPath;
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AIQASecOps.sln"))) directory = directory.Parent;
        return directory?.FullName ?? AppContext.BaseDirectory;
    }
}
