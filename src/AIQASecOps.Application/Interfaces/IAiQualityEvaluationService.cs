using AIQASecOps.Application.AI;
using AIQASecOps.Application.AI.QualityEvaluation;

namespace AIQASecOps.Application.Interfaces;

public interface IAiQualityEvaluationService
{
    Task<AiQualityEvaluationOutcome> EvaluateAsync(
        AiQualityEvaluationRequest? request,
        CancellationToken cancellationToken = default);
}

