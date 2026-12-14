namespace AIQASecOps.Application.AI.QualityEvaluation;

public sealed record EvaluationFinding(
    string Code,
    string Message,
    EvaluationSeverity Severity,
    EvaluationClaimClassification? Classification = null,
    string? Field = null,
    EvaluationClaimClassification? OriginalClassification = null,
    string? ReviewerNote = null,
    string FindingId = "");
