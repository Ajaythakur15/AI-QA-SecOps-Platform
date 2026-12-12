using AIQASecOps.Api.Contracts;
using AIQASecOps.Application.AI;
using AIQASecOps.Application.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace AIQASecOps.Api.Endpoints;

public static class RequirementIntelligenceEndpoints
{
    public static IEndpointRouteBuilder MapRequirementIntelligenceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGroup("/api/ai/requirements")
            .WithTags("AI Requirement Intelligence")
            .MapPost("/analyze", AnalyzeAsync)
            .WithName("AnalyzeRequirementIntelligence")
            .WithSummary("Generates a structured, QA-reviewed requirement intelligence suggestion.")
            .Produces<RequirementIntelligenceResult>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .ProducesProblem(StatusCodes.Status504GatewayTimeout);

        return endpoints;
    }

    private static async Task<IResult> AnalyzeAsync(
        AnalyzeRequirementRequest? request,
        IRequirementIntelligenceService intelligenceService,
        CancellationToken cancellationToken)
    {
        var outcome = await intelligenceService.AnalyzeAsync(
            request is null ? null : new RequirementIntelligenceRequest(request.Title, request.Description, request.AcceptanceCriteria),
            cancellationToken);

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
