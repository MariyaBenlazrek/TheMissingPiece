using EvidenceService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EvidenceService.Data.Context;

public sealed class EvidenceDbContext(DbContextOptions<EvidenceDbContext> options) : DbContext(options)
{
    public DbSet<Evidence> Evidences => Set<Evidence>();
    public DbSet<Clue> Clues => Set<Clue>();
    public DbSet<DiscoveredEvidence> DiscoveredEvidences => Set<DiscoveredEvidence>();
    public DbSet<DiscoveryRequirement> DiscoveryRequirements => Set<DiscoveryRequirement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Evidence>(entity =>
        {
            entity.HasKey(item => item.EvidenceId);
            entity.Property(item => item.Name).HasMaxLength(200).IsRequired();
            entity.Property(item => item.Description).HasMaxLength(2000).IsRequired();
            entity.Property(item => item.LocationFound).HasMaxLength(200).IsRequired();
            entity.HasIndex(item => new { item.CaseId, item.Name }).IsUnique();
        });

        modelBuilder.Entity<Clue>(entity =>
        {
            entity.HasKey(item => item.ClueId);
            entity.Property(item => item.Name).HasMaxLength(200).IsRequired();
            entity.Property(item => item.Description).HasMaxLength(2000).IsRequired();
            entity.HasIndex(item => new { item.CaseId, item.Name }).IsUnique();
        });

        modelBuilder.Entity<DiscoveredEvidence>(entity =>
        {
            entity.HasKey(item => item.DiscoveryId);
            entity.HasIndex(item => new { item.InvestigationId, item.EvidenceId }).IsUnique();
            entity.Property(item => item.DiscoveredAt).IsRequired();
        });

        modelBuilder.Entity<DiscoveryRequirement>(entity =>
        {
            entity.HasKey(item => item.RequirementId);
            entity.HasIndex(item => new { item.EvidenceId, item.RequiredEvidenceId }).IsUnique();
        });
    }
}
