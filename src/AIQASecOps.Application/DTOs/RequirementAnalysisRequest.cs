namespace AIQASecOps.Application.DTOs;

public sealed record RequirementAnalysisRequest(
    string? Title,
    string? Description,
    IReadOnlyList<string?>? AcceptanceCriteria);
