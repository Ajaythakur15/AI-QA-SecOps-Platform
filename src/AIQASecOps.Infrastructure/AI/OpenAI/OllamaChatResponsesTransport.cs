using System.Net.Http.Json;
using System.Text.Json;
using AIQASecOps.Application.AI;
using Microsoft.Extensions.Options;

namespace AIQASecOps.Infrastructure.AI.OpenAI;

/// <summary>
/// Sends structured requirement analysis to a local Ollama server. Requests are restricted
/// to the loopback API and do not include an OpenAI credential.
/// </summary>
public sealed class OllamaChatResponsesTransport : IOpenAiResponsesTransport, IDisposable
{
    private static readonly Uri LocalEndpoint = new("http://localhost:11434/");
    private const int ContextTokenLimit = 8_192;
    private readonly HttpClient _httpClient;

    public OllamaChatResponsesTransport(IOptions<OpenAiProviderOptions> options)
    {
        _httpClient = new HttpClient
        {
            BaseAddress = LocalEndpoint,
            Timeout = TimeSpan.FromSeconds(options.Value.RequestTimeoutSeconds)
        };
    }

    public async Task<OpenAiTransportResponse> CreateStructuredResponseAsync(
        string systemInstructions,
        string userInput,
        string model,
        string schemaName,
        BinaryData jsonSchema,
        int maximumOutputTokens,
        CancellationToken cancellationToken)
    {
        using var schemaDocument = JsonDocument.Parse(jsonSchema.ToString());
        var payload = new
        {
            model,
            messages = new[]
            {
                new { role = "system", content = systemInstructions },
                new { role = "user", content = userInput }
            },
            stream = false,
            format = schemaDocument.RootElement,
            options = new
            {
                num_ctx = ContextTokenLimit,
                num_predict = maximumOutputTokens,
                temperature = 0
            }
        };

        using var response = await _httpClient.PostAsJsonAsync(
            "api/chat",
            payload,
            cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new AiProviderException(
                AiProviderFailureKind.Unavailable,
                upstreamStatusCode: (int)response.StatusCode);
        }

        await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var responseDocument = await JsonDocument.ParseAsync(
            responseStream,
            cancellationToken: cancellationToken);
        var root = responseDocument.RootElement;
        var outputText = root.TryGetProperty("message", out var message) &&
                         message.TryGetProperty("content", out var content)
            ? content.GetString()
            : null;
        var isIncomplete = !root.TryGetProperty("done", out var done) || !done.GetBoolean() ||
                           (root.TryGetProperty("done_reason", out var reason) &&
                            string.Equals(reason.GetString(), "length", StringComparison.OrdinalIgnoreCase));

        return new OpenAiTransportResponse(outputText, IsRefusal: false, isIncomplete);
    }

    public void Dispose() => _httpClient.Dispose();
}