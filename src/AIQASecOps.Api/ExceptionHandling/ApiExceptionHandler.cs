using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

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
        var statusCode = isBadRequest ? StatusCodes.Status400BadRequest : StatusCodes.Status500InternalServerError;
        var traceId = httpContext.TraceIdentifier;

        if (isBadRequest)
        {
            logger.LogWarning("Malformed or oversized HTTP request rejected. TraceId: {TraceId}", traceId);
        }
        else
        {
            logger.LogError(exception, "Unhandled API exception. TraceId: {TraceId}", traceId);
        }

        httpContext.Response.StatusCode = statusCode;
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = isBadRequest ? "Invalid request" : "An unexpected error occurred.",
            Detail = isBadRequest ? "The request body could not be processed." : "The request could not be completed.",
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
}
