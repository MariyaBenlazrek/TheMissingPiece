using CaseService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CaseService.Data.Context;

public class CaseDbContext(DbContextOptions<CaseDbContext> options) : DbContext(options)
{
    public DbSet<Case> Cases => Set<Case>();

    protected override void OnModelCreating(ModelBuilder b) =>
        b.ApplyConfigurationsFromAssembly(typeof(CaseDbContext).Assembly);
}
