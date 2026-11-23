using System;
using System.Collections.Generic;
using System.Text;

namespace IdentityService.Domain.Options
{
    /// <summary>
    /// JWT bearer validation settings. Populated from configuration section "Auth".
    /// The handler validates signature, issuer, audience and lifetime.
    /// </summary>
    public sealed class AuthOptions
    {
        public const string SectionName = "Auth";

        public string Authority { get; init; } = string.Empty;
        public string Audience { get; init; } = string.Empty;

        public void Validate()
        {
            if (!Uri.TryCreate(Authority, UriKind.Absolute, out _))
                throw new InvalidOperationException(
                    $"Auth:Authority must be an absolute URI (got '{Authority}').");
            if (string.IsNullOrWhiteSpace(Audience))
                throw new InvalidOperationException("Auth:Audience must be set.");
        }
    }

}
