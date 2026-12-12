using AIQASecOps.Application.DTOs;

namespace AIQASecOps.Application.Interfaces;

public interface IRequirementAnalysisUseCase
{
    Task<RequirementAnalysisOutcome> ExecuteAsync(
        RequirementAnalysisRequest? request,
        CancellationToken cancellationToken = default);
}
