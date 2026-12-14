using AIQASecOps.Application.AI;
using AIQASecOps.Application.AI.QualityEvaluation;

namespace AIQASecOps.Application.Services.QualityEvaluation;

internal static class AiQualityScorer
{
    private static readonly string[] SecurityKeywords =
    [
        "password", "credential", "login", "authentication", "authorization", "payment", "card", "file", "upload", "malware", "personal data", "sensitive", "security", "fraud", "account", "token", "privacy", "encrypt", "unauthorized"
    ];

    public static IReadOnlyList<QualityDimensionResult> ScoreDimensions(
        RequirementIntelligenceRequest requirement,
        RequirementIntelligenceResult analysis,
        IReadOnlyCollection<EvaluationFinding> findings,
        int structureIssueCount,
        IReadOnlyCollection<string> missingCoverage)
    {
        var functional = analysis.FunctionalRequirements ?? [];
        var explicitClaims = functional.Where(item => item is not null && item.EvidenceBasis == EvidenceBasis.ExplicitFromInput).ToArray();
        var traceableExplicit = explicitClaims.Count(item => !string.IsNullOrWhiteSpace(item.SourceExcerpt) &&
            new[] { requirement.Title, requirement.Description }.Concat(requirement.AcceptanceCriteria ?? Array.Empty<string?>())
                .Any(source => source is not null && source.Contains(item.SourceExcerpt, StringComparison.OrdinalIgnoreCase)));
        var traceabilityScore = explicitClaims.Length == 0 || traceableExplicit == explicitClaims.Length ? 5 : (int)Math.Round(5d * traceableExplicit / explicitClaims.Length, MidpointRounding.ToZero);
        var understanding = (string.IsNullOrWhiteSpace(analysis.RequirementSummary) ? 0 : 5) + (functional.Any(item => item is not null && !string.IsNullOrWhiteSpace(item.Statement)) ? 5 : 0) + traceabilityScore;

        var positiveCount = (analysis.PositiveTestScenarios ?? []).Count(scenario => scenario is not null && !string.IsNullOrWhiteSpace(scenario.Description));
        var criteria = (requirement.AcceptanceCriteria ?? Array.Empty<string?>()).Where(value => !string.IsNullOrWhiteSpace(value)).ToArray();
        var missingCriterionCount = missingCoverage.Count(value => value.StartsWith("Acceptance criterion ", StringComparison.Ordinal));
        var criterionCoverage = criteria.Length == 0 ? 0 : (int)Math.Round(12d * (criteria.Length - missingCriterionCount) / criteria.Length, MidpointRounding.ToZero);
        var functionalCoverage = (positiveCount > 0 ? 8 : 0) + criterionCoverage;

        var negativeCount = (analysis.NegativeTestScenarios ?? []).Count(scenario => scenario is not null && !string.IsNullOrWhiteSpace(scenario.Description));
        var boundaryCount = (analysis.BoundaryTestScenarios ?? []).Count(scenario => scenario is not null && !string.IsNullOrWhiteSpace(scenario.Description));
        var negativeBoundary = (negativeCount > 0 ? 8 : 0) + (boundaryCount > 0 ? 7 : 0);

        var questions = (analysis.BAClarificationQuestions ?? []).Count(question => !string.IsNullOrWhiteSpace(question));
        var ambiguityCount = (analysis.Ambiguities ?? []).Count(item => item is not null && !string.IsNullOrWhiteSpace(item.Gap));
        var questionCoverage = ambiguityCount == 0 ? (questions > 0 ? 5 : 0) : (int)Math.Round(5d * Math.Min(questions, ambiguityCount) / ambiguityCount, MidpointRounding.ToZero);
        var clarification = (questions > 0 ? 10 : 0) + questionCoverage;

        var securityRisks = analysis.SecurityRisks ?? [];
        var securityRiskDescriptions = securityRisks.Where(risk => risk is not null).Select(risk => risk.Description ?? string.Empty).ToArray();
        var securityTermsInRequirement = SecurityKeywords.Where(keyword =>
            (requirement.Title?.Contains(keyword, StringComparison.OrdinalIgnoreCase) ?? false) ||
            (requirement.Description?.Contains(keyword, StringComparison.OrdinalIgnoreCase) ?? false) ||
            (requirement.AcceptanceCriteria?.Any(criterion => criterion?.Contains(keyword, StringComparison.OrdinalIgnoreCase) == true) ?? false)).ToArray();
        var relevantSecurityRisk = securityTermsInRequirement.Length == 0
            ? securityRiskDescriptions.Length > 0
            : securityTermsInRequirement.Any(term => securityRiskDescriptions.Any(description => description.Contains(term, StringComparison.OrdinalIgnoreCase)));
        var security = (securityRiskDescriptions.Length > 0 ? 10 : 0) + (relevantSecurityRisk ? 5 : 0);

        var unsupportedCount = findings.Count(finding => finding.Classification == EvaluationClaimClassification.UnsupportedAssumption);
        var accuracy = Math.Max(0, 15 - Math.Min(15, unsupportedCount * 5));
        var structured = Math.Max(0, 5 - structureIssueCount);

        return
        [
            new(QualityDimension.RequirementUnderstanding, understanding, 15, "5 points each for a summary, functional requirements, and traceable explicit claims."),
            new(QualityDimension.FunctionalTestCoverage, functionalCoverage, 20, $"8 points for positive scenarios; 12 points prorated over lexical coverage of {criteria.Length} acceptance criteria."),
            new(QualityDimension.NegativeAndBoundaryCoverage, negativeBoundary, 15, "8 points for negative scenarios and 7 points for boundary scenarios."),
            new(QualityDimension.BaClarificationQuestions, clarification, 15, "10 points for at least one question and 5 points for matching identified ambiguities."),
            new(QualityDimension.SecurityRiskIdentification, security, 15, "10 points for security risks and 5 points for a lexical match to security-related requirement terms."),
            new(QualityDimension.AccuracyAndHallucinationControl, accuracy, 15, $"Starts at 15; subtracts 5 per unsupported-assumption classification. {unsupportedCount} currently classified unsupported."),
            new(QualityDimension.StructuredOutputValidity, structured, 5, $"Starts at 5; subtracts 1 for each detected structure issue. {structureIssueCount} issues detected.")
        ];
    }

}


