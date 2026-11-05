using InvestigationService.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace InvestigationService.Api.Exceptions;

public sealed class ApiExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var status = exception switch
        {
            UnauthorizedAccessException => StatusCodes.Status401Unauthorized,
            ArgumentException => StatusCodes.Status400BadRequest,
            InvestigationNotFoundException => StatusCodes.Status404NotFound,
            InvalidSuspectIdException or InvalidMotiveException => StatusCodes.Status400BadRequest,
            DuplicateInvestigationException or AlreadyAccusedException or NotInProgressException or AlreadyCompletedException or ConcurrencyConflictException => StatusCodes.Status409Conflict,
            CaseNotFoundException or CaseNotPublishedException => StatusCodes.Status400BadRequest,
            CaseServiceUnavailableException => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status500InternalServerError
        };

        var problem = new ProblemDetails
        {
            Status = status,
            Title = status == StatusCodes.Status500InternalServerError
                ? "An unexpected error occurred."
                : exception.GetType().Name,
            Detail = status == StatusCodes.Status500InternalServerError ? null : exception.Message
        };

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}
