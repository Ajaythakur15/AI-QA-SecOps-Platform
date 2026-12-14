namespace AIQASecOps.Application.AI.QualityEvaluation;

public sealed record AiQualityEvaluationResult(
    int OverallScore,
    bool Passed,
    EvaluationStatus Status,
    IReadOnlyList<QualityDimensionResult> DimensionScores,
    IReadOnlyList<EvaluationFinding> Findings,
    IReadOnlyList<string> MissingCoverage,
    IReadOnlyList<EvaluationFinding> UnsupportedClaims,
    IReadOnlyList<EvaluationRecommendation> Recommendations,
    string EvaluatedProvider,
    DateTime EvaluationTimestampUtc);
