using System.Globalization;
using System.Text.RegularExpressions;
using AIQASecOps.Application.AI;
using AIQASecOps.Application.AI.QualityEvaluation;

namespace AIQASecOps.Application.Services.QualityEvaluation;

internal static class AiQualityClaimAnalyzer
{
    private static readonly Regex NumericBusinessRule = new(
        @"\b(?:exactly\s+|after\s+(?:exactly\s+)?|within\s+|at\s+least\s+|at\s+most\s+|no\s+more\s+than\s+|more\s+than\s+|less\s+than\s+|maximum(?:\s+of)?\s+|minimum(?:\s+of)?\s+|limit(?:\s+of)?\s+|up\s+to\s+)(?<number>\d+|zero|one|two|three|four|five|six|seven|eight|nine|ten)\b(?<context>(?:\s+[\p{L}\p{N}-]+){0,5})",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly HashSet<string> OutputCountTerms = new(StringComparer.OrdinalIgnoreCase)
    {
        "scenario", "scenarios", "test", "tests", "question", "questions", "requirement", "requirements", "risk", "risks", "recommendation", "recommendations", "finding", "findings", "section", "sections", "candidate", "candidates", "example", "examples", "coverage"
    };
    public static void AddFindings(
        RequirementIntelligenceRequest requirement,
        RequirementIntelligenceResult analysis,
        ICollection<EvaluationFinding> findings)
    {
        var sourceTexts = new[] { requirement.Title, requirement.Description }
            .Concat(requirement.AcceptanceCriteria ?? Array.Empty<string?>())
            .Where(text => !string.IsNullOrWhiteSpace(text))
            .Cast<string>()
            .ToArray();

        var explicitFindings = new HashSet<string>(StringComparer.Ordinal);
        var index = 0;
        foreach (var claim in analysis.FunctionalRequirements ?? [])
        {
            if (claim is null) { index++; continue; }
            if (claim.EvidenceBasis == EvidenceBasis.SuggestionForReview)
            {
                findings.Add(new EvaluationFinding(
                    "claim.suggestion",
                    $"Review this AI-generated suggestion: {claim.Statement}",
                    EvaluationSeverity.Informational,
                    EvaluationClaimClassification.ReasonableSuggestion,
                    $"functionalRequirements[{index}]"));
            }
            else
            {
                var confirmed = !string.IsNullOrWhiteSpace(claim.SourceExcerpt) && sourceTexts.Any(text => text.Contains(claim.SourceExcerpt, StringComparison.OrdinalIgnoreCase));
                var classification = confirmed ? EvaluationClaimClassification.ConfirmedByRequirement : EvaluationClaimClassification.UnsupportedAssumption;
                explicitFindings.Add(claim.SourceExcerpt ?? string.Empty);
                findings.Add(new EvaluationFinding(
                    confirmed ? "claim.confirmed" : "claim.explicit_untraceable",
                    confirmed
                        ? $"The explicit functional requirement cites source text: {claim.SourceExcerpt}"
                        : $"The explicit functional requirement has no matching source excerpt: {claim.Statement}",
                    confirmed ? EvaluationSeverity.Informational : EvaluationSeverity.High,
                    classification,
                    $"functionalRequirements[{index}]"));
            }
            index++;
        }

        index = 0;
        foreach (var ambiguity in analysis.Ambiguities ?? [])
        {
            if (ambiguity is not null)
            {
                findings.Add(new EvaluationFinding(
                    "claim.requires_clarification",
                    $"Confirm this information gap with a business analyst: {ambiguity.Gap}",
                    EvaluationSeverity.Low,
                    EvaluationClaimClassification.RequiresBaClarification,
                    $"ambiguities[{index}]"));
            }
            index++;
        }

        var sourceNumberValues = NumericBusinessRule.Matches(string.Join(" ", sourceTexts))
            .Select(match => ParseNumber(match.Groups["number"].Value))
            .Where(value => value.HasValue)
            .Select(value => value!.Value)
            .ToHashSet();
        var seenClaims = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (text, field) in GetAnalysisText(analysis))
        {
            foreach (Match match in NumericBusinessRule.Matches(text))
            {
                var number = ParseNumber(match.Groups["number"].Value);
                var contextTerms = RequirementTextMatcher.GetTerms(match.Groups["context"].Value);
                if (contextTerms.Any(OutputCountTerms.Contains)) continue;
                var sourceHasContext = contextTerms.Any(term => sourceTexts.Any(source => source.Contains(term, StringComparison.OrdinalIgnoreCase)));
                if (number.HasValue && sourceNumberValues.Contains(number.Value) && sourceHasContext)
                {
                    continue;
                }

                var claimText = Regex.Replace(match.Value, @"\s+", " ").Trim();
                if (!seenClaims.Add(claimText)) continue;
                findings.Add(new EvaluationFinding(
                    "claim.unsupported_numeric_rule",
                    $"Potential unsupported numeric business rule: '{claimText}'. Verify that its value and policy are stated in the requirement.",
                    EvaluationSeverity.High,
                    EvaluationClaimClassification.UnsupportedAssumption,
                    field));
            }
        }
    }

    private static IReadOnlyList<(string Text, string Field)> GetAnalysisText(RequirementIntelligenceResult analysis)
    {
        var values = new List<(string, string)> { (analysis.RequirementSummary ?? string.Empty, "requirementSummary") };
        Add(analysis.FunctionalRequirements, "functionalRequirements", item => [item.Statement, item.SourceExcerpt]);
        Add(analysis.Ambiguities, "ambiguities", item => [item.Gap, item.Impact]);
        Add(analysis.BAClarificationQuestions, "baClarificationQuestions", item => [item]);
        Add(analysis.PositiveTestScenarios, "positiveTestScenarios", item => [item.ScenarioTitle, item.Description, item.ExpectedOutcome]);
        Add(analysis.NegativeTestScenarios, "negativeTestScenarios", item => [item.ScenarioTitle, item.Description, item.ExpectedOutcome]);
        Add(analysis.BoundaryTestScenarios, "boundaryTestScenarios", item => [item.ScenarioTitle, item.Description, item.ExpectedOutcome]);
        Add(analysis.FunctionalRisks, "functionalRisks", item => [item.Description]);
        Add(analysis.SecurityRisks, "securityRisks", item => [item.Description]);
        Add(analysis.AutomationCandidates, "automationCandidates", item => [item.Candidate, item.Rationale]);
        return values;

        void Add<T>(IReadOnlyList<T>? collection, string field, Func<T, IEnumerable<string?>> select) where T : class
        {
            if (collection is null) return;
            foreach (var item in collection)
            {
                if (item is null) continue;
                values.AddRange(select(item).Where(text => !string.IsNullOrWhiteSpace(text)).Select(text => (text!, field)));
            }
        }
    }

    private static int? ParseNumber(string value)
    {
        if (int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var number)) return number;
        return value.ToLowerInvariant() switch
        {
            "zero" => 0, "one" => 1, "two" => 2, "three" => 3, "four" => 4,
            "five" => 5, "six" => 6, "seven" => 7, "eight" => 8, "nine" => 9, "ten" => 10,
            _ => null
        };
    }

    public static void FindMissingCriterionCoverage(
        RequirementIntelligenceRequest requirement,
        RequirementIntelligenceResult analysis,
        ICollection<EvaluationFinding> findings,
        ICollection<string> missingCoverage)
    {
        var scenarios = (analysis.PositiveTestScenarios ?? []).Concat(analysis.NegativeTestScenarios ?? [])
            .Where(scenario => scenario is not null)
            .Select(scenario => $"{scenario.ScenarioTitle} {scenario.Description} {scenario.ExpectedOutcome}")
            .ToArray();

        var index = 0;
        foreach (var criterion in requirement.AcceptanceCriteria ?? Array.Empty<string?>())
        {
            if (string.IsNullOrWhiteSpace(criterion)) { index++; continue; }
            var criterionTerms = RequirementTextMatcher.GetTerms(criterion);
            var bestOverlap = scenarios.Select(scenario =>
            {
                var scenarioTerms = RequirementTextMatcher.GetTerms(scenario);
                return criterionTerms.Count == 0 ? 0 : criterionTerms.Count(scenarioTerms.Contains);
            }).DefaultIfEmpty(0).Max();
            var requiredOverlap = criterionTerms.Count == 0 ? 1 : Math.Max(1, (int)Math.Ceiling(criterionTerms.Count * 0.4));
            if (bestOverlap < requiredOverlap)
            {
                var description = $"Acceptance criterion {index + 1} has no matching positive or negative test scenario: {criterion}";
                missingCoverage.Add(description);
                findings.Add(new EvaluationFinding(
                    "coverage.acceptance_criterion_missing",
                    description,
                    EvaluationSeverity.Medium,
                    EvaluationClaimClassification.RequiresBaClarification,
                    $"acceptanceCriteria[{index}]"));
            }
            index++;
        }
    }

}
