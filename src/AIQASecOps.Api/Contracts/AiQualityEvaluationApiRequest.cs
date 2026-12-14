using AIQASecOps.Application.AI;
using AIQASecOps.Application.AI.QualityEvaluation;

namespace AIQASecOps.Api.Contracts;

public sealed record AiQualityEvaluationApiRequest(
    AnalyzeRequirementRequest? Requirement,
    RequirementIntelligenceResult? AnalysisResult,
    string? EvaluatedProvider = null,
    List<EvaluationClassificationOverride>? ClassificationOverrides = null);
