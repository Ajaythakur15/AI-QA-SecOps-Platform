namespace AIQASecOps.Application.AI.QualityEvaluation;

public sealed record AiQualityEvaluationRequest(
    RequirementIntelligenceRequest? Requirement,
    RequirementIntelligenceResult? AnalysisResult,
    string? EvaluatedProvider = null,
    IReadOnlyList<EvaluationClassificationOverride>? ClassificationOverrides = null);
