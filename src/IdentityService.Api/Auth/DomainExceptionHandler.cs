using IdentityService.Api.Services;
using IdentityService.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace IdentityService.Api.Auth;

/// <summary>Maps domain rule violations to 400 and storage outages to a generic 503.</summary>
public class DomainExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext ctx, Exception ex, CancellationToken ct)
    {
        var (status, title) = ex switch
        {
            DomainException => (400, "Rule violation"),
            StorageUnavailableException => (503, "Service unavailable"),
            _ => (0, ""),
        };
        if (status == 0) return false;
        ctx.Response.StatusCode = status;
        await ctx.Response.WriteAsJsonAsync(new ProblemDetails { Status = status, Title = title, Detail = ex.Message }, ct);
        return true;
    }
}
