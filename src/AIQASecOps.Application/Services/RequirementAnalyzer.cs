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

        var acceptanceCriteria = (requirement.AcceptanceCriteria ?? [])
            .Select((text, index) => new AcceptanceCriterionAnalysis(index + 1, text))
            .ToArray();

        var result = new RequirementAnalysisResult(
            RequirementId: requirement.Id,
            IsValid: true,
            Issues: Array.Empty<RequirementAnalysisIssue>(),
            AcceptanceCriteria: acceptanceCriteria);

        return Task.FromResult(result);
    }
}
