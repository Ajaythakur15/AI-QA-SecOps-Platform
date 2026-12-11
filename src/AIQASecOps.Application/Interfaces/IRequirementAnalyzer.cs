using AIQASecOps.Application.DTOs;
using AIQASecOps.Domain.Models;

namespace AIQASecOps.Application.Interfaces;

public interface IRequirementAnalyzer
{
    Task<RequirementAnalysisResult> AnalyzeAsync(
        Requirement requirement,
        CancellationToken cancellationToken = default);
}
