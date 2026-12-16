using AIQASecOps.ApiTests.Reporting;
using System.Net;
using System.Text.Json;

namespace AIQASecOps.ApiTests.Client;

public sealed class ApiResponse
{
    private readonly JsonElement? _json;
    public HttpStatusCode StatusCode { get; }
    public IReadOnlyDictionary<string, string[]> Headers { get; }
    public string? ContentType { get; }
    public string Body { get; }
    public JsonElement? Json => _json;
    public TimeSpan Duration { get; }
    public bool IsJson => _json.HasValue;

    private ApiResponse(HttpStatusCode statusCode, IReadOnlyDictionary<string, string[]> headers, string? contentType, string body, JsonElement? json, TimeSpan duration)
    { StatusCode = statusCode; Headers = headers; ContentType = contentType; Body = body; _json = json; Duration = duration; }

    public static ApiResponse Create(HttpStatusCode status, IReadOnlyDictionary<string, string[]> headers, string? contentType, string body, TimeSpan duration)
    {
        JsonElement? parsed = null;
        if (!string.IsNullOrWhiteSpace(body))
        {
            try { using var document = JsonDocument.Parse(body); parsed = document.RootElement.Clone(); }
            catch (JsonException) { }
        }
        return new ApiResponse(status, headers, contentType, body, parsed, duration);
    }

    public T? Deserialize<T>()
    {
        if (string.IsNullOrWhiteSpace(Body)) return default;
        try { return JsonSerializer.Deserialize<T>(Body, ApiJson.Options); }
        catch (JsonException exception) { throw new ApiResponseDeserializationException("The API response body was not valid JSON for the requested response type.", exception); }
    }

    public string SafeDiagnosticBody() => ApiResponseRedactor.Redact(Body);
}

public sealed class ApiResponseDeserializationException(string message, Exception innerException) : Exception(message, innerException);
public sealed class ApiTransportException(string message) : Exception(message);

