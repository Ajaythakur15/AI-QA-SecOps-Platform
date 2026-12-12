#pragma warning disable OPENAI001

using Microsoft.Extensions.Options;
using System.ClientModel;
using OpenAI.Responses;

namespace AIQASecOps.Infrastructure.AI.OpenAI;

public sealed class OpenAiResponsesTransport : IOpenAiResponsesTransport
{
    private readonly ResponsesClient? _client;

    public OpenAiResponsesTransport(IOptions<OpenAiProviderOptions> options)
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.ApiKey))
        {
            return;
        }

        var clientOptions = new ResponsesClientOptions
        {
            NetworkTimeout = TimeSpan.FromSeconds(settings.RequestTimeoutSeconds)
        };
        if (!string.IsNullOrWhiteSpace(settings.ApiEndpoint))
        {
            clientOptions.Endpoint = new Uri(settings.ApiEndpoint, UriKind.Absolute);
        }

        _client = new ResponsesClient(new ApiKeyCredential(settings.ApiKey), clientOptions);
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
        if (_client is null)
        {
            throw new AIQASecOps.Application.AI.AiProviderException(AIQASecOps.Application.AI.AiProviderFailureKind.Configuration);
        }

        var options = new CreateResponseOptions
        {
            Model = model,
            MaxOutputTokenCount = maximumOutputTokens,
            TextOptions = new ResponseTextOptions
            {
                TextFormat = ResponseTextFormat.CreateJsonSchemaFormat(
                    schemaName,
                    jsonSchema,
                    jsonSchemaIsStrict: true)
            }
        };
        options.InputItems.Add(ResponseItem.CreateSystemMessageItem(systemInstructions));
        options.InputItems.Add(ResponseItem.CreateUserMessageItem(userInput));

        var responseResult = await _client.CreateResponseAsync(options, cancellationToken);
        var response = responseResult.Value;

        var isRefusal = response.OutputItems
            .OfType<MessageResponseItem>()
            .SelectMany(message => message.Content)
            .Any(part => string.Equals(part.Kind.ToString(), "Refusal", StringComparison.OrdinalIgnoreCase));
        var isIncomplete = string.Equals(response.Status.ToString(), "Incomplete", StringComparison.OrdinalIgnoreCase);
        return new OpenAiTransportResponse(response.GetOutputText(), isRefusal, isIncomplete);
    }
}
