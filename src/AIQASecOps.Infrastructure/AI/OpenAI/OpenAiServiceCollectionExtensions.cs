using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using AIQASecOps.Application.Interfaces;

namespace AIQASecOps.Infrastructure.AI.OpenAI;

public static class OpenAiServiceCollectionExtensions
{
    public static IServiceCollection AddOpenAiRequirementIntelligence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<IValidateOptions<OpenAiProviderOptions>, OpenAiProviderOptionsValidator>();
        var section = OpenAiProviderOptions.SectionName;
        var enabled = bool.TryParse(configuration[$"{section}:Enabled"], out var isEnabled) && isEnabled;
        var provider = configuration["AI:Provider"] ?? "OpenAI";
        if (enabled && !string.Equals(provider, "OpenAI", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("AI:Provider must be OpenAI while the OpenAI provider is enabled.");
        }

        services.AddOptions<OpenAiProviderOptions>()
            .Configure(options =>
            {
                options.Enabled = bool.TryParse(configuration[$"{section}:Enabled"], out var enabled) && enabled;
                options.Model = configuration[$"{section}:Model"];
                options.RequestTimeoutSeconds = int.TryParse(configuration[$"{section}:RequestTimeoutSeconds"], out var timeout) ? timeout : 45;
                options.MaximumOutputTokens = int.TryParse(configuration[$"{section}:MaximumOutputTokens"], out var maximumTokens) ? maximumTokens : 4_000;
                options.ApiEndpoint = configuration[$"{section}:ApiEndpoint"];
            })
            .PostConfigure(options =>
            {
                options.ApiKey = configuration["OPENAI_API_KEY"]
                    ?? configuration[$"{section}:ApiKey"];
            });

        if (enabled)
        {
            services.AddOptions<OpenAiProviderOptions>().ValidateOnStart();
        }

        services.AddSingleton<IOpenAiResponsesTransport, OpenAiResponsesTransport>();
        services.AddScoped<IAiProvider, OpenAiProvider>();
        return services;
    }
}
