namespace IdentityService.Domain.Services;

/// <summary>Pure rule: minimal shape check; the identity provider owns real verification.</summary>
public static class EmailRules
{
    public static bool IsValid(string? email) =>
        !string.IsNullOrWhiteSpace(email)
        && email.Trim() is var e && e.Count(c => c == '@') == 1
        && e.Split('@') is [{ Length: > 0 }, { Length: > 2 } domain] && domain.Contains('.') && !domain.EndsWith('.');
}
