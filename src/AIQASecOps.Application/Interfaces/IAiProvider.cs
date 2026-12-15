using AIQASecOps.Application.AI;
using AIQASecOps.Application.AI.TestDesign;

namespace AIQASecOps.Application.Interfaces;

public interface IAiProvider
{
    string ProviderName { get; }
    string ModelName { get; }

    Task<RequirementIntelligenceResult> AnalyzeRequirementAsync(
        RequirementIntelligenceRequest request,
        CancellationToken cancellationToken);

    Task<TestDesignDraft> GenerateTestDesignAsync(
        TestDesignProviderRequest request,
        CancellationToken cancellationToken);
}


