using Microsoft.Playwright;

namespace AIQASecOps.Playwright.Pages;

public abstract class BasePage(IPage page)
{
    protected IPage Page { get; } = page;
    public string CurrentUrl => Page.Url;
    public Task NavigateAsync(string path = "/") => Page.GotoAsync(path);
}

public sealed class LoginPage(IPage page) : BasePage(page)
{
    private ILocator Username => Page.GetByLabel("Username");
    private ILocator Password => Page.GetByLabel("Password");
    private ILocator LoginButton => Page.GetByRole(AriaRole.Button, new() { Name = "Log in" });
    private ILocator ValidationMessage => Page.GetByRole(AriaRole.Alert);

    public Task EnterUsernameAsync(string username) => Username.FillAsync(username);
    public Task EnterPasswordAsync(string password) => Password.FillAsync(password);
    public Task ClickLoginAsync() => LoginButton.ClickAsync();
    public async Task LoginAsync(string username, string password)
    {
        await EnterUsernameAsync(username);
        await EnterPasswordAsync(password);
        await ClickLoginAsync();
    }
    public Task<string?> GetValidationMessageAsync() => ValidationMessage.TextContentAsync();
    public Task<bool> IsValidationMessageVisibleAsync() => ValidationMessage.IsVisibleAsync();
    public Task ClearPasswordAsync() => Password.FillAsync(string.Empty);
}

public sealed class HomePage(IPage page) : BasePage(page)
{
    private ILocator WelcomeHeading => Page.GetByRole(AriaRole.Heading, new() { Name = "Welcome, QA User" });
    private ILocator LogoutButton => Page.GetByRole(AriaRole.Button, new() { Name = "Log out" });
    public Task<bool> IsWelcomeVisibleAsync() => WelcomeHeading.IsVisibleAsync();
    public Task LogoutAsync() => LogoutButton.ClickAsync();
}
