using AIQASecOps.Application.DTOs;

namespace AIQASecOps.Application.AI;

public sealed record RequirementIntelligenceOutcome(
    RequirementIntelligenceResult? Result,
    IReadOnlyList<RequirementAnalysisIssue> ValidationIssues)
{
    public bool IsSuccess => Result is not null && ValidationIssues.Count == 0;
}
