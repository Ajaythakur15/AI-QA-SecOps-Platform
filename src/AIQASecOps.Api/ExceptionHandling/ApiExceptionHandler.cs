using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using AIQASecOps.Application.AI;

namespace AIQASecOps.Api.ExceptionHandling;

public sealed class ApiExceptionHandler(
    ILogger<ApiExceptionHandler> logger,
    IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var isBadRequest = exception is BadHttpRequestException;
        var aiFailure = exception as AiProviderException;
        var statusCode = isBadRequest
            ? StatusCodes.Status400BadRequest
            : aiFailure is null ? StatusCodes.Status500InternalServerError : GetStatusCode(aiFailure.FailureKind);
        var traceId = httpContext.TraceIdentifier;

        if (isBadRequest)
        {
            logger.LogWarning("Malformed or oversized HTTP request rejected. TraceId: {TraceId}", traceId);
        }
        else
        {
            logger.LogError(
                "API request failed. FailureKind: {FailureKind}. UpstreamStatusCode: {UpstreamStatusCode}. TraceId: {TraceId}",
                aiFailure?.FailureKind.ToString() ?? exception.GetType().Name,
                aiFailure?.UpstreamStatusCode,
                traceId);
        }

        httpContext.Response.StatusCode = statusCode;
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = isBadRequest ? "Invalid request" : aiFailure is not null ? GetTitle(aiFailure.FailureKind) : "An unexpected error occurred.",
            Detail = isBadRequest ? "The request body could not be processed." : aiFailure is not null ? "The AI analysis could not be completed." : "The request could not be completed.",
            Instance = httpContext.Request.Path
        };
        problem.Extensions["traceId"] = traceId;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problem
        });
    }

    private static int GetStatusCode(AiProviderFailureKind kind) => kind switch
    {
        AiProviderFailureKind.Configuration => StatusCodes.Status503ServiceUnavailable,
        AiProviderFailureKind.Timeout => StatusCodes.Status504GatewayTimeout,
        AiProviderFailureKind.Refusal => StatusCodes.Status422UnprocessableEntity,
        AiProviderFailureKind.Unavailable or AiProviderFailureKind.Incomplete or AiProviderFailureKind.InvalidResponse => StatusCodes.Status502BadGateway,
        _ => StatusCodes.Status500InternalServerError
    };

    private static string GetTitle(AiProviderFailureKind kind) => kind switch
    {
        AiProviderFailureKind.Configuration => "AI analysis is not configured",
        AiProviderFailureKind.Timeout => "AI analysis timed out",
        AiProviderFailureKind.Refusal => "AI analysis could not process this request",
        _ => "AI analysis is temporarily unavailable"
    };
}
