using AcademicRisk.Application.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace AcademicRisk.Api;

/// <summary>Turns the application's own exceptions into clear HTTP errors. Anything else stays a plain 500.</summary>
public class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        int? status = exception switch
        {
            NotFoundException => 404,
            InvalidRequestException => 400,
            ConflictException => 409,
            MlServiceException => 503,
            _ => null,
        };
        if (status is null) return false;
        if (status == 503) logger.LogError(exception, "ML service call failed");
        context.Response.StatusCode = status.Value;
        await context.Response.WriteAsJsonAsync(new ProblemDetails { Status = status, Title = exception.Message }, ct);
        return true;
    }
}
