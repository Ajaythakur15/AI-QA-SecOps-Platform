using AIQASecOps.Playwright.Configuration;
using NUnit.Framework;

namespace AIQASecOps.Playwright.Tests;

public sealed class ConfigurationTests
{
    [Test]
    public void Environment_variables_override_safe_defaults()
    {
        // Arrange
        var values = new Dictionary<string, string?>
        {
            ["AIQA_PLAYWRIGHT_BROWSER"] = "firefox",
            ["AIQA_PLAYWRIGHT_HEADLESS"] = "false",
            ["AIQA_PLAYWRIGHT_TIMEOUT_MS"] = "5000",
            ["AIQA_PLAYWRIGHT_SCREENSHOTS"] = "false",
            ["AIQA_PLAYWRIGHT_TRACES"] = "true",
            ["AIQA_PLAYWRIGHT_BASE_URL"] = "http://127.0.0.1:5010"
        };

        // Act
        var settings = PlaywrightSettings.Load(key => values.GetValueOrDefault(key));

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(settings.Browser, Is.EqualTo("firefox"));
            Assert.That(settings.Headless, Is.False);
            Assert.That(settings.TimeoutMilliseconds, Is.EqualTo(5000));
            Assert.That(settings.CaptureScreenshotOnFailure, Is.False);
            Assert.That(settings.CaptureTraceOnFailure, Is.True);
            Assert.That(settings.BaseUrl, Is.EqualTo("http://127.0.0.1:5010"));
        });
    }

    [Test]
    public void Invalid_browser_override_is_rejected()
    {
        Assert.Throws<InvalidOperationException>(() => PlaywrightSettings.Load(key => key == "AIQA_PLAYWRIGHT_BROWSER" ? "edge" : null));
    }
}
