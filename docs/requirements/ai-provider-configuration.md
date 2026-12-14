# AI provider configuration reference

Provider selection and credentials are configuration-only; business logic does not contain model names or keys. `appsettings.json` contains disabled, non-sensitive defaults.

| Key | Default | Required when selected/enabled | Description |
| --- | --- | --- | --- |
| `AI:Provider` | `Ollama` | Yes | `Ollama`, `OpenAI`, or `AzureOpenAI` |
| `AI:AzureOpenAI:Enabled` | `false` | Yes | Explicit opt-in to Azure calls |
| `AI:AzureOpenAI:Endpoint` | empty | Yes | HTTPS resource v1 endpoint ending `/openai/v1/` |
| `AI:AzureOpenAI:DeploymentName` | empty | Yes | Azure deployment identifier, passed as the Responses API model value |
| `AI:AzureOpenAI:AuthenticationMode` | `EntraId` | Yes | `EntraId` (preferred) or `ApiKey` |
| `AI:AzureOpenAI:RequestTimeoutSeconds` | `60` | No | Valid range: 1–300 seconds |
| `AI:AzureOpenAI:MaximumOutputTokens` | `4000` | No | Valid range: 1–32,000 tokens |
| `AZURE_OPENAI_API_KEY` | unset | API-key mode only | API key from secret store or protected environment configuration |
| `AI:AzureOpenAI:ApiKey` | unset | API-key mode only | Local User Secrets alternative; do not commit |

The provider remains disabled unless explicitly enabled and selected. Incomplete enabled configuration fails validation; no API request is made. The endpoint, deployment, authentication, and limits are validated before use. The Azure resource and deployed model must support the Responses API and Structured Outputs; availability varies by model and region.

The comparison helper is deliberately not wired to the public API. It takes two explicitly supplied providers and runs both sequentially. The present result contract carries no token-usage data or pricing metadata, so comparison output does not estimate token usage or cost.
