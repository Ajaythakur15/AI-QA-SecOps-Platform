using System.Net;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace AIQASecOps.Playwright.Fixtures;

/// <summary>A loopback-only, in-memory login UI used exclusively by the UI automation suite.</summary>
public sealed class LoginTestFixture : IAsyncDisposable
{
    private readonly WebApplication _application;
    public string BaseUrl { get; }

    private LoginTestFixture(WebApplication application, string baseUrl)
    {
        _application = application;
        BaseUrl = baseUrl;
    }

    public static async Task<LoginTestFixture> StartAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
        var app = builder.Build();
        app.MapGet("/", () => Results.Content(Page, "text/html"));
        app.MapGet("/home", () => Results.Redirect("/"));
        await app.StartAsync();
        var addresses = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!;
        var address = addresses.Addresses.Single();
        return new LoginTestFixture(app, address);
    }

    public ValueTask DisposeAsync() => _application.DisposeAsync();

    private const string Page = """
<!doctype html>
<html lang="en">
<head><meta charset="utf-8"><title>AI-QA-SecOps Login Test Fixture</title>
<style>body{font:16px system-ui;margin:3rem;max-width:34rem}label{display:block;margin-top:1rem}input{display:block;padding:.55rem;width:100%;box-sizing:border-box}button{margin-top:1rem;padding:.6rem 1rem}#notice{padding:.6rem;background:#fff4ce}#error{color:#a40000}</style></head>
<body>
<p id="notice"><strong>TEST FIXTURE ONLY</strong> — local UI automation sample; not a production authentication service.</p>
<main id="login-view">
<h1>Sign in</h1>
<form id="login-form" novalidate>
<label for="username">Username</label><input id="username" name="username" autocomplete="username" />
<label for="password">Password</label><input id="password" name="password" type="password" autocomplete="current-password" />
<p id="error" role="alert" hidden></p>
<button type="submit">Log in</button>
</form></main>
<main id="home-view" hidden><h1>Welcome, QA User</h1><button id="logout" type="button">Log out</button></main>
<script>
(() => {
  const username = document.getElementById('username');
  const password = document.getElementById('password');
  const error = document.getElementById('error');
  const login = document.getElementById('login-view');
  const home = document.getElementById('home-view');
  document.getElementById('login-form').addEventListener('submit', event => {
    event.preventDefault();
    error.hidden = true;
    if (!username.value.trim() || !password.value) {
      error.textContent = 'Username and password are required.';
      error.hidden = false;
      return;
    }
    if (username.value === 'qa-user' && password.value === 'fixture-secret-2468') {
      password.value = '';
      login.hidden = true;
      home.hidden = false;
      history.pushState({}, '', '/home');
      return;
    }
    error.textContent = 'The username or password is invalid.';
    error.hidden = false;
  });
  document.getElementById('logout').addEventListener('click', () => {
    home.hidden = true;
    login.hidden = false;
    username.value = '';
    password.value = '';
    history.pushState({}, '', '/');
  });
})();
</script></body></html>
""";
}

