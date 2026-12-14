using AIQASecOps.Application.Interfaces;
using AIQASecOps.Infrastructure.AI.AzureOpenAI;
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
        services.AddSingleton<IValidateOptions<AzureOpenAiOptions>, AzureOpenAiOptionsValidator>();

        var provider = configuration["AI:Provider"] ?? "OpenAI";
        if (string.Equals(provider, "OpenAI", StringComparison.OrdinalIgnoreCase))
        {
            AddOpenAiProvider(services, configuration);
        }
        else if (string.Equals(provider, "Ollama", StringComparison.OrdinalIgnoreCase))
        {
            AddOllamaProvider(services, configuration);
        }
        else if (string.Equals(provider, "AzureOpenAI", StringComparison.OrdinalIgnoreCase))
        {
            AddAzureOpenAiProvider(services, configuration);
        }
        else
        {
            throw new InvalidOperationException("AI:Provider must be OpenAI, Ollama, or AzureOpenAI.");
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
        services.AddScoped<IAiProvider, OllamaProvider>();
    }

    private static void AddAzureOpenAiProvider(IServiceCollection services, IConfiguration configuration)
    {
        const string section = AzureOpenAiOptions.SectionName;
        var enabled = bool.TryParse(configuration[$"{section}:Enabled"], out var isEnabled) && isEnabled;

        services.AddOptions<AzureOpenAiOptions>()
            .Configure(options =>
            {
                options.Enabled = bool.TryParse(configuration[$"{section}:Enabled"], out var configuredEnabled) && configuredEnabled;
                options.Endpoint = configuration[$"{section}:Endpoint"];
                options.DeploymentName = configuration[$"{section}:DeploymentName"];
                options.AuthenticationMode = configuration[$"{section}:AuthenticationMode"] ?? "EntraId";
                options.RequestTimeoutSeconds = int.TryParse(configuration[$"{section}:RequestTimeoutSeconds"], out var timeout) ? timeout : 60;
                options.MaximumOutputTokens = int.TryParse(configuration[$"{section}:MaximumOutputTokens"], out var maximumTokens) ? maximumTokens : 4_000;
            })
            .PostConfigure(options =>
            {
                options.ApiKey = configuration["AZURE_OPENAI_API_KEY"]
                    ?? configuration[$"{section}:ApiKey"];
            });

        if (enabled)
        {
            services.AddOptions<AzureOpenAiOptions>().ValidateOnStart();
        }

        services.AddSingleton<IOpenAiResponsesTransport, AzureOpenAiResponsesTransport>();
        services.AddScoped<IAiProvider, AzureOpenAiProvider>();
    }
}