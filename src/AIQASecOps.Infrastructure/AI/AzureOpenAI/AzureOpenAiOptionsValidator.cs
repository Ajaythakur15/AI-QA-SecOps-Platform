using Microsoft.Extensions.Options;

namespace AIQASecOps.Infrastructure.AI.AzureOpenAI;

public sealed class AzureOpenAiOptionsValidator : IValidateOptions<AzureOpenAiOptions>
{
    public ValidateOptionsResult Validate(string? name, AzureOpenAiOptions options)
    {
        if (!options.Enabled)
        {
            return ValidateOptionsResult.Success;
        }

        var failures = new List<string>();
        if (string.IsNullOrWhiteSpace(options.Endpoint) ||
            !Uri.TryCreate(options.Endpoint, UriKind.Absolute, out var endpoint) ||
            endpoint.Scheme != Uri.UriSchemeHttps ||
            !endpoint.AbsolutePath.TrimEnd('/').EndsWith("/openai/v1", StringComparison.OrdinalIgnoreCase))
        {
            failures.Add("AI:AzureOpenAI:Endpoint must be an HTTPS Azure OpenAI v1 endpoint ending in /openai/v1.");
        }

        if (string.IsNullOrWhiteSpace(options.DeploymentName))
        {
            failures.Add("AI:AzureOpenAI:DeploymentName is required when Azure OpenAI is enabled.");
        }

        if (!string.Equals(options.AuthenticationMode, "EntraId", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(options.AuthenticationMode, "ApiKey", StringComparison.OrdinalIgnoreCase))
        {
            failures.Add("AI:AzureOpenAI:AuthenticationMode must be EntraId or ApiKey.");
        }
        else if (string.Equals(options.AuthenticationMode, "ApiKey", StringComparison.OrdinalIgnoreCase) &&
                 string.IsNullOrWhiteSpace(options.ApiKey))
        {
            failures.Add("Set AI:AzureOpenAI:ApiKey or AZURE_OPENAI_API_KEY using a local secret store when ApiKey authentication is selected.");
        }

        if (options.RequestTimeoutSeconds is < 1 or > 300)
        {
            failures.Add("AI:AzureOpenAI:RequestTimeoutSeconds must be between 1 and 300.");
        }

        if (options.MaximumOutputTokens is < 1 or > 32_000)
        {
            failures.Add("AI:AzureOpenAI:MaximumOutputTokens must be between 1 and 32000.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}