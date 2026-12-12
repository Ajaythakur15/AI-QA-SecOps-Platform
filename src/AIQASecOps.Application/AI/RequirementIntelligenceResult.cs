namespace AIQASecOps.Application.AI;

public sealed record RequirementIntelligenceResult(
    string RequirementSummary,
    IReadOnlyList<FunctionalRequirement> FunctionalRequirements,
    IReadOnlyList<RequirementAmbiguity> Ambiguities,
    IReadOnlyList<string> BAClarificationQuestions,
    IReadOnlyList<TestScenario> PositiveTestScenarios,
    IReadOnlyList<TestScenario> NegativeTestScenarios,
    IReadOnlyList<TestScenario> BoundaryTestScenarios,
    IReadOnlyList<RiskAssessment> FunctionalRisks,
    IReadOnlyList<RiskAssessment> SecurityRisks,
    IReadOnlyList<AutomationCandidate> AutomationCandidates,
    bool RequiresQaReview = true);
