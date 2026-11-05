using InvestigationService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InvestigationService.Data.Configurations;

public class InvestigationEntityConfiguration : IEntityTypeConfiguration<Investigation>
{
    public void Configure(EntityTypeBuilder<Investigation> builder)
    {
        builder.HasKey(x => x.InvestigationId);
        builder.Property(x => x.InvestigationId)
            .ValueGeneratedNever();
        builder.Property(x => x.UserId)
            .HasMaxLength(200)
            .IsRequired();
        builder.Property(x => x.CaseId)
            .IsRequired();
        builder.Property(x => x.Status)
            .HasConversion<string>()
            .HasMaxLength(50)
            .IsRequired();
        builder.Property(x => x.StartedAt)
            .IsRequired();
        builder.Property(x => x.CompletedAt)
            .IsRequired(false);
        builder.Property(x => x.Notes)
            .HasMaxLength(2000);

        builder.Property(x => x.Version)
            .IsConcurrencyToken();

        builder.HasIndex(x => x.UserId);
        builder.HasIndex(x => x.CaseId);

        builder.HasIndex(x => new { x.UserId, x.CaseId })
            .IsUnique()
            .HasDatabaseName("UX_Investigation_UserId_CaseId");

        builder.Property(x => x.AccusedSuspectId);
        builder.Property(x => x.AccusedMotive)
            .HasMaxLength(500);
        builder.Property(x => x.AccusationSubmittedAt);
    }
}
