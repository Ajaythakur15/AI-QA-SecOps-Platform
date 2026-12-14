using System.Text.Json.Serialization;

namespace AIQASecOps.Application.AI.QualityEvaluation;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum EvaluationStatus
{
    Passed,
    ReviewRequired,
    Failed
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum EvaluationSeverity
{
    Informational,
    Low,
    Medium,
    High,
    Critical
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum EvaluationClaimClassification
{
    ConfirmedByRequirement,
    ReasonableSuggestion,
    RequiresBaClarification,
    UnsupportedAssumption
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum QualityDimension
{
    RequirementUnderstanding,
    FunctionalTestCoverage,
    NegativeAndBoundaryCoverage,
    BaClarificationQuestions,
    SecurityRiskIdentification,
    AccuracyAndHallucinationControl,
    StructuredOutputValidity
}

