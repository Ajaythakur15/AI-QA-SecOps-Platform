# Azure OpenAI provider

## Design

The Azure provider implements the existing Application `IAiProvider` contract. It reuses the same `StructuredRequirementAnalyzer` used by OpenAI and Ollama, so request instructions, JSON Schema, parsing, and Application result validation remain provider-independent. `AzureOpenAiResponsesTransport` owns Azure endpoint/authentication details and uses the OpenAI .NET Responses client against Azure’s OpenAI v1 endpoint.

Select it with `AI:Provider=AzureOpenAI`. It is not enabled by default. The `DeploymentName` setting must match a deployment configured in the Azure resource; it is passed as the Responses API model value. Model feature support and regional availability depend on the deployed model. Use a deployment that supports the Responses API and Structured Outputs.

The expected endpoint format is `https://<resource-name>.openai.azure.com/openai/v1/`. The v1 API endpoint does not use a separately configured `api-version` query parameter. Request timeout and maximum output tokens are configurable and validated.

## Local Entra ID setup (preferred)

1. Create an Azure OpenAI resource and deploy a model that supports Responses API Structured Outputs.
2. Grant the developer identity the **Cognitive Services OpenAI User** role on the resource.
3. Sign in using Azure CLI (`az login`) or Visual Studio’s authenticated Azure account.
4. From the repository root, set local user secrets:

```powershell
$project = "src/AIQASecOps.Api/AIQASecOps.Api.csproj"
dotnet user-secrets set "AI:Provider" "AzureOpenAI" --project $project
dotnet user-secrets set "AI:AzureOpenAI:Enabled" "true" --project $project
dotnet user-secrets set "AI:AzureOpenAI:Endpoint" "https://<resource-name>.openai.azure.com/openai/v1/" --project $project
dotnet user-secrets set "AI:AzureOpenAI:DeploymentName" "<your-deployment-name>" --project $project
dotnet user-secrets set "AI:AzureOpenAI:AuthenticationMode" "EntraId" --project $project
```

Do not type placeholder angle brackets literally; replace them with your actual resource and deployment values. Start the API, then submit an AI requirement request through Swagger at the URL printed by `dotnet run`.

For a hosted application, assign a managed identity the same least-privilege role and use the Azure credential chain. Do not rely on a developer’s interactive identity in production.

## Optional API key mode

If Entra ID is not available for a local learning environment, keep the key in .NET User Secrets. Set `AI:AzureOpenAI:AuthenticationMode` to `ApiKey` and set the key without printing it in a terminal transcript:

```powershell
$project = "src/AIQASecOps.Api/AIQASecOps.Api.csproj"
$secureKey = Read-Host "Azure OpenAI API key" -AsSecureString
$key = [System.Net.NetworkCredential]::new("", $secureKey).Password
dotnet user-secrets set "AI:AzureOpenAI:ApiKey" $key --project $project
Remove-Variable key, secureKey
```

The key can alternatively be provided by `AZURE_OPENAI_API_KEY`. Never add credentials to `appsettings.json`, source control, screenshots, or logs. Prefer Entra ID and rotate/revoke any exposed key.

## Provider comparison

`AiProviderComparisonRunner` is an explicitly invoked Infrastructure helper and is not registered by the API or exposed as an endpoint. It runs exactly two already configured provider instances sequentially and returns each structured result, elapsed time, or safe failure category. The current provider result contract does not expose token usage or price, so the comparison cannot report either. Callers should use only approved test data and account for any provider charges before explicitly invoking a cloud provider.

## Verification limits

Automated tests use an in-memory transport substitute and do not call Azure. A successful authenticated request requires a real resource, supported deployment, valid role assignment or API key, and local credentials. Passing tests do not establish Azure availability, model quality, cost, or production security compliance.

## Microsoft references

- [Azure OpenAI Responses API quickstart](https://learn.microsoft.com/azure/ai-services/openai/quickstart)
- [Structured outputs in Microsoft Foundry](https://learn.microsoft.com/en-us/azure/ai-foundry/openai/how-to/structured-outputs)
- [Microsoft Entra ID authentication for Azure OpenAI](https://learn.microsoft.com/azure/foundry/foundry-models/how-to/configure-entra-id)
- [Cognitive Services OpenAI User role](https://learn.microsoft.com/azure/role-based-access-control/built-in-roles/ai-machine-learning)
