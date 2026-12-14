namespace AIQASecOps.Infrastructure.AI.AzureOpenAI;

public sealed class AzureOpenAiOptions
{
    public const string SectionName = "AI:AzureOpenAI";

    public bool Enabled { get; set; }

    public string? Endpoint { get; set; }

    public string? DeploymentName { get; set; }

    public string AuthenticationMode { get; set; } = "EntraId";

    public int RequestTimeoutSeconds { get; set; } = 60;

    public int MaximumOutputTokens { get; set; } = 4_000;

    public string? ApiKey { get; set; }
}