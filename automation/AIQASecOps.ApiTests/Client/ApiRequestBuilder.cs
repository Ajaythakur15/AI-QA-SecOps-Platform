using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace AIQASecOps.ApiTests.Client;

public sealed class ApiRequestBuilder(HttpMethod method, string url)
{
    private readonly Dictionary<string, string> _query = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _headers = new(StringComparer.OrdinalIgnoreCase);
    private string? _body;
    private string? _contentType;
    private Authentication.IRequestAuthentication? _authentication;

    public ApiRequestBuilder WithHeader(string name, string value) { _headers[name] = value; return this; }
    public ApiRequestBuilder WithQueryParameter(string name, string? value) { if (value is not null) _query[name] = value; return this; }
    public ApiRequestBuilder WithJsonBody<T>(T body)
    {
        _body = JsonSerializer.Serialize(body, ApiJson.Options);
        _contentType = "application/json";
        return this;
    }
    public ApiRequestBuilder WithRawBody(string body, string contentType = "application/json") { _body = body; _contentType = contentType; return this; }
    public ApiRequestBuilder WithContentType(string contentType) { _contentType = contentType; return this; }
    public ApiRequestBuilder WithAuthentication(Authentication.IRequestAuthentication authentication) { _authentication = authentication; return this; }

    internal HttpRequestMessage Build(Uri baseAddress, Authentication.IRequestAuthentication? defaultAuthentication = null)
    {
        var target = AppendQuery(url);
        Uri uri;
        if (Uri.TryCreate(target, UriKind.Absolute, out var absolute) && !absolute.IsFile)
        {
            if (absolute.Scheme is not ("http" or "https"))
                throw new InvalidOperationException("API request URLs must use HTTP or HTTPS.");
            uri = absolute;
        }
        else
        {
            uri = new Uri(baseAddress, target);
        }
        if (uri.Scheme is not ("http" or "https"))
            throw new InvalidOperationException("API request URLs must use HTTP or HTTPS.");
        var request = new HttpRequestMessage(method, uri);
        if (_body is not null)
        {
            request.Content = new StringContent(_body, Encoding.UTF8);
            if (_contentType is not null) request.Content.Headers.ContentType = MediaTypeHeaderValue.Parse(_contentType);
        }
        foreach (var header in _headers) request.Headers.TryAddWithoutValidation(header.Key, header.Value);
        (_authentication ?? defaultAuthentication)?.Apply(request);
        return request;
    }

    private string AppendQuery(string target)
    {
        if (_query.Count == 0) return target;
        var encoded = string.Join("&", _query.Select(item => $"{Uri.EscapeDataString(item.Key)}={Uri.EscapeDataString(item.Value)}"));
        return target + (target.Contains('?') ? "&" : "?") + encoded;
    }
}

internal static class ApiJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
}


