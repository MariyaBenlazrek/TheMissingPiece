using CaseService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CaseService.Data.Configurations;

public class CaseConfiguration : IEntityTypeConfiguration<Case>
{
    public void Configure(EntityTypeBuilder<Case> b)
    {
        b.HasKey(c => c.Id);
        b.Property(c => c.Id).ValueGeneratedNever();
        b.Property(c => c.Title).HasMaxLength(200).IsRequired();
        b.Property(c => c.Description).IsRequired();
        b.Property(c => c.Victim).HasMaxLength(200).IsRequired();
        b.Property(c => c.Solution).IsRequired();
        b.Property(c => c.Status).HasConversion<string>();
        b.Property(c => c.Difficulty).HasConversion<string>();
        b.HasMany(c => c.Suspects).WithOne().HasForeignKey(s => s.CaseId).OnDelete(DeleteBehavior.Cascade);
        b.HasMany(c => c.Locations).WithOne().HasForeignKey(l => l.CaseId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(c => c.Suspects).UsePropertyAccessMode(PropertyAccessMode.Field);
        b.Navigation(c => c.Locations).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class SuspectConfiguration : IEntityTypeConfiguration<Suspect>
{
    public void Configure(EntityTypeBuilder<Suspect> b)
    {
        b.HasKey(s => s.Id);
        b.Property(s => s.Id).ValueGeneratedNever(); // client-generated, so EF inserts rather than updates children added to a tracked parent
        b.Property(s => s.Name).HasMaxLength(200).IsRequired();
        b.Property(s => s.Occupation).HasMaxLength(200).IsRequired();
        b.Property(s => s.Relationship).HasMaxLength(200).IsRequired();
    }
}

public class LocationConfiguration : IEntityTypeConfiguration<Location>
{
    public void Configure(EntityTypeBuilder<Location> b)
    {
        b.HasKey(l => l.Id);
        b.Property(l => l.Id).ValueGeneratedNever();
        b.Property(l => l.Name).HasMaxLength(200).IsRequired();
    }
}
