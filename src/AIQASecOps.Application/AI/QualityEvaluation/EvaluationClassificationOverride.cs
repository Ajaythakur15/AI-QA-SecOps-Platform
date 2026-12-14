namespace AIQASecOps.Application.AI.QualityEvaluation;

public sealed record EvaluationClassificationOverride(
    string FindingId,
    EvaluationClaimClassification Classification,
    string? ReviewerNote = null);
