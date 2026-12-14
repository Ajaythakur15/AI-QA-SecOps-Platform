using AIQASecOps.Application.AI.QualityEvaluation;

namespace AIQASecOps.Application.AI;

public sealed record AiQualityEvaluationOutcome(
    AiQualityEvaluationResult? Result,
    IReadOnlyList<AIQASecOps.Application.DTOs.RequirementAnalysisIssue> ValidationIssues)
{
    public bool IsSuccess => Result is not null && ValidationIssues.Count == 0;
}
