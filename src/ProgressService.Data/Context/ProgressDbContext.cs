using Microsoft.EntityFrameworkCore;
using ProgressService.Domain.Entities;

namespace ProgressService.Data.Context;

public class ProgressDbContext(DbContextOptions<ProgressDbContext> options) : DbContext(options)
{
    public DbSet<InvestigationProgress> Scorecards => Set<InvestigationProgress>();

    protected override void OnModelCreating(ModelBuilder b) =>
        b.ApplyConfigurationsFromAssembly(typeof(ProgressDbContext).Assembly);
}
