using AIQASecOps.Application.AI;
using AIQASecOps.Application.AI.QualityEvaluation;

namespace AIQASecOps.Api.Contracts;

public sealed record GenerateTestDesignApiRequest(
    AnalyzeRequirementRequest? Requirement,
    RequirementIntelligenceResult? AnalysisResult,
    AiQualityEvaluationResult? EvaluationResult);
