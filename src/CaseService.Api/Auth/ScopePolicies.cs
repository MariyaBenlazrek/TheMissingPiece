using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace CaseService.Api.Auth;

public static class ScopePolicies
{
    public const string Read = "cases.read";
    public const string Write = "cases.write";
    /// <summary>Service-only scope for the hidden solution. Granted to the Progress service client, never to players.</summary>
    public const string Solution = "cases.solution";

    public static bool HasScope(this ClaimsPrincipal user, string scope) =>
        user.FindAll("scope").Concat(user.FindAll("scp"))
            .SelectMany(c => c.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Contains(scope);

    public static AuthorizationOptions AddScopePolicies(this AuthorizationOptions o)
    {
        foreach (var scope in new[] { Read, Write, Solution })
            o.AddPolicy(scope, p => p.RequireAuthenticatedUser().RequireAssertion(ctx => ctx.User.HasScope(scope)));
        o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
        return o;
    }
}
