using AIQASecOps.Playwright.Fixtures;
using AIQASecOps.Playwright.Infrastructure;
using AIQASecOps.Playwright.Pages;
using NUnit.Framework;

namespace AIQASecOps.Playwright.Tests;

public sealed class LoginTests : BaseTest
{
    [Test]
    [PlaywrightTraceability("TC-001", "TC-001: Playwright UI candidate", "AC-001")]
    public async Task Valid_credentials_show_home_and_clear_password()
    {
        // Arrange
        var login = new LoginPage(Page);
        var home = new HomePage(Page);
        await login.NavigateAsync();

        // Act
        await login.LoginAsync(LoginTestData.ValidUsername, LoginTestData.ValidPassword);

        // Assert
        Assert.That(await home.IsWelcomeVisibleAsync(), Is.True);
        Assert.That(Page.Url, Does.EndWith("/home"));
        Assert.That(await Page.Locator("input[type='password']").InputValueAsync(), Is.Empty);
        Assert.That(await Page.Locator("body").InnerTextAsync(), Does.Not.Contain(LoginTestData.ValidPassword));
    }

    [Test]
    [PlaywrightTraceability("TC-002", "TC-002: Playwright UI candidate", "AC-002")]
    public async Task Invalid_password_shows_validation_without_authenticating()
    {
        // Arrange
        var login = new LoginPage(Page);
        await login.NavigateAsync();

        // Act
        await login.LoginAsync(LoginTestData.ValidUsername, LoginTestData.InvalidPassword);

        // Assert
        Assert.That(await login.IsValidationMessageVisibleAsync(), Is.True);
        Assert.That(await login.GetValidationMessageAsync(), Is.EqualTo("The username or password is invalid."));
        Assert.That(Page.Url, Does.Not.EndWith("/home"));
    }

    [Test]
    [PlaywrightTraceability("TC-003", "TC-003: Playwright UI candidate", "AC-003")]
    public async Task Empty_username_shows_required_validation()
    {
        var login = new LoginPage(Page);
        await login.NavigateAsync();
        await login.EnterPasswordAsync(LoginTestData.ValidPassword);
        await login.ClickLoginAsync();
        Assert.That(await login.IsValidationMessageVisibleAsync(), Is.True);
    }

    [Test]
    [PlaywrightTraceability("TC-004", "TC-004: Playwright UI candidate", "AC-003")]
    public async Task Empty_password_shows_required_validation()
    {
        var login = new LoginPage(Page);
        await login.NavigateAsync();
        await login.EnterUsernameAsync(LoginTestData.ValidUsername);
        await login.ClickLoginAsync();
        Assert.That(await login.IsValidationMessageVisibleAsync(), Is.True);
    }

    [Test]
    [PlaywrightTraceability("TC-005", "TC-005: Playwright UI candidate", "AC-003")]
    public async Task Both_credentials_empty_show_required_validation()
    {
        var login = new LoginPage(Page);
        await login.NavigateAsync();
        await login.ClickLoginAsync();
        Assert.That(await login.IsValidationMessageVisibleAsync(), Is.True);
        Assert.That(await login.GetValidationMessageAsync(), Is.EqualTo("Username and password are required."));
    }

    [Test]
    [PlaywrightTraceability("TC-001", "TC-001: Playwright UI candidate", "AC-001")]
    public async Task Logout_returns_user_to_login_page()
    {
        var login = new LoginPage(Page);
        await login.NavigateAsync();
        await login.LoginAsync(LoginTestData.ValidUsername, LoginTestData.ValidPassword);
        await new HomePage(Page).LogoutAsync();
        Assert.That(Page.Url, Does.EndWith("/"));
        Assert.That(await Page.GetByRole(Microsoft.Playwright.AriaRole.Heading, new() { Name = "Sign in" }).IsVisibleAsync(), Is.True);
    }

    [Test]
    [PlaywrightTraceability("TC-002", "TC-002: Playwright UI candidate", "AC-002")]
    public async Task Validation_message_is_accessible_as_alert()
    {
        var login = new LoginPage(Page);
        await login.NavigateAsync();
        await login.LoginAsync(LoginTestData.ValidUsername, LoginTestData.InvalidPassword);
        Assert.That(await Page.GetByRole(Microsoft.Playwright.AriaRole.Alert).IsVisibleAsync(), Is.True);
    }

    [Test]
    [PlaywrightTraceability("TC-001", "TC-001: Playwright UI candidate", "AC-001")]
    public async Task Successful_navigation_exposes_expected_page_state()
    {
        var login = new LoginPage(Page);
        await login.NavigateAsync();
        await login.LoginAsync(LoginTestData.ValidUsername, LoginTestData.ValidPassword);
        Assert.That(Page.Url, Does.EndWith("/home"));
        Assert.That(await new HomePage(Page).IsWelcomeVisibleAsync(), Is.True);
    }
}
