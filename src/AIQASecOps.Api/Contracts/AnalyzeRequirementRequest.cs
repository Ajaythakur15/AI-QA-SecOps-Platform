namespace AIQASecOps.Api.Contracts;

public sealed record AnalyzeRequirementRequest(
    string? Title,
    string? Description,
    List<string?>? AcceptanceCriteria);
