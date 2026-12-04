using IdentityService.Api.Services;
using IdentityService.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Api.Auth;

/// <summary>Maps domain rule violations to 400, a lost update race to 409, and storage outages to a generic 503.</summary>
public class DomainExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext ctx, Exception ex, CancellationToken ct)
    {
        var (status, title) = ex switch
        {
            DomainException => (400, "Rule violation"),
            StorageUnavailableException => (503, "Service unavailable"),
            DbUpdateConcurrencyException => (409, "Conflict"),
            _ => (0, ""),
        };
        if (status == 0) return false;
        ctx.Response.StatusCode = status;
        // The EF message describes the SQL statement, so a conflict gets a fixed, safe message instead.
        var detail = ex is DbUpdateConcurrencyException ? "The profile was changed by another request. Reload and try again." : ex.Message;
        await ctx.Response.WriteAsJsonAsync(new ProblemDetails { Status = status, Title = title, Detail = detail }, ct);
        return true;
    }
}
