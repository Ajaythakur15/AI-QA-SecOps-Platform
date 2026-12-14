# Azure OpenAI authentication and security

## Preferred authentication

The Azure provider defaults to Microsoft Entra ID using `DefaultAzureCredential`. Local developers can sign in through Azure CLI (`az login`) or Visual Studio. A deployed workload should use a managed identity. Grant only the **Cognitive Services OpenAI User** role at the Azure OpenAI resource scope needed by the workload.

The credential requests the Azure AI scope `https://ai.azure.com/.default`. Authentication is performed by Azure Identity and tokens are refreshed through the credential chain. The API key mode is supported only as an optional local fallback.

## Secret handling

- Azure API keys belong in .NET User Secrets for local use or a managed secret store/environment injection for deployments.
- `AZURE_OPENAI_API_KEY` and `AI:AzureOpenAI:ApiKey` are accepted only in `ApiKey` mode.
- Do not commit credentials or put them in `appsettings.json`.
- Do not log prompts, raw model responses, access tokens, or API keys.
- Prefer Entra ID over long-lived API keys; rotate and revoke keys using Azure controls.

## Network and behavior

The endpoint must be HTTPS and use the Azure OpenAI v1 path. Do not accept endpoints from request data. Model/deployment selection is configuration-only. Use only a deployment supporting the Responses API and Structured Outputs. The adapter categorizes authentication failures without returning token material or provider response bodies. The API’s existing sanitized ProblemDetails handling remains in force.

This setup is security preparation, not a production security certification. Before exposing an AI endpoint, implement and verify authentication, authorization, rate limiting, request and concurrency controls, AI cost budgets, tenant isolation, privacy/retention policy, monitoring, and incident response.
