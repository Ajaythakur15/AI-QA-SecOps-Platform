using Microsoft.Extensions.Options;

namespace AIQASecOps.Infrastructure.AI.OpenAI;

public sealed class OpenAiProviderOptionsValidator : IValidateOptions<OpenAiProviderOptions>
{
    public ValidateOptionsResult Validate(string? name, OpenAiProviderOptions options)
    {
        if (!options.Enabled)
        {
            return ValidateOptionsResult.Success;
        }

        var failures = new List<string>();
        if (string.IsNullOrWhiteSpace(options.Model))
        {
            failures.Add("AI:OpenAI:Model is required when the OpenAI provider is enabled.");
        }

        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            failures.Add("Set OPENAI_API_KEY or AI:OpenAI:ApiKey using a secret store before enabling the OpenAI provider.");
        }

        if (options.RequestTimeoutSeconds is < 1 or > 300)
        {
            failures.Add("AI:OpenAI:RequestTimeoutSeconds must be between 1 and 300.");
        }

        if (options.MaximumOutputTokens is < 1 or > 32_000)
        {
            failures.Add("AI:OpenAI:MaximumOutputTokens must be between 1 and 32000.");
        }

        if (!string.IsNullOrWhiteSpace(options.ApiEndpoint) &&
            (!Uri.TryCreate(options.ApiEndpoint, UriKind.Absolute, out var endpoint) || endpoint.Scheme != Uri.UriSchemeHttps))
        {
            failures.Add("AI:OpenAI:ApiEndpoint must be an absolute HTTPS URL when supplied.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
