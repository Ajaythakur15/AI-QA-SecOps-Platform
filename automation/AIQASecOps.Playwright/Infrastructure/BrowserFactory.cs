using Microsoft.Playwright;

namespace AIQASecOps.Playwright.Infrastructure;

public static class BrowserFactory
{
    public static Task<IBrowser> LaunchAsync(IPlaywright playwright, Configuration.PlaywrightSettings settings) =>
        settings.Browser switch
        {
            "chromium" => playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = settings.Headless }),
            "firefox" => playwright.Firefox.LaunchAsync(new BrowserTypeLaunchOptions { Headless = settings.Headless }),
            "webkit" => playwright.Webkit.LaunchAsync(new BrowserTypeLaunchOptions { Headless = settings.Headless }),
            _ => throw new InvalidOperationException($"Unsupported browser '{settings.Browser}'.")
        };
}

public static class BrowserContextFactory
{
    public static Task<IBrowserContext> CreateAsync(IBrowser browser, Configuration.PlaywrightSettings settings) =>
        browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = settings.BaseUrl,
            ViewportSize = new ViewportSize { Width = 1280, Height = 800 },
            IgnoreHTTPSErrors = false
        });
}
