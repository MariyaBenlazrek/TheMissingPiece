using Microsoft.AspNetCore.Authorization;

namespace InvestigationService.Api.Authorization;

public static class AuthorizationPolicyExtensions
{
    public static AuthorizationPolicyBuilder RequireScope(
        this AuthorizationPolicyBuilder policy,
        string scope)
    {
        return policy.RequireAuthenticatedUser()
            .RequireAssertion(context =>
                context.User.FindAll("scope")
                    .Concat(context.User.FindAll("scp"))
                    .SelectMany(claim => claim.Value.Split(
                        ' ',
                        StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    .Contains(scope, StringComparer.Ordinal));
    }
}
