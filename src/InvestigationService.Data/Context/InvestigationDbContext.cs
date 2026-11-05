using Microsoft.EntityFrameworkCore;
using InvestigationService.Domain.Entities;
using InvestigationService.Data.Configurations;

namespace InvestigationService.Data.Context;

public class InvestigationDbContext : DbContext
{
    public DbSet<Investigation> Investigations { get; set; } = null!;

    public InvestigationDbContext(DbContextOptions<InvestigationDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfiguration(new InvestigationEntityConfiguration());
    }
}
