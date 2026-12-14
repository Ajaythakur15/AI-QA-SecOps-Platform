using System.Globalization;
using System.Text.RegularExpressions;
using AIQASecOps.Application;
using AIQASecOps.Application.AI;
using AIQASecOps.Application.AI.QualityEvaluation;
using AIQASecOps.Application.DTOs;
using AIQASecOps.Application.Interfaces;
using AIQASecOps.Application.Validation;

namespace AIQASecOps.Application.Services.QualityEvaluation;

public sealed class AiQualityEvaluationService : IAiQualityEvaluationService
{
    private const int PassThreshold = 70;
    private const int ReviewThreshold = 50;
    private const int MaximumOverrides = 50;
    private const int MaximumProviderNameLength = 100;
    private const int MaximumReviewerNoteLength = 500;
    public Task<AiQualityEvaluationOutcome> EvaluateAsync(
        AiQualityEvaluationRequest? request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var issues = new List<RequirementAnalysisIssue>();
        if (request is null)
        {
            return Task.FromResult(Invalid("evaluation.request.required", "request", "A JSON evaluation request body is required."));
        }

        if (request.Requirement is null)
        {
            issues.Add(new RequirementAnalysisIssue("evaluation.requirement.required", "requirement", "The original requirement is required."));
        }
        else
        {
            var validation = RequirementAnalysisRequestValidator.ValidateAndCreate(new RequirementAnalysisRequest(
                request.Requirement.Title,
                request.Requirement.Description,
                request.Requirement.AcceptanceCriteria));
            issues.AddRange(validation.Issues);
        }

        if (request.AnalysisResult is null)
        {
            issues.Add(new RequirementAnalysisIssue("evaluation.analysis.required", "analysisResult", "The AI analysis result is required."));
        }

        var providerName = string.IsNullOrWhiteSpace(request.EvaluatedProvider) ? "Unspecified" : request.EvaluatedProvider.Trim();
        if (providerName.Length > MaximumProviderNameLength)
        {
            issues.Add(new RequirementAnalysisIssue("evaluation.provider.max_length", "evaluatedProvider", $"Provider metadata must not exceed {MaximumProviderNameLength} characters."));
        }

        var overrides = request.ClassificationOverrides ?? Array.Empty<EvaluationClassificationOverride>();
        if (overrides.Count > MaximumOverrides)
        {
            issues.Add(new RequirementAnalysisIssue("evaluation.overrides.max_count", "classificationOverrides", $"No more than {MaximumOverrides} classification overrides are allowed."));
        }
        var overrideIds = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < overrides.Count; index++)
        {
            var item = overrides[index];
            if (item is null || string.IsNullOrWhiteSpace(item.FindingId))
            {
                issues.Add(new RequirementAnalysisIssue("evaluation.override.finding_required", $"classificationOverrides[{index}].findingId", "Each classification override must identify a finding ID."));
                continue;
            }
            if (item.FindingId.Length > MaximumProviderNameLength)
            {
                issues.Add(new RequirementAnalysisIssue("evaluation.override.finding_max_length", $"classificationOverrides[{index}].findingId", $"Finding IDs must not exceed {MaximumProviderNameLength} characters."));
            }
            if (!overrideIds.Add(item.FindingId))
            {
                issues.Add(new RequirementAnalysisIssue("evaluation.override.duplicate", $"classificationOverrides[{index}].findingId", "A finding can only be overridden once per evaluation."));
            }
            if (!Enum.IsDefined(item.Classification))
            {
                issues.Add(new RequirementAnalysisIssue("evaluation.override.classification_invalid", $"classificationOverrides[{index}].classification", "The override classification is invalid."));
            }
            if (item.ReviewerNote?.Length > MaximumReviewerNoteLength)
            {
                issues.Add(new RequirementAnalysisIssue("evaluation.override.note_max_length", $"classificationOverrides[{index}].reviewerNote", $"Reviewer notes must not exceed {MaximumReviewerNoteLength} characters."));
            }
        }

        if (issues.Count > 0)
        {
            return Task.FromResult(new AiQualityEvaluationOutcome(null, issues.AsReadOnly()));
        }

        var requirement = request.Requirement!;
        var analysis = request.AnalysisResult!;
        var findings = new List<EvaluationFinding>();
        var missingCoverage = new List<string>();
        var recommendations = new List<EvaluationRecommendation>();
        var structureIssues = AiQualityStructureInspector.Inspect(analysis, findings, missingCoverage);
        AiQualityClaimAnalyzer.AddFindings(requirement, analysis, findings);
        AiQualityClaimAnalyzer.FindMissingCriterionCoverage(requirement, analysis, findings, missingCoverage);

        for (var index = 0; index < findings.Count; index++)
        {
            findings[index] = findings[index] with { FindingId = $"finding-{index + 1:D4}" };
        }

        foreach (var classificationOverride in overrides)
        {
            var matching = findings.Where(finding => finding.FindingId == classificationOverride.FindingId && finding.Classification is not null).ToArray();
            if (matching.Length == 0)
            {
                issues.Add(new RequirementAnalysisIssue(
                    "evaluation.override.finding_unknown",
                    "classificationOverrides",
                    $"No classifiable finding exists with ID '{classificationOverride.FindingId}'."));
                continue;
            }

            for (var index = 0; index < findings.Count; index++)
            {
                if (findings[index].FindingId == classificationOverride.FindingId && findings[index].Classification is { } original)
                {
                    findings[index] = findings[index] with
                    {
                        Classification = classificationOverride.Classification,
                        OriginalClassification = original,
                        ReviewerNote = string.IsNullOrWhiteSpace(classificationOverride.ReviewerNote) ? null : classificationOverride.ReviewerNote.Trim()
                    };
                }
            }
        }

        if (issues.Count > 0)
        {
            return Task.FromResult(new AiQualityEvaluationOutcome(null, issues.AsReadOnly()));
        }

        var dimensions = AiQualityScorer.ScoreDimensions(requirement, analysis, findings, structureIssues, missingCoverage);
        AddRecommendations(findings, missingCoverage, recommendations);
        recommendations.Add(new EvaluationRecommendation(
            "evaluation.human_review",
            "Have a QA or business analyst review the analysis and its classifications before using it in delivery decisions.",
            EvaluationSeverity.Informational));

        var score = dimensions.Sum(dimension => dimension.Score);
        var unsupportedClaims = findings
            .Where(finding => finding.Classification == EvaluationClaimClassification.UnsupportedAssumption)
            .ToArray();
        var passed = score >= PassThreshold && unsupportedClaims.Length == 0;
        var status = passed
            ? EvaluationStatus.Passed
            : score >= ReviewThreshold ? EvaluationStatus.ReviewRequired : EvaluationStatus.Failed;

        var result = new AiQualityEvaluationResult(
            score,
            passed,
            status,
            dimensions,
            findings.AsReadOnly(),
            missingCoverage.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            unsupportedClaims,
            recommendations.AsReadOnly(),
            providerName,
            DateTime.UtcNow);
        return Task.FromResult(new AiQualityEvaluationOutcome(result, Array.Empty<RequirementAnalysisIssue>()));
    }

    private static AiQualityEvaluationOutcome Invalid(string code, string field, string message) =>
        new(null, [new RequirementAnalysisIssue(code, field, message)]);


    private static void AddRecommendations(
        IEnumerable<EvaluationFinding> findings,
        IEnumerable<string> missingCoverage,
        ICollection<EvaluationRecommendation> recommendations)
    {
        foreach (var finding in findings.Where(item => item.Classification == EvaluationClaimClassification.UnsupportedAssumption))
        {
            recommendations.Add(new EvaluationRecommendation(
                $"recommendation.{finding.Code}",
                $"Ask a QA reviewer or business analyst to verify the claim before retaining it: {finding.Message}",
                EvaluationSeverity.High));
        }

        foreach (var missing in missingCoverage)
        {
            recommendations.Add(new EvaluationRecommendation(
                "recommendation.missing_coverage",
                $"Add or clarify analysis for: {missing}",
                EvaluationSeverity.Medium));
        }
    }
}

