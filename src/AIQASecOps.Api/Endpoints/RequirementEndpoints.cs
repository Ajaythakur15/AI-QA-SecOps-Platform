using AIQASecOps.Api.Contracts;
using AIQASecOps.Application.Interfaces;
using AIQASecOps.Domain.Models;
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
        IRequirementAnalyzer analyzer,
        CancellationToken cancellationToken)
    {
        var errors = Validate(request);
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var requirement = new Requirement(
            request!.Title!,
            request.Description!,
            request.AcceptanceCriteria?.Select(criterion => criterion!));

        var analysis = await analyzer.AnalyzeAsync(requirement, cancellationToken);
        var criteriaCount = analysis.AcceptanceCriteria.Count;
        var status = analysis.IsValid ? "Valid" : "Invalid";
        var summary = analysis.IsValid
            ? $"Requirement '{requirement.Title}' passed validation. {criteriaCount} acceptance criteria were analyzed."
            : string.Join(" ", analysis.Issues.Select(issue => issue.Message));

        var response = new AnalyzeRequirementResponse(
            RequirementId: analysis.RequirementId,
            RequirementTitle: requirement.Title,
            AcceptanceCriteriaCount: criteriaCount,
            AnalysisStatus: status,
            AnalysisSummary: summary);

        return Results.Ok(response);
    }

    private static Dictionary<string, string[]> Validate(AnalyzeRequirementRequest? request)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);

        if (request is null)
        {
            errors["request"] = ["A JSON request body is required."];
            return errors;
        }

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            errors["title"] = ["Title is required."];
        }

        if (string.IsNullOrWhiteSpace(request.Description))
        {
            errors["description"] = ["Description is required."];
        }

        if (request.AcceptanceCriteria is not null)
        {
            for (var index = 0; index < request.AcceptanceCriteria.Count; index++)
            {
                if (string.IsNullOrWhiteSpace(request.AcceptanceCriteria[index]))
                {
                    errors[$"acceptanceCriteria[{index}]"] =
                    [
                        $"Acceptance criterion at position {index + 1} is required."
                    ];
                }
            }
        }

        return errors;
    }
}
