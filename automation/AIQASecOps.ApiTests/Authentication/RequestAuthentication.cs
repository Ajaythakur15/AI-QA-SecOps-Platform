using System.Net.Http.Headers;

namespace AIQASecOps.ApiTests.Authentication;

public interface IRequestAuthentication
{
    void Apply(HttpRequestMessage request);
}

public sealed class AnonymousAuthentication : IRequestAuthentication
{
    public void Apply(HttpRequestMessage request) { }
}

public sealed class BearerTokenAuthentication(string token) : IRequestAuthentication
{
    public void Apply(HttpRequestMessage request) => request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
}

public sealed class ApiKeyHeaderAuthentication(string headerName, string apiKey) : IRequestAuthentication
{
    public void Apply(HttpRequestMessage request) => request.Headers.TryAddWithoutValidation(headerName, apiKey);
}

public static class RequestAuthenticationFactory
{
    public static IRequestAuthentication Create(Configuration.ApiTestSettings settings) => settings.AuthenticationMode switch
    {
        "Anonymous" => new AnonymousAuthentication(),
        "Bearer" => new BearerTokenAuthentication(settings.BearerToken!),
        "ApiKey" => new ApiKeyHeaderAuthentication(settings.ApiKeyHeaderName, settings.ApiKey!),
        _ => throw new InvalidOperationException("Unsupported API test authentication mode.")
    };
}
