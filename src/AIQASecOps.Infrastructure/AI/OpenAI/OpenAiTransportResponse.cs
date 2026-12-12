namespace AIQASecOps.Infrastructure.AI.OpenAI;

public sealed record OpenAiTransportResponse(string? OutputText, bool IsRefusal, bool IsIncomplete);
