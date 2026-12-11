namespace AIQASecOps.Application.DTOs;

public sealed record RequirementAnalysisResult(
    Guid RequirementId,
    bool IsValid,
    IReadOnlyList<RequirementAnalysisIssue> Issues,
    IReadOnlyList<AcceptanceCriterionAnalysis> AcceptanceCriteria);
