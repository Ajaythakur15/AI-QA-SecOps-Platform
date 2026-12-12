using AIQASecOps.Application.AI;

namespace AIQASecOps.Application.Interfaces;

public interface IAiProvider
{
    Task<RequirementIntelligenceResult> AnalyzeRequirementAsync(
        RequirementIntelligenceRequest request,
        CancellationToken cancellationToken);
}
