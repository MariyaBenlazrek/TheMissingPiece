using EvidenceService.Data.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EvidenceService.Data;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<EvidenceDbContext>
{
    public EvidenceDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<EvidenceDbContext>()
            .UseSqlite("Data Source=evidence.db")
            .Options;
        return new EvidenceDbContext(options);
    }
}
