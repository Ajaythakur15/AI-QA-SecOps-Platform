using AIQASecOps.Api.Contracts;
using AIQASecOps.Application.AI;
using AIQASecOps.Application.AI.QualityEvaluation;
using AIQASecOps.Application.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace AIQASecOps.Api.Endpoints;

public static class AiQualityEvaluationEndpoints
{
    public static IEndpointRouteBuilder MapAiQualityEvaluationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGroup("/api/ai/quality")
            .WithTags("AI Quality Evaluation")
            .MapPost("/evaluate", EvaluateAsync)
            .WithName("EvaluateAiRequirementAnalysis")
            .WithSummary("Deterministically evaluates an existing AI requirement analysis without making an AI provider call.")
            .Produces<AiQualityEvaluationResult>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        return endpoints;
    }

    private static async Task<IResult> EvaluateAsync(
        AiQualityEvaluationApiRequest? request,
        IAiQualityEvaluationService evaluator,
        CancellationToken cancellationToken)
    {
        var applicationRequest = request is null
            ? null
            : new AiQualityEvaluationRequest(
                request.Requirement is null
                    ? null
                    : new RequirementIntelligenceRequest(
                        request.Requirement.Title,
                        request.Requirement.Description,
                        request.Requirement.AcceptanceCriteria),
                request.AnalysisResult,
                request.EvaluatedProvider,
                request.ClassificationOverrides);

        var outcome = await evaluator.EvaluateAsync(applicationRequest, cancellationToken);
        if (!outcome.IsSuccess)
        {
            var errors = outcome.ValidationIssues
                .GroupBy(issue => issue.Field, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.Select(issue => issue.Message).ToArray(), StringComparer.Ordinal);
            return Results.ValidationProblem(errors);
        }

        return Results.Ok(outcome.Result);
    }
}
