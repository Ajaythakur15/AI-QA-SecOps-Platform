namespace AIQASecOps.Application.AI;

public sealed record RequirementIntelligenceRequest(
    string? Title,
    string? Description,
    IReadOnlyList<string?>? AcceptanceCriteria);
