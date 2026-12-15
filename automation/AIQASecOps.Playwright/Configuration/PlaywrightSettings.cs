using System.Text.Json;
using Microsoft.Playwright;

namespace AIQASecOps.Playwright.Configuration;

public sealed record PlaywrightSettings(
    string? BaseUrl,
    string Browser,
    bool Headless,
    int TimeoutMilliseconds,
    bool CaptureScreenshotOnFailure,
    bool CaptureTraceOnFailure,
    bool CaptureTraceOnSuccess)
{
    public static PlaywrightSettings Load(Func<string, string?>? getEnvironmentVariable = null)
    {
        getEnvironmentVariable ??= Environment.GetEnvironmentVariable;
        var settingsPath = Path.Combine(AppContext.BaseDirectory, "playwright.settings.json");
        using var document = JsonDocument.Parse(File.ReadAllText(settingsPath));
        var root = document.RootElement;
        var baseUrl = NonEmpty(getEnvironmentVariable("AIQA_PLAYWRIGHT_BASE_URL"));
        var browser = NonEmpty(getEnvironmentVariable("AIQA_PLAYWRIGHT_BROWSER"))
            ?? root.GetProperty("browser").GetString()!;
        if (browser is not ("chromium" or "firefox" or "webkit"))
            throw new InvalidOperationException("AIQA_PLAYWRIGHT_BROWSER must be chromium, firefox, or webkit.");

        var timeout = ReadInt(getEnvironmentVariable("AIQA_PLAYWRIGHT_TIMEOUT_MS"),
            root.GetProperty("timeoutMilliseconds").GetInt32());
        if (timeout is < 100 or > 120_000)
            throw new InvalidOperationException("AIQA_PLAYWRIGHT_TIMEOUT_MS must be between 100 and 120000.");

        return new PlaywrightSettings(
            baseUrl,
            browser,
            ReadBool(getEnvironmentVariable("AIQA_PLAYWRIGHT_HEADLESS"), root.GetProperty("headless").GetBoolean()),
            timeout,
            ReadBool(getEnvironmentVariable("AIQA_PLAYWRIGHT_SCREENSHOTS"), root.GetProperty("captureScreenshotOnFailure").GetBoolean()),
            ReadBool(getEnvironmentVariable("AIQA_PLAYWRIGHT_TRACES"), root.GetProperty("captureTraceOnFailure").GetBoolean()),
            root.GetProperty("captureTraceOnSuccess").GetBoolean());
    }

    private static string? NonEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static int ReadInt(string? value, int fallback) => value is null ? fallback :
        int.TryParse(value, out var parsed) ? parsed : throw new InvalidOperationException("AIQA_PLAYWRIGHT_TIMEOUT_MS must be an integer.");
    private static bool ReadBool(string? value, bool fallback) => value is null ? fallback :
        bool.TryParse(value, out var parsed) ? parsed : throw new InvalidOperationException("Playwright boolean environment overrides must be true or false.");
}

