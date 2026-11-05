using InterviewService.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace InterviewService.Api.Auth;

public class ConflictException(string message) : Exception(message);

public class BotpressException(string message) : Exception(message);

public class InvestigationMissingException(string message) : Exception(message);

/// <summary>Maps domain rules to 400, duplicate sessions to 409, and bot failures to 502.</summary>
public class DomainExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext ctx, Exception ex, CancellationToken ct)
    {
        var (status, title) = ex switch
        {
            InvestigationMissingException => (StatusCodes.Status404NotFound, "Investigation not found"),
            DomainException => (StatusCodes.Status400BadRequest, "Rule violation"),
            ConflictException => (StatusCodes.Status409Conflict, "Conflict"),
            BotpressException => (StatusCodes.Status502BadGateway, "Suspect unavailable"),
            _ => (0, "")
        };
        if (status == 0) return false;
        ctx.Response.StatusCode = status;
        await ctx.Response.WriteAsJsonAsync(new ProblemDetails { Status = status, Title = title, Detail = ex.Message }, ct);
        return true;
    }
}
