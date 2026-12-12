using AIQASecOps.Application.DTOs;
using AIQASecOps.Application.Interfaces;
using AIQASecOps.Application.Validation;
using AIQASecOps.Domain.Models;

namespace AIQASecOps.Application.Services;

public sealed class RequirementAnalysisUseCase(IRequirementAnalyzer analyzer) : IRequirementAnalysisUseCase
{
    public async Task<RequirementAnalysisOutcome> ExecuteAsync(
        RequirementAnalysisRequest? request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(analyzer);
        cancellationToken.ThrowIfCancellationRequested();

        if (request is null)
        {
            return new RequirementAnalysisOutcome(
                Response: null,
                ValidationIssues:
                [
                    new RequirementAnalysisIssue(
                        "requirement.request.required",
                        "request",
                        "A JSON request body is required.")
                ]);
        }

        var issues = new List<RequirementAnalysisIssue>();
        var created = Requirement.TryCreate(
            request.Title,
            request.Description,
            request.AcceptanceCriteria,
            out var requirement,
            out var domainErrors);

        issues.AddRange(domainErrors.Select(error =>
            new RequirementAnalysisIssue(error.Code, error.Field, error.Message)));
        issues.AddRange(RequirementAnalysisRequestValidator.ValidateLimits(request));

        if (issues.Count > 0 || !created || requirement is null)
        {
            return new RequirementAnalysisOutcome(null, issues.AsReadOnly());
        }

        var analysis = await analyzer.AnalyzeAsync(requirement, cancellationToken);
        var criteriaCount = analysis.AcceptanceCriteria.Count;
        var status = analysis.IsValid ? "Valid" : "Invalid";
        var summary = analysis.IsValid
            ? $"Requirement '{requirement.Title}' passed validation. {criteriaCount} {GetCriteriaPhrase(criteriaCount)} analyzed."
            : string.Join(" ", analysis.Issues.Select(issue => issue.Message));

        var response = new RequirementAnalysisResponse(
            RequirementId: analysis.RequirementId,
            RequirementTitle: requirement.Title,
            AcceptanceCriteriaCount: criteriaCount,
            AnalysisStatus: status,
            AnalysisSummary: summary);

        return new RequirementAnalysisOutcome(response, Array.Empty<RequirementAnalysisIssue>());
    }

    private static string GetCriteriaPhrase(int criteriaCount) =>
        criteriaCount == 1 ? "acceptance criterion was" : "acceptance criteria were";
}
