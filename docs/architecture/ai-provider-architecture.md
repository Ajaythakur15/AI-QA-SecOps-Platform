# AI provider architecture

## Dependency boundaries

`AIQASecOps.Application` owns `IAiProvider`, provider-neutral requirement intelligence contracts, request validation, orchestration, and output validation. It has no dependency on an external AI SDK. `AIQASecOps.Infrastructure` implements the provider contract with OpenAI, Azure OpenAI, and local Ollama transports. The API selects exactly one provider through configuration and dependency injection; AI providers are not called by the deterministic requirement endpoint.

```mermaid
graph LR
    Api[API endpoint] --> Service[Application RequirementIntelligenceService]
    Service --> Contract[Application IAiProvider]
    Contract -. implemented by .-> OpenAI[Infrastructure OpenAI provider]
    Contract -. implemented by .-> Azure[Infrastructure Azure OpenAI provider]
    Contract -. implemented by .-> Ollama[Infrastructure Ollama provider]
    OpenAI --> Shared[Shared structured analyzer]
    Azure --> Shared
    Ollama --> Shared
    Shared --> Transport[Provider transport]
```

The shared analyzer owns the structured analysis schema, prompt, JSON parsing, and common error mapping. Transports own network clients, authentication, endpoint details, and timeouts. Azure uses the Azure OpenAI v1 endpoint with the OpenAI Responses SDK and Entra ID by default. Ollama is restricted to its fixed loopback endpoint.

## Provider request flow

1. `POST /api/ai/requirements/analyze` maps the API request into an Application request.
2. Application applies required-field, domain, collection, and size validation.
3. The configured `IAiProvider` sends the request with the common instructions and strict JSON Schema.
4. Infrastructure enforces the provider timeout and output-token ceiling and propagates cancellation.
5. Refusal, incomplete output, malformed JSON, provider failure, and timeout map to categorized `AiProviderException` values.
6. Application validates the structured result before returning it.

Structured Outputs constrain format but do not establish truth. Human QA review remains required. The deterministic `POST /api/requirements/analyze` endpoint remains independent of AI provider selection.

## Provider selection and configuration

`AI:Provider` selects `Ollama`, `OpenAI`, or `AzureOpenAI`. Each provider is disabled unless its own `Enabled` flag is true. Azure configuration uses `AI:AzureOpenAI:Endpoint`, `DeploymentName`, `AuthenticationMode`, `RequestTimeoutSeconds`, and `MaximumOutputTokens`. Entra ID is preferred; API-key mode is an optional local fallback. See [Azure provider setup](azure-openai-provider.md), [authentication guidance](../security/azure-openai-authentication.md), and the [configuration reference](../requirements/ai-provider-configuration.md).

The Azure deployment name is passed as the Responses API model value and may not equal the underlying model’s catalog name. Use a deployment supporting both Responses API and Structured Outputs. Availability varies by model and region. OpenAI’s model setting remains independent from Azure’s deployment setting.

## Explicit provider comparison

`AiProviderComparisonRunner` is an opt-in Infrastructure helper. It is not registered by API dependency injection and has no HTTP endpoint. A caller must explicitly supply two configured providers, which are invoked sequentially. The output reports each result, duration, or safe failure category. Token usage and cost are not included because the Application provider contract has no usage or pricing fields. The caller is responsible for consent, test data, and any cloud charges.

## Test seam

Application tests substitute `IAiProvider`; Infrastructure tests substitute `IOpenAiResponsesTransport`. Azure and OpenAI provider behavior and registration are covered without external requests. Integration tests exercise the API and do not contact model endpoints. These tests do not establish provider uptime, model quality, Azure permissions, cost, or production security compliance.
