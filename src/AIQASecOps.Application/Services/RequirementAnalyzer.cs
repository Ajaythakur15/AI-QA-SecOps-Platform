using AIQASecOps.Application.DTOs;
using AIQASecOps.Application.Interfaces;
using AIQASecOps.Domain.Models;

namespace AIQASecOps.Application.Services;

public sealed class RequirementAnalyzer : IRequirementAnalyzer
{
    public Task<RequirementAnalysisResult> AnalyzeAsync(
        Requirement requirement,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(requirement);
        cancellationToken.ThrowIfCancellationRequested();

        var issues = new List<RequirementAnalysisIssue>();

        if (string.IsNullOrWhiteSpace(requirement.Title))
        {
            issues.Add(new RequirementAnalysisIssue(
                Code: "requirement.title.required",
                Field: nameof(Requirement.Title),
                Message: "Title is required."));
        }

        if (string.IsNullOrWhiteSpace(requirement.Description))
        {
            issues.Add(new RequirementAnalysisIssue(
                Code: "requirement.description.required",
                Field: nameof(Requirement.Description),
                Message: "Description is required."));
        }

        var acceptanceCriteria = (requirement.AcceptanceCriteria ?? [])
            .Select((text, index) => new AcceptanceCriterionAnalysis(index + 1, text))
            .ToArray();

        var result = new RequirementAnalysisResult(
            RequirementId: requirement.Id,
            IsValid: issues.Count == 0,
            Issues: issues,
            AcceptanceCriteria: acceptanceCriteria);

        return Task.FromResult(result);
    }
}
