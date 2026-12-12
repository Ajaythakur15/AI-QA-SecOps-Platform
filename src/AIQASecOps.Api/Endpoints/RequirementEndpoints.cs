using AIQASecOps.Api.Contracts;
using AIQASecOps.Application.DTOs;
using AIQASecOps.Application.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace AIQASecOps.Api.Endpoints;

public static class RequirementEndpoints
{
    public static IEndpointRouteBuilder MapRequirementEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGroup("/api/requirements")
            .WithTags("Requirements")
            .MapPost("/analyze", AnalyzeAsync)
            .WithName("AnalyzeRequirement")
            .WithSummary("Validates and analyzes a requirement.")
            .Produces<AnalyzeRequirementResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        return endpoints;
    }

    private static async Task<IResult> AnalyzeAsync(
        AnalyzeRequirementRequest? request,
        IRequirementAnalysisUseCase useCase,
        CancellationToken cancellationToken)
    {
        var appRequest = request is null
            ? null
            : new RequirementAnalysisRequest(request.Title, request.Description, request.AcceptanceCriteria);
        var outcome = await useCase.ExecuteAsync(appRequest, cancellationToken);
        if (!outcome.IsSuccess)
        {
            var errors = outcome.ValidationIssues
                .GroupBy(issue => issue.Field, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.Select(issue => issue.Message).ToArray(), StringComparer.Ordinal);
            return Results.ValidationProblem(errors);
        }

        var result = outcome.Response!;
        return Results.Ok(new AnalyzeRequirementResponse(
            result.RequirementId,
            result.RequirementTitle,
            result.AcceptanceCriteriaCount,
            result.AnalysisStatus,
            result.AnalysisSummary));
    }
}
