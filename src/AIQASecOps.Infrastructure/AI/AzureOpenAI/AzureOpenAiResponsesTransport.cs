#pragma warning disable OPENAI001

using Azure.Core;
using Azure.Identity;
using AIQASecOps.Application.AI;
using AIQASecOps.Infrastructure.AI.OpenAI;
using Microsoft.Extensions.Options;
using OpenAI.Responses;
using System.ClientModel;
using System.ClientModel.Primitives;

namespace AIQASecOps.Infrastructure.AI.AzureOpenAI;

public sealed class AzureOpenAiResponsesTransport : IOpenAiResponsesTransport
{
    private const string TokenScope = "https://ai.azure.com/.default";
    private readonly ResponsesClient? _client;

    public AzureOpenAiResponsesTransport(IOptions<AzureOpenAiOptions> options)
    {
        var settings = options.Value;
        var validation = new AzureOpenAiOptionsValidator().Validate(null, settings);
        if (!settings.Enabled || validation.Failed)
        {
            return;
        }

        var clientOptions = new ResponsesClientOptions
        {
            Endpoint = new Uri(settings.Endpoint!, UriKind.Absolute),
            NetworkTimeout = TimeSpan.FromSeconds(settings.RequestTimeoutSeconds)
        };

        if (string.Equals(settings.AuthenticationMode, "EntraId", StringComparison.OrdinalIgnoreCase))
        {
            var credential = new DefaultAzureCredential();
            var tokenPolicy = new BearerTokenPolicy(new EntraAuthenticationTokenProvider(credential), TokenScope);
            _client = new ResponsesClient(authenticationPolicy: tokenPolicy, options: clientOptions);
        }
        else
        {
            _client = new ResponsesClient(new ApiKeyCredential(settings.ApiKey!), clientOptions);
        }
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
            throw new AiProviderException(AiProviderFailureKind.Configuration);
        }

        var request = new CreateResponseOptions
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
        request.InputItems.Add(ResponseItem.CreateSystemMessageItem(systemInstructions));
        request.InputItems.Add(ResponseItem.CreateUserMessageItem(userInput));

        try
        {
            var result = await _client.CreateResponseAsync(request, cancellationToken);
            var response = result.Value;
            var isRefusal = response.OutputItems
                .OfType<MessageResponseItem>()
                .SelectMany(message => message.Content)
                .Any(part => string.Equals(part.Kind.ToString(), "Refusal", StringComparison.OrdinalIgnoreCase));
            var isIncomplete = string.Equals(response.Status.ToString(), "Incomplete", StringComparison.OrdinalIgnoreCase);
            return new OpenAiTransportResponse(response.GetOutputText(), isRefusal, isIncomplete);
        }
        catch (AuthenticationFailedException exception)
        {
            throw new AiProviderException(AiProviderFailureKind.Configuration, exception);
        }
        catch (ClientResultException exception) when (exception.Status is 401 or 403)
        {
            throw new AiProviderException(AiProviderFailureKind.Configuration, exception, exception.Status);
        }
        catch (ClientResultException exception)
        {
            throw new AiProviderException(
                AiProviderFailureKind.Unavailable,
                exception,
                exception.Status == 0 ? null : exception.Status);
        }
    }

    private sealed class EntraAuthenticationTokenProvider(TokenCredential credential) : AuthenticationTokenProvider
    {
        public override GetTokenOptions CreateTokenOptions(IReadOnlyDictionary<string, object> properties) =>
            new(properties);

        public override AuthenticationToken GetToken(GetTokenOptions options, CancellationToken cancellationToken)
        {
            var token = credential.GetToken(new TokenRequestContext([TokenScope]), cancellationToken);
            return new AuthenticationToken(token.Token, "Bearer", token.ExpiresOn, null);
        }

        public override async ValueTask<AuthenticationToken> GetTokenAsync(
            GetTokenOptions options,
            CancellationToken cancellationToken)
        {
            var token = await credential.GetTokenAsync(new TokenRequestContext([TokenScope]), cancellationToken);
            return new AuthenticationToken(token.Token, "Bearer", token.ExpiresOn, null);
        }
    }
}


