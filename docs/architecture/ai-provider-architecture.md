# AI provider architecture

## Dependency boundaries

`AIQASecOps.Application` defines `IAiProvider`, `RequirementIntelligenceRequest`, and `RequirementIntelligenceResult`; it does not reference the OpenAI SDK. `RequirementIntelligenceService` validates incoming requirements through the same shared validation flow used by the deterministic analyzer, invokes the provider abstraction, validates the result, and propagates cancellation.

`AIQASecOps.Infrastructure/AI/OpenAI` implements the contract using the official OpenAI .NET SDK. `IOpenAiResponsesTransport` isolates the SDK's HTTP interaction and gives unit tests an offline substitute. The API composes the implementation through DI and maps provider failure kinds to sanitized ProblemDetails. The original deterministic endpoint and analyzer remain available.

```mermaid
graph LR
    Api[API endpoint] --> Service[Application RequirementIntelligenceService]
    Service --> Contract[Application IAiProvider]
    Contract -. implemented by .-> Provider[Infrastructure OpenAiProvider]
    Provider --> Transport[OpenAiResponsesTransport]
    Transport --> SDK[OpenAI Responses API SDK]
```

Azure OpenAI is not implemented in this phase; a future adapter can implement `IAiProvider` without changing Application DTOs.

## OpenAI request flow

1. `POST /api/ai/requirements/analyze` maps the HTTP request contract to an Application request.
2. Application performs required-field, Domain invariant, and field/collection size validation.
3. `OpenAiProvider` serializes the validated request and sends it with QA-focused system instructions and a strict JSON Schema using the Responses API.
4. The Infrastructure adapter applies the configured network timeout, output-token ceiling, optional HTTPS endpoint, and cancellation token.
5. Refusal, incomplete output, malformed JSON, provider failure, or timeout becomes a categorized `AiProviderException`.
6. Application validates all returned fields, section sizes, enum values, duplicate scenarios, fact excerpts, and mandatory QA review before returning the result.

Structured Outputs constrain the model output to the schema but do not replace application-side checks for business rules, refusal, incomplete responses, or API errors. See the [OpenAI .NET SDK documentation](https://developers.openai.com/api/docs/libraries) and [Structured Outputs guide](https://developers.openai.com/api/docs/guides/structured-outputs).

## Configuration

AI is disabled by default. Configure the following settings before enabling it:

| Setting | Required | Purpose |
| --- | --- | --- |
| `AI:Provider` | Yes when enabled | `OpenAI` for this phase |
| `AI:OpenAI:Enabled` | Yes | Explicitly enables external API calls |
| `AI:OpenAI:Model` | Yes when enabled | OpenAI model available to the project |
| `AI:OpenAI:RequestTimeoutSeconds` | Yes, 1–300 | SDK network timeout |
| `AI:OpenAI:MaximumOutputTokens` | Yes, 1–32000 | Response token ceiling |
| `AI:OpenAI:ApiEndpoint` | No | Optional absolute HTTPS base endpoint |
| `OPENAI_API_KEY` or `AI:OpenAI:ApiKey` | Yes when enabled | Credential from environment or secret store |

The model name is configuration only; business logic has no default model. Missing required configuration is validated at startup when enabled. When disabled, calls to the AI route return a sanitized 503 and existing deterministic functionality remains available.

## Test seam

Application unit tests substitute `IAiProvider`; Infrastructure provider tests substitute `IOpenAiResponsesTransport`. Responses are local fixtures, so no API key or live OpenAI call is required. Integration tests verify endpoint registration and safe disabled-configuration behavior.
