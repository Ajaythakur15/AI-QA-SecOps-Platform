namespace AIQASecOps.Application.AI.QualityEvaluation;

public sealed record QualityDimensionResult(
    QualityDimension Dimension,
    int Score,
    int MaximumScore,
    string Rationale);
