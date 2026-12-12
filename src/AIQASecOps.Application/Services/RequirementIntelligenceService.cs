using AIQASecOps.Application.AI;
using AIQASecOps.Application.DTOs;
using AIQASecOps.Application.Interfaces;
using AIQASecOps.Application.Validation;

namespace AIQASecOps.Application.Services;

public sealed class RequirementIntelligenceService(IAiProvider aiProvider) : IRequirementIntelligenceService
{
    public async Task<RequirementIntelligenceOutcome> AnalyzeAsync(
        RequirementIntelligenceRequest? request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (request is null)
        {
            return new RequirementIntelligenceOutcome(null,
            [new RequirementAnalysisIssue("requirement.request.required", "request", "A JSON request body is required.")]);
        }

        var validation = RequirementAnalysisRequestValidator.ValidateAndCreate(
            new RequirementAnalysisRequest(request.Title, request.Description, request.AcceptanceCriteria));
        if (!validation.IsValid)
        {
            return new RequirementIntelligenceOutcome(null, validation.Issues);
        }

        var result = await aiProvider.AnalyzeRequirementAsync(
            new RequirementIntelligenceRequest(
                validation.Requirement!.Title,
                validation.Requirement.Description,
                validation.Requirement.AcceptanceCriteria),
            cancellationToken);
        var outputIssues = RequirementIntelligenceResultValidator.Validate(result, request);
        if (outputIssues.Count > 0)
        {
            throw new AiProviderException(AiProviderFailureKind.InvalidResponse);
        }

        return new RequirementIntelligenceOutcome(result, Array.Empty<RequirementAnalysisIssue>());
    }
}
