namespace AIQASecOps.Application.AI.QualityEvaluation;

public sealed record EvaluationRecommendation(
    string Code,
    string Recommendation,
    EvaluationSeverity Priority);
