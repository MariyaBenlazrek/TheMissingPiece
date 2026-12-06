using IdentityService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace IdentityService.Data.Configurations;

public class UserProfileConfiguration : IEntityTypeConfiguration<UserProfile>
{
    public void Configure(EntityTypeBuilder<UserProfile> b)
    {
        b.HasKey(u => u.Id);
        b.Property(u => u.Id).HasMaxLength(200);
        b.Property(u => u.DisplayName).HasMaxLength(50).IsRequired();
        b.Property(u => u.Email).HasMaxLength(320).IsRequired();
        b.Property(u => u.Role).HasConversion<string>();
        b.Property(u => u.PictureKey).HasMaxLength(32);
        b.Property(u => u.PictureContentType).HasMaxLength(20);
        b.Property(u => u.PictureVersion).IsConcurrencyToken();
        b.HasIndex(u => u.Email).IsUnique();
    }
}
