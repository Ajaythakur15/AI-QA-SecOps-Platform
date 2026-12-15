using System.IO.Compression;
using System.Text;
using AIQASecOps.Playwright.Fixtures;
using AIQASecOps.Playwright.Infrastructure;
using AIQASecOps.Playwright.Pages;
using NUnit.Framework;

namespace AIQASecOps.Playwright.Tests;

public sealed class DiagnosticCaptureTests : BaseTest
{
    [Test]
    [PlaywrightTraceability("TC-002", "TC-002: Playwright UI candidate", "AC-002")]
    public async Task Failure_diagnostics_create_screenshot_and_redacted_trace()
    {
        // Arrange: execute a failed login, then enter the fixture password so the trace contains a value to redact.
        var login = new LoginPage(Page);
        await login.NavigateAsync();
        await login.LoginAsync(LoginTestData.ValidUsername, LoginTestData.InvalidPassword);
        await login.EnterPasswordAsync(LoginTestData.ValidPassword);

        // Act: exercise the same capture path used by failed-test teardown without making this verification test fail.
        var artifacts = await CaptureDiagnosticsForVerificationAsync();

        // Assert
        Assert.That(artifacts.Screenshot, Is.Not.Null.And.Exist);
        Assert.That(artifacts.Trace, Is.Not.Null.And.Exist);
        Assert.That(new FileInfo(artifacts.Screenshot!).Length, Is.GreaterThan(0));
        using var archive = ZipFile.OpenRead(artifacts.Trace!);
        var traceText = new StringBuilder();
        foreach (var entry in archive.Entries.Where(entry => entry.Length > 0))
        {
            using var reader = new StreamReader(entry.Open());
            traceText.Append(await reader.ReadToEndAsync());
        }
        Assert.That(traceText.ToString(), Does.Not.Contain(LoginTestData.ValidPassword));
        Assert.That(traceText.ToString(), Does.Not.Contain(LoginTestData.InvalidPassword));
    }
}
