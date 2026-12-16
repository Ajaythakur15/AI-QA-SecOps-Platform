using System.Text.Json;
namespace AIQASecOps.ApiTests.Configuration;

public sealed record ApiTestSettings(
    Uri BaseUrl,
    string EnvironmentName,
    int RequestTimeoutSeconds,
    int ResponseTimeThresholdMilliseconds,
    string AuthenticationMode,
    string? BearerToken,
    string? ApiKey,
    string ApiKeyHeaderName)
{
    public static ApiTestSettings Load(Func<string, string?>? getEnvironmentVariable = null)
    {
        getEnvironmentVariable ??= Environment.GetEnvironmentVariable;
        var path = Path.Combine(AppContext.BaseDirectory, "api-tests.settings.json");
        using var json = JsonDocument.Parse(File.ReadAllText(path));
        var root = json.RootElement;
        var baseText = Value(getEnvironmentVariable("AIQA_API_BASE_URL")) ?? root.GetProperty("baseUrl").GetString()!;
        if (!Uri.TryCreate(baseText, UriKind.Absolute, out var baseUri) || baseUri.Scheme is not ("http" or "https"))
            throw new InvalidOperationException("AIQA_API_BASE_URL must be an absolute HTTP or HTTPS URL.");
        var timeout = ReadInt(getEnvironmentVariable("AIQA_API_TIMEOUT_SECONDS"), root.GetProperty("requestTimeoutSeconds").GetInt32(), "AIQA_API_TIMEOUT_SECONDS");
        var threshold = ReadInt(getEnvironmentVariable("AIQA_API_RESPONSE_THRESHOLD_MS"), root.GetProperty("responseTimeThresholdMilliseconds").GetInt32(), "AIQA_API_RESPONSE_THRESHOLD_MS");
        if (timeout is < 1 or > 300) throw new InvalidOperationException("AIQA_API_TIMEOUT_SECONDS must be between 1 and 300.");
        if (threshold is < 1 or > 300_000) throw new InvalidOperationException("AIQA_API_RESPONSE_THRESHOLD_MS must be between 1 and 300000.");

        var mode = Value(getEnvironmentVariable("AIQA_API_AUTH_MODE")) ?? root.GetProperty("authenticationMode").GetString()!;
        if (mode is not ("Anonymous" or "Bearer" or "ApiKey"))
            throw new InvalidOperationException("AIQA_API_AUTH_MODE must be Anonymous, Bearer, or ApiKey.");
        var bearer = Value(getEnvironmentVariable("AIQA_API_BEARER_TOKEN"));
        var key = Value(getEnvironmentVariable("AIQA_API_KEY"));
        var headerName = Value(getEnvironmentVariable("AIQA_API_KEY_HEADER")) ?? root.GetProperty("apiKeyHeaderName").GetString()!;
        if (mode == "Bearer" && bearer is null) throw new InvalidOperationException("AIQA_API_BEARER_TOKEN is required for Bearer authentication.");
        if (mode == "ApiKey" && key is null) throw new InvalidOperationException("AIQA_API_KEY is required for ApiKey authentication.");
        if (mode == "ApiKey" && (string.IsNullOrWhiteSpace(headerName) || headerName.Any(character => !char.IsAsciiLetterOrDigit(character) && !"!#$%&'*+-.^_`|~".Contains(character)))) throw new InvalidOperationException("AIQA_API_KEY_HEADER must be a valid HTTP header name.");

        return new ApiTestSettings(baseUri, Value(getEnvironmentVariable("AIQA_API_ENVIRONMENT")) ?? root.GetProperty("environmentName").GetString()!, timeout, threshold, mode, bearer, key, headerName);
    }

    private static string? Value(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static int ReadInt(string? value, int fallback, string name) => value is null ? fallback : int.TryParse(value, out var parsed) ? parsed : throw new InvalidOperationException($"{name} must be an integer.");
}

