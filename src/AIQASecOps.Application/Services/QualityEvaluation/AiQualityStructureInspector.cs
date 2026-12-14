using AIQASecOps.Application;
using AIQASecOps.Application.AI;
using AIQASecOps.Application.AI.QualityEvaluation;

namespace AIQASecOps.Application.Services.QualityEvaluation;

internal static class AiQualityStructureInspector
{
    private static bool IsInvalidOutputText(string? value) => string.IsNullOrWhiteSpace(value) || value.Length > RequirementAnalysisLimits.MaximumIntelligenceOutputFieldLength;
    public static int Inspect(
        RequirementIntelligenceResult analysis,
        ICollection<EvaluationFinding> findings,
        ICollection<string> missingCoverage)
    {
        var issueCount = 0;
        void AddIssue(string code, string field, string message, bool coverage = false)
        {
            findings.Add(new EvaluationFinding(code, message, EvaluationSeverity.Medium, Field: field));
            if (coverage)
            {
                missingCoverage.Add(field);
            }
            issueCount++;
        }

        if (IsInvalidOutputText(analysis.RequirementSummary))
        {
            AddIssue("structure.summary.missing", "requirementSummary", "The requirement summary is missing.", true);
        }

        CheckCollection(analysis.FunctionalRequirements, "functionalRequirements", true);
        CheckCollection(analysis.Ambiguities, "ambiguities", false);
        CheckCollection(analysis.BAClarificationQuestions, "baClarificationQuestions", true);
        CheckCollection(analysis.PositiveTestScenarios, "positiveTestScenarios", true);
        CheckCollection(analysis.NegativeTestScenarios, "negativeTestScenarios", true);
        CheckCollection(analysis.BoundaryTestScenarios, "boundaryTestScenarios", true);
        CheckCollection(analysis.FunctionalRisks, "functionalRisks", false);
        CheckCollection(analysis.SecurityRisks, "securityRisks", true);
        CheckCollection(analysis.AutomationCandidates, "automationCandidates", false);

        CheckItems(analysis.FunctionalRequirements, "functionalRequirements", item => IsInvalidOutputText(item.Statement) || !Enum.IsDefined(item.EvidenceBasis), "A functional requirement has an empty/oversized statement or invalid evidence basis.");
        CheckItems(analysis.Ambiguities, "ambiguities", item => IsInvalidOutputText(item.Gap) || IsInvalidOutputText(item.Impact), "An ambiguity is missing or has an oversized gap or impact.");
        CheckStrings(analysis.BAClarificationQuestions, "baClarificationQuestions");
        CheckScenarioItems(analysis.PositiveTestScenarios, "positiveTestScenarios");
        CheckScenarioItems(analysis.NegativeTestScenarios, "negativeTestScenarios");
        CheckScenarioItems(analysis.BoundaryTestScenarios, "boundaryTestScenarios");
        CheckItems(analysis.FunctionalRisks, "functionalRisks", item => IsInvalidOutputText(item.Description) || !Enum.IsDefined(item.Classification), "A functional risk has an empty/oversized description or invalid classification.");
        CheckItems(analysis.SecurityRisks, "securityRisks", item => IsInvalidOutputText(item.Description) || !Enum.IsDefined(item.Classification), "A security risk has an empty/oversized description or invalid classification.");
        CheckItems(analysis.AutomationCandidates, "automationCandidates", item => IsInvalidOutputText(item.Candidate) || IsInvalidOutputText(item.Rationale), "An automation candidate is missing or has an oversized name or rationale.");

        var scenarioTitles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var scenario in (analysis.PositiveTestScenarios ?? []).Concat(analysis.NegativeTestScenarios ?? []).Concat(analysis.BoundaryTestScenarios ?? []))
        {
            if (!string.IsNullOrWhiteSpace(scenario?.ScenarioTitle) && !scenarioTitles.Add(scenario.ScenarioTitle.Trim()))
            {
                AddIssue("structure.scenario.duplicate", "testScenarios", $"Scenario title '{scenario.ScenarioTitle.Trim()}' appears more than once.");
            }
        }

        if (!analysis.RequiresQaReview)
        {
            AddIssue("structure.qa_review_required", "requiresQaReview", "The response must require QA review.");
        }

        return issueCount;

        void CheckCollection<T>(IReadOnlyList<T>? values, string field, bool isCoverageSection)
        {
            if (values is null)
            {
                AddIssue("structure.section.missing", field, $"The {field} section is missing.", isCoverageSection);
            }
            else if (values.Count == 0 && isCoverageSection)
            {
                if (!missingCoverage.Contains(field, StringComparer.OrdinalIgnoreCase))
                {
                    missingCoverage.Add(field);
                    findings.Add(new EvaluationFinding("coverage.section.empty", $"The {field} section has no entries.", EvaluationSeverity.Medium, Field: field));
                }
            }
            else if (values.Count > RequirementAnalysisLimits.MaximumIntelligenceItemsPerSection)
            {
                AddIssue("structure.section.too_large", field, $"The {field} section exceeds the configured item limit.");
            }
        }

        void CheckItems<T>(IReadOnlyList<T>? values, string field, Func<T, bool> isInvalid, string message) where T : class
        {
            if (values is null) return;
            for (var index = 0; index < values.Count; index++)
            {
                if (values[index] is null || isInvalid(values[index]!))
                {
                    AddIssue("structure.item.invalid", $"{field}[{index}]", message);
                }
            }
        }

        void CheckStrings(IReadOnlyList<string>? values, string field)
        {
            if (values is null) return;
            for (var index = 0; index < values.Count; index++)
            {
                if (IsInvalidOutputText(values[index]))
                {
                    AddIssue("structure.item.invalid", $"{field}[{index}]", "A BA clarification question is empty.");
                }
            }
        }

        void CheckScenarioItems(IReadOnlyList<TestScenario>? values, string field)
        {
            if (values is null) return;
            for (var index = 0; index < values.Count; index++)
            {
                var item = values[index];
                if (item is null || string.IsNullOrWhiteSpace(item.ScenarioTitle) ||
                    string.IsNullOrWhiteSpace(item.Description) || string.IsNullOrWhiteSpace(item.ExpectedOutcome) || !Enum.IsDefined(item.Priority))
                {
                    AddIssue("structure.scenario.invalid", $"{field}[{index}]", "A test scenario has an empty title, description, expected outcome, or invalid priority.");
                }
            }
        }
    }

}
