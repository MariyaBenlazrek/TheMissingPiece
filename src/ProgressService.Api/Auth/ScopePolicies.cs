using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace ProgressService.Api.Auth;

public static class ScopePolicies
{
    public const string Read = "progress.read";
    public const string Write = "progress.write";
    public const string Admin = "progress.admin";

    public static bool HasScope(this ClaimsPrincipal user, string scope) =>
        user.FindAll("scope").Concat(user.FindAll("scp"))
            .SelectMany(c => c.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Contains(scope);

    public static AuthorizationOptions AddScopePolicies(this AuthorizationOptions o)
    {
        foreach (var scope in new[] { Read, Write, Admin })
            o.AddPolicy(scope, p => p.RequireAuthenticatedUser().RequireAssertion(ctx => ctx.User.HasScope(scope)));
        o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
        return o;
    }
}
