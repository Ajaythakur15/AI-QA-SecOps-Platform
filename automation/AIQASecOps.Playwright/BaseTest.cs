using AIQASecOps.Playwright.Configuration;
using AIQASecOps.Playwright.Fixtures;
using AIQASecOps.Playwright.Infrastructure;
using Microsoft.Playwright;
using NUnit.Framework;
using NUnit.Framework.Interfaces;

namespace AIQASecOps.Playwright;

[NonParallelizable]
public abstract class BaseTest
{
    private IPlaywright? _playwright;
    private IBrowser? _browser;
    private IBrowserContext? _context;
    private LoginTestFixture? _fixture;
    private IPage? _page;
    private string? _tracePath;
    private string? _screenshotPath;
    private string? _recordPath;
    private bool _traceStarted;
    private string? _capturedScreenshotPath;
    private string? _capturedTracePath;

    protected PlaywrightSettings Settings { get; private set; } = null!;
    protected IPage Page => _page ?? throw new InvalidOperationException("The test page is not initialized.");
    protected string BrowserName => Settings.Browser;

    [SetUp]
    public async Task SetUpAsync()
    {
        Settings = PlaywrightSettings.Load();
        if (Settings.BaseUrl is null)
        {
            _fixture = await LoginTestFixture.StartAsync();
            Settings = Settings with { BaseUrl = _fixture.BaseUrl };
        }
        _playwright = await Microsoft.Playwright.Playwright.CreateAsync();
        _browser = await BrowserFactory.LaunchAsync(_playwright, Settings);
        _context = await BrowserContextFactory.CreateAsync(_browser, Settings);
        _context.SetDefaultTimeout(Settings.TimeoutMilliseconds);
        _page = await _context.NewPageAsync();
        await _context.Tracing.StartAsync(new TracingStartOptions
        {
            Screenshots = false,
            Snapshots = false,
            Sources = false
        });
        _traceStarted = true;
        var (_, stem) = TestArtifacts.CreateTestPath(TestContext.CurrentContext.Test.MethodName ?? TestContext.CurrentContext.Test.Name);
        _recordPath = Path.Combine(TestArtifacts.RootDirectory, DateTime.UtcNow.ToString("yyyyMMdd"), stem + ".json");
        _screenshotPath = Path.ChangeExtension(_recordPath, ".png");
        _tracePath = Path.ChangeExtension(_recordPath, ".zip");
    }

    [TearDown]
    public async Task TearDownAsync()
    {
        var result = TestContext.CurrentContext.Result;
        var failed = result.Outcome.Status is TestStatus.Failed;
        string? safeError = Sanitize(result.Message);
        string? screenshot = null;
        string? trace = null;
        try
        {
            if (failed)
            {
                var artifacts = await CaptureDiagnosticsAsync();
                screenshot = artifacts.Screenshot;
                trace = artifacts.Trace;
            }
            var metadata = TestArtifacts.GetMetadata(this, TestContext.CurrentContext.Test.MethodName);
            if (metadata is not null && _recordPath is not null)
            {
                var record = new TestExecutionRecord(metadata.ManualTestCaseId, metadata.AcceptanceCriteriaIds,
                    metadata.AutomationCandidateReference, TestContext.CurrentContext.Test.MethodName ?? "unknown",
                    result.Outcome.Status.ToString(), Settings.Browser, safeError, screenshot ?? _capturedScreenshotPath, trace ?? _capturedTracePath);
                await TestArtifacts.WriteRecordAsync(record, _recordPath);
            }

            if (failed)
                TestContext.Progress.WriteLine($"Playwright test failed: {TestContext.CurrentContext.Test.Name}; browser={Settings.Browser}; screenshot={screenshot ?? "not captured"}; trace={trace ?? "not captured"}; error={safeError ?? "unavailable"}");
        }
        finally
        {
            if (_context is not null) await _context.DisposeAsync();
            if (_browser is not null) await _browser.DisposeAsync();
            _playwright?.Dispose();
            if (_fixture is not null) await _fixture.DisposeAsync();
        }
    }

    protected Task<(string? Screenshot, string? Trace)> CaptureDiagnosticsForVerificationAsync() => CaptureDiagnosticsAsync();

    private async Task<(string? Screenshot, string? Trace)> CaptureDiagnosticsAsync()
    {
        string? screenshot = null;
        string? trace = null;
        if (_page is not null && Settings.CaptureScreenshotOnFailure && _screenshotPath is not null)
        {
            try { await _page.Locator("input[type='password']").FillAsync(string.Empty, new() { Timeout = 1000 }); } catch { }
            try
            {
                await _page.ScreenshotAsync(new PageScreenshotOptions
                {
                    Path = _screenshotPath,
                    FullPage = true,
                    Mask = [_page.Locator("input[type='password']")],
                    MaskColor = "#000000"
                });
                screenshot = _screenshotPath;
                _capturedScreenshotPath = screenshot;
            }
            catch (PlaywrightException) { }
        }

        if (_traceStarted && _context is not null && Settings.CaptureTraceOnFailure && _tracePath is not null)
        {
            await _context.Tracing.StopAsync(new TracingStopOptions { Path = _tracePath });
            TraceArchiveRedactor.RedactInPlace(_tracePath, LoginTestData.ValidPassword, LoginTestData.InvalidPassword);
            _traceStarted = false;
            trace = _tracePath;
            _capturedTracePath = trace;
        }
        return (screenshot, trace);
    }
    private static string? Sanitize(string? value)
    {
        if (value is null) return null;
        return value.Replace(LoginTestData.ValidPassword, "[REDACTED]", StringComparison.Ordinal)
            .Replace(LoginTestData.InvalidPassword, "[REDACTED]", StringComparison.Ordinal);
    }
}




