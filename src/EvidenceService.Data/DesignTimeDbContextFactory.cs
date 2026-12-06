using EvidenceService.Data.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EvidenceService.Data;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<EvidenceDbContext>
{
    public EvidenceDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Evidence")
            ?? "Host=localhost;Port=5432;Database=evidence;Username=design;Password=design";
        var options = new DbContextOptionsBuilder<EvidenceDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        return new EvidenceDbContext(options);
    }
}
