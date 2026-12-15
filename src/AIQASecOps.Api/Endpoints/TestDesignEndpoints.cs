using AIQASecOps.Api.Contracts;
using AIQASecOps.Application.AI.TestDesign;
using AIQASecOps.Application.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace AIQASecOps.Api.Endpoints;

public static class TestDesignEndpoints
{
    public static IEndpointRouteBuilder MapTestDesignEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGroup("/api/ai/test-design")
            .WithTags("AI Test Design")
            .MapPost("/generate", GenerateAsync)
            .WithName("GenerateIntelligentTestDesign")
            .WithSummary("Generates traceable, reviewable manual test cases and non-executable NUnit skeletons.")
            .Produces<TestDesignResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .ProducesProblem(StatusCodes.Status504GatewayTimeout);
        return endpoints;
    }

    private static async Task<IResult> GenerateAsync(
        GenerateTestDesignApiRequest? request,
        ITestDesignService testDesignService,
        CancellationToken cancellationToken)
    {
        var outcome = await testDesignService.GenerateAsync(request is null ? null : new TestDesignRequest(
            request.Requirement is null ? null : new AIQASecOps.Application.AI.RequirementIntelligenceRequest(
                request.Requirement.Title, request.Requirement.Description, request.Requirement.AcceptanceCriteria),
            request.AnalysisResult,
            request.EvaluationResult), cancellationToken);
        if (!outcome.IsSuccess)
        {
            var errors = outcome.ValidationIssues
                .GroupBy(issue => issue.Field ?? "request", StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.Select(issue => issue.Message).ToArray(), StringComparer.Ordinal);
            return Results.ValidationProblem(errors);
        }
        return Results.Ok(outcome.Result);
    }
}
