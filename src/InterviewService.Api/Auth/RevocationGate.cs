using InterviewService.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace InterviewService.Api.Auth;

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
