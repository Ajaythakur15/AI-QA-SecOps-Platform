using AIQASecOps.Application.AI;

namespace AIQASecOps.Application.Interfaces;

public interface IRequirementIntelligenceService
{
    Task<RequirementIntelligenceOutcome> AnalyzeAsync(
        RequirementIntelligenceRequest? request,
        CancellationToken cancellationToken = default);
}
