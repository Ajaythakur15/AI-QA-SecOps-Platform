using AIQASecOps.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AIQASecOps.Infrastructure.AI.OpenAI;

public static class OpenAiServiceCollectionExtensions
{
    public static IServiceCollection AddRequirementIntelligence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<IValidateOptions<OpenAiProviderOptions>, OpenAiProviderOptionsValidator>();

        var provider = configuration["AI:Provider"] ?? "OpenAI";
        if (string.Equals(provider, "OpenAI", StringComparison.OrdinalIgnoreCase))
        {
            AddOpenAiProvider(services, configuration);
        }
        else if (string.Equals(provider, "Ollama", StringComparison.OrdinalIgnoreCase))
        {
            AddOllamaProvider(services, configuration);
        }
        else
        {
            throw new InvalidOperationException("AI:Provider must be either OpenAI or Ollama.");
        }

        return services;
    }

    private static void AddOpenAiProvider(IServiceCollection services, IConfiguration configuration)
    {
        var section = OpenAiProviderOptions.SectionName;
        var enabled = bool.TryParse(configuration[$"{section}:Enabled"], out var isEnabled) && isEnabled;

        services.AddOptions<OpenAiProviderOptions>()
            .Configure(options =>
            {
                options.Enabled = bool.TryParse(configuration[$"{section}:Enabled"], out var configuredEnabled) && configuredEnabled;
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
    }

    private static void AddOllamaProvider(IServiceCollection services, IConfiguration configuration)
    {
        const string section = "AI:Ollama";
        var enabled = bool.TryParse(configuration[$"{section}:Enabled"], out var isEnabled) && isEnabled;

        services.AddOptions<OpenAiProviderOptions>()
            .Configure(options =>
            {
                options.Enabled = enabled;
                options.Model = configuration[$"{section}:Model"] ?? "qwen3:8b";
                options.RequestTimeoutSeconds = int.TryParse(configuration[$"{section}:RequestTimeoutSeconds"], out var timeout) ? timeout : 180;
                options.MaximumOutputTokens = int.TryParse(configuration[$"{section}:MaximumOutputTokens"], out var maximumTokens) ? maximumTokens : 3_000;
                options.ApiKey = "local-ollama";
            });

        if (enabled)
        {
            services.AddOptions<OpenAiProviderOptions>().ValidateOnStart();
        }

        services.AddSingleton<IOpenAiResponsesTransport, OllamaChatResponsesTransport>();
        services.AddScoped<IAiProvider, OpenAiProvider>();
    }
}