using IdentityService.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IdentityService.Data.Configurations;

public class RevokedAccessTokenConfiguration : IEntityTypeConfiguration<RevokedAccessToken>
{
    public void Configure(EntityTypeBuilder<RevokedAccessToken> b)
    {
        b.HasKey(t => t.Jti);
        b.Property(t => t.Jti).HasMaxLength(128);
        b.Property(t => t.ExpiresAt).IsRequired();
    }
}
