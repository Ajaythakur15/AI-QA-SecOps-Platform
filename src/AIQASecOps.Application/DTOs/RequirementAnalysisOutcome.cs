namespace AIQASecOps.Application.DTOs;

public sealed record RequirementAnalysisOutcome(
    RequirementAnalysisResponse? Response,
    IReadOnlyList<RequirementAnalysisIssue> ValidationIssues)
{
    public bool IsSuccess => Response is not null && ValidationIssues.Count == 0;
}
