using AIQASecOps.Application.AI;
using AIQASecOps.Application.DTOs;

namespace AIQASecOps.Application.Validation;

public static class RequirementIntelligenceResultValidator
{
    public static IReadOnlyList<RequirementAnalysisIssue> Validate(
        RequirementIntelligenceResult? result,
        RequirementIntelligenceRequest request)
    {
        var issues = new List<RequirementAnalysisIssue>();
        if (result is null)
        {
            return [new RequirementAnalysisIssue("ai.output.required", "result", "The AI response was empty.")];
        }

        ValidateText(result.RequirementSummary, "requirementSummary", issues);
        if (result.FunctionalRequirements is null || result.FunctionalRequirements.Count == 0)
        {
            issues.Add(new RequirementAnalysisIssue(
                "ai.functional_requirements.required",
                "functionalRequirements",
                "At least one functional requirement is required."));
        }
        else
        {
            ValidateCollectionSize(result.FunctionalRequirements.Count, "functionalRequirements", issues);
            var sourceParts = new[] { request.Title, request.Description }
                .Concat(request.AcceptanceCriteria ?? Array.Empty<string?>())
                .Where(value => value is not null)
                .Cast<string>()
                .ToArray();

            foreach (var item in result.FunctionalRequirements)
            {
                if (item is null)
                {
                    issues.Add(new RequirementAnalysisIssue("ai.functional_requirement.required", "functionalRequirements", "Functional requirements cannot contain null entries."));
                    continue;
                }

                ValidateText(item.Statement, "functionalRequirements.statement", issues);
                ValidateText(item.SourceExcerpt, "functionalRequirements.sourceExcerpt", issues, allowEmpty: true);
                if (!Enum.IsDefined(item.EvidenceBasis))
                {
                    issues.Add(new RequirementAnalysisIssue("ai.evidence_basis.invalid", "functionalRequirements.evidenceBasis", "Functional requirement evidence basis is invalid."));
                }
                else if (item.EvidenceBasis == EvidenceBasis.ExplicitFromInput &&
                    (string.IsNullOrWhiteSpace(item.SourceExcerpt) || !sourceParts.Any(sourcePart => sourcePart.Contains(item.SourceExcerpt, StringComparison.Ordinal))))
                {
                    issues.Add(new RequirementAnalysisIssue("ai.evidence_basis.unsupported", "functionalRequirements.sourceExcerpt", "Explicit requirements must cite text found in the submitted requirement."));
                }
                else if (item.EvidenceBasis == EvidenceBasis.SuggestionForReview && !string.IsNullOrEmpty(item.SourceExcerpt))
                {
                    issues.Add(new RequirementAnalysisIssue("ai.suggestion.source_excerpt", "functionalRequirements.sourceExcerpt", "Suggested requirements must not be presented as direct input facts."));
                }
            }
        }

        ValidateCollectionSize(result.Ambiguities?.Count ?? 0, "ambiguities", issues);
        if (result.Ambiguities is null)
        {
            issues.Add(new RequirementAnalysisIssue("ai.section.required", "ambiguities", "Ambiguity collections must be present."));
        }
        if (result.Ambiguities is not null)
        {
            foreach (var ambiguity in result.Ambiguities)
            {
                if (ambiguity is null)
                {
                    issues.Add(new RequirementAnalysisIssue("ai.ambiguity.required", "ambiguities", "Ambiguity entries cannot be null."));
                    continue;
                }

                ValidateText(ambiguity.Gap, "ambiguities.gap", issues);
                ValidateText(ambiguity.Impact, "ambiguities.impact", issues);
            }
        }

        ValidateStringCollection(result.BAClarificationQuestions, "baClarificationQuestions", issues);
        if (result.Ambiguities is { Count: > 0 } && result.BAClarificationQuestions is { Count: 0 })
        {
            issues.Add(new RequirementAnalysisIssue("ai.clarification_question.required", "baClarificationQuestions", "Clarification questions are required when information gaps are identified."));
        }
        else if (result.Ambiguities is { Count: > 0 } ambiguities &&
            result.BAClarificationQuestions is { } questions && questions.Count < ambiguities.Count)
        {
            issues.Add(new RequirementAnalysisIssue("ai.clarification_question.incomplete", "baClarificationQuestions", "Each identified information gap must have a BA clarification question."));
        }

        ValidateScenarios(result.PositiveTestScenarios, "positiveTestScenarios", issues);
        ValidateScenarios(result.NegativeTestScenarios, "negativeTestScenarios", issues);
        ValidateScenarios(result.BoundaryTestScenarios, "boundaryTestScenarios", issues);
        ValidateRisks(result.FunctionalRisks, "functionalRisks", issues);
        ValidateRisks(result.SecurityRisks, "securityRisks", issues);
        ValidateCollectionSize(result.AutomationCandidates?.Count ?? 0, "automationCandidates", issues);
        if (result.AutomationCandidates is null)
        {
            issues.Add(new RequirementAnalysisIssue("ai.section.required", "automationCandidates", "Automation candidate collections must be present."));
        }
        if (result.AutomationCandidates is not null)
        {
            foreach (var candidate in result.AutomationCandidates)
            {
                if (candidate is null)
                {
                    issues.Add(new RequirementAnalysisIssue("ai.automation_candidate.required", "automationCandidates", "Automation candidates cannot contain null entries."));
                    continue;
                }

                ValidateText(candidate.Candidate, "automationCandidates.candidate", issues);
                ValidateText(candidate.Rationale, "automationCandidates.rationale", issues);
            }
        }

        if (!result.RequiresQaReview)
        {
            issues.Add(new RequirementAnalysisIssue("ai.review_required", "requiresQaReview", "AI-generated analysis must remain subject to QA review."));
        }

        return issues.AsReadOnly();
    }

    private static void ValidateScenarios(
        IReadOnlyList<TestScenario>? scenarios,
        string field,
        ICollection<RequirementAnalysisIssue> issues)
    {
        ValidateCollectionSize(scenarios?.Count ?? 0, field, issues);
        if (scenarios is null)
        {
            issues.Add(new RequirementAnalysisIssue("ai.section.required", field, "Scenario collections must be present."));
            return;
        }

        var titles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var scenario in scenarios)
        {
            if (scenario is null)
            {
                issues.Add(new RequirementAnalysisIssue("ai.scenario.required", field, "Scenario entries cannot be null."));
                continue;
            }

            ValidateText(scenario.ScenarioTitle, $"{field}.scenarioTitle", issues);
            ValidateText(scenario.Description, $"{field}.description", issues);
            ValidateText(scenario.ExpectedOutcome, $"{field}.expectedOutcome", issues);
            if (!Enum.IsDefined(scenario.Priority))
            {
                issues.Add(new RequirementAnalysisIssue("ai.scenario.priority.invalid", $"{field}.priority", "Scenario priority is invalid."));
            }

            if (!string.IsNullOrWhiteSpace(scenario.ScenarioTitle) && !titles.Add(scenario.ScenarioTitle.Trim()))
            {
                issues.Add(new RequirementAnalysisIssue("ai.scenario.duplicate", field, "Scenario titles must be unique within each scenario section."));
            }
        }
    }

    private static void ValidateRisks(
        IReadOnlyList<RiskAssessment>? risks,
        string field,
        ICollection<RequirementAnalysisIssue> issues)
    {
        ValidateCollectionSize(risks?.Count ?? 0, field, issues);
        if (risks is null)
        {
            issues.Add(new RequirementAnalysisIssue("ai.section.required", field, "Risk collections must be present."));
            return;
        }

        foreach (var risk in risks)
        {
            if (risk is null)
            {
                issues.Add(new RequirementAnalysisIssue("ai.risk.required", field, "Risk entries cannot be null."));
                continue;
            }

            ValidateText(risk.Description, $"{field}.description", issues);
            if (!Enum.IsDefined(risk.Classification))
            {
                issues.Add(new RequirementAnalysisIssue("ai.risk.classification.invalid", $"{field}.classification", "Risk classification is invalid."));
            }
        }
    }

    private static void ValidateStringCollection(
        IReadOnlyList<string>? values,
        string field,
        ICollection<RequirementAnalysisIssue> issues)
    {
        ValidateCollectionSize(values?.Count ?? 0, field, issues);
        if (values is null)
        {
            issues.Add(new RequirementAnalysisIssue("ai.section.required", field, "Question collections must be present."));
            return;
        }

        foreach (var value in values)
        {
            ValidateText(value, field, issues);
        }
    }

    private static void ValidateText(
        string? value,
        string field,
        ICollection<RequirementAnalysisIssue> issues,
        bool allowEmpty = false)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            if (!allowEmpty)
            {
                issues.Add(new RequirementAnalysisIssue("ai.field.required", field, "AI output fields must not be empty."));
            }
        }
        else if (value.Length > RequirementAnalysisLimits.MaximumIntelligenceOutputFieldLength)
        {
            issues.Add(new RequirementAnalysisIssue("ai.field.max_length", field, $"AI output fields must not exceed {RequirementAnalysisLimits.MaximumIntelligenceOutputFieldLength} characters."));
        }
    }

    private static void ValidateCollectionSize(int count, string field, ICollection<RequirementAnalysisIssue> issues)
    {
        if (count > RequirementAnalysisLimits.MaximumIntelligenceItemsPerSection)
        {
            issues.Add(new RequirementAnalysisIssue("ai.collection.max_count", field, $"AI output sections must not exceed {RequirementAnalysisLimits.MaximumIntelligenceItemsPerSection} entries."));
        }
    }
}
