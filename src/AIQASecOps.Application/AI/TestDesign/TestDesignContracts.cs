using System.Text.Json.Serialization;
using AIQASecOps.Application.AI.QualityEvaluation;

namespace AIQASecOps.Application.AI.TestDesign;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TestDesignType { Positive, Negative, Boundary, Validation, Security, Regression, Integration }
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TestDesignPriority { Low, Medium, High, Critical }
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TestAutomationType { PlaywrightUi, HttpClientApi, DatabaseValidation, ManualOnly }
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TraceabilityStatus { Traced, Partial, Untraced }

public sealed record TestDesignRequest(
    RequirementIntelligenceRequest? Requirement,
    RequirementIntelligenceResult? AnalysisResult,
    AiQualityEvaluationResult? EvaluationResult);

public sealed record TestDesignProviderRequest(
    RequirementIntelligenceRequest Requirement,
    RequirementIntelligenceResult AnalysisResult,
    AiQualityEvaluationResult EvaluationResult);

public sealed record TestDesignDraft(
    string? RequirementSummary,
    IReadOnlyList<TestCaseDraft>? TestCases,
    IReadOnlyList<string>? BaClarificationQuestions,
    IReadOnlyList<string>? UnsupportedAssumptions);

public sealed record TestCaseDraft(
    string? Title,
    TestDesignType Type,
    TestDesignPriority Priority,
    IReadOnlyList<string>? AcceptanceCriteriaIds,
    IReadOnlyList<string>? Preconditions,
    IReadOnlyList<TestStepDraft>? Steps,
    IReadOnlyList<string>? AssumptionsOrClarifications,
    bool AutomationCandidate,
    TestAutomationType AutomationType,
    string? AutomationReason,
    IReadOnlyList<string>? RequiredDependencies,
    IReadOnlyList<string>? MissingTechnicalInformation);

public sealed record TestStepDraft(int StepNumber, string? Action, string? ExpectedResult);
public sealed record TestDesignIssue(string Code, string Message, string? TestCaseId = null, string? Field = null);
public sealed record TestCaseStep(int StepNumber, string Action, string ExpectedResult);
public sealed record ManualTestCase(
    string TestCaseId,
    string TestCaseTitle,
    IReadOnlyList<string> RequirementReferences,
    IReadOnlyList<string> AcceptanceCriteriaIds,
    TestDesignType TestType,
    TestDesignPriority Priority,
    IReadOnlyList<string> Preconditions,
    IReadOnlyList<TestCaseStep> Steps,
    bool AutomationCandidate,
    TestAutomationType AutomationType,
    IReadOnlyList<string> AssumptionsOrClarifications,
    TraceabilityStatus TraceabilityStatus);
public sealed record TestTraceabilityEntry(string AcceptanceCriteriaId, string AcceptanceCriterion,
    IReadOnlyList<string> AnalysisEvidence, IReadOnlyList<string> TestCaseIds, bool IsCovered);
public sealed record TestCoverageSummary(int AcceptanceCriteriaCount, int CoveredAcceptanceCriteriaCount,
    int UncoveredAcceptanceCriteriaCount, decimal CoveragePercentage);
public sealed record AutomationRecommendation(string TestCaseId, TestAutomationType RecommendedType,
    TestDesignPriority Priority, string Reason, IReadOnlyList<string> RequiredDependencies,
    IReadOnlyList<string> MissingTechnicalInformation, string SuggestedFramework);
public sealed record NUnitCodeSkeleton(string TestCaseId, IReadOnlyList<string> AcceptanceCriteriaIds,
    string MethodName, string Code, bool IsExecutable);
public sealed record TestDesignResponse(string RequirementSummary, IReadOnlyList<ManualTestCase> ManualTestCases,
    TestCoverageSummary CoverageSummary, IReadOnlyList<TestTraceabilityEntry> TraceabilityMatrix,
    IReadOnlyList<string> MissingCoverage, IReadOnlyList<string> BaClarificationQuestions,
    IReadOnlyList<string> UnsupportedAssumptions, IReadOnlyList<TestDesignIssue> QualityIssues,
    IReadOnlyList<AutomationRecommendation> AutomationRecommendations,
    IReadOnlyList<NUnitCodeSkeleton> NUnitCodeSkeletons, string Provider, string Model, DateTime GenerationTimestampUtc);
public sealed record TestDesignOutcome(TestDesignResponse? Result, IReadOnlyList<TestDesignIssue> ValidationIssues)
{
    public bool IsSuccess => Result is not null && ValidationIssues.Count == 0;
}

