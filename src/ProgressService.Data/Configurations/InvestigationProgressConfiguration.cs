using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ProgressService.Domain.Entities;

namespace ProgressService.Data.Configurations;

public class InvestigationProgressConfiguration : IEntityTypeConfiguration<InvestigationProgress>
{
    public void Configure(EntityTypeBuilder<InvestigationProgress> b)
    {
        b.ToTable("InvestigationProgress");
        b.HasKey(p => p.Id);
        b.Property(p => p.Id).ValueGeneratedNever();
        b.HasIndex(p => p.InvestigationId).IsUnique();
        b.Property(p => p.OwnerSubject).HasMaxLength(200).IsRequired();
        b.Property(p => p.Culprit).HasMaxLength(200).IsRequired();
        b.Property(p => p.Motive).HasMaxLength(200).IsRequired();
        b.Property(p => p.AccusedCulprit).HasMaxLength(200);
        b.Property(p => p.AccusedMotive).HasMaxLength(200);
        b.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
    }
}
