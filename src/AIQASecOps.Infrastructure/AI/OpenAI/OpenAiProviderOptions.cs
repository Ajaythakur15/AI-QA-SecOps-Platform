namespace AIQASecOps.Infrastructure.AI.OpenAI;

public sealed class OpenAiProviderOptions
{
    public const string SectionName = "AI:OpenAI";

    public bool Enabled { get; set; }

    public string? Model { get; set; }

    public int RequestTimeoutSeconds { get; set; } = 45;

    public int MaximumOutputTokens { get; set; } = 4_000;

    public string? ApiEndpoint { get; set; }

    public string? ApiKey { get; set; }
}
