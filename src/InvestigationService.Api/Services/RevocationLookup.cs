using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace InvestigationService.Api.Services;

public enum RevocationResult { Active, Revoked, Unavailable }

public interface IRevocationLookup
{
    Task<RevocationResult> CheckAsync(string jti, CancellationToken ct = default);
}

/// <summary>
/// Asks Identity whether a token id is revoked. The access token is not forwarded.
/// Failures are a fixed log line: the address, token, and body are never written.
/// </summary>
public sealed class HttpRevocationLookup(HttpClient http, ILogger<HttpRevocationLookup> log) : IRevocationLookup
{
    public async Task<RevocationResult> CheckAsync(string jti, CancellationToken ct = default)
    {
        try
        {
            using var response = await http.GetAsync("api/revocations/" + Uri.EscapeDataString(jti), ct);
            if (response.StatusCode == System.Net.HttpStatusCode.NoContent) return RevocationResult.Revoked;
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return RevocationResult.Active;
            log.LogWarning("Revocation check failed.");
            return RevocationResult.Unavailable;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            log.LogWarning("Revocation check failed.");
            return RevocationResult.Unavailable;
        }
    }
}

public static class RevocationGate
{
    public const string UnavailableDetail = "Sign-in could not be confirmed. Try again later.";

    public static IApplicationBuilder UseRevocationGate(this IApplicationBuilder app) =>
        app.Use(async (ctx, next) =>
        {
            if (ctx.User.Identity?.IsAuthenticated == true)
            {
                var jti = ctx.User.FindFirst("jti")?.Value;
                if (string.IsNullOrWhiteSpace(jti))
                {
                    ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return;
                }

                var lookup = ctx.RequestServices.GetRequiredService<IRevocationLookup>();
                var result = await lookup.CheckAsync(jti, ctx.RequestAborted);
                if (result == RevocationResult.Revoked)
                {
                    ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return;
                }

                if (result == RevocationResult.Unavailable)
                {
                    ctx.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                    await ctx.Response.WriteAsJsonAsync(new ProblemDetails
                    {
                        Status = StatusCodes.Status503ServiceUnavailable,
                        Title = "Service unavailable",
                        Detail = UnavailableDetail,
                    }, ctx.RequestAborted);
                    return;
                }
            }

            await next();
        });
}
