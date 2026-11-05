using EvidenceService.Data.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EvidenceService.Data;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<EvidenceDbContext>
{
    public EvidenceDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<EvidenceDbContext>()
            .UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=EvidenceServiceDb;Trusted_Connection=true;")
            .Options;
        return new EvidenceDbContext(options);
    }
}
