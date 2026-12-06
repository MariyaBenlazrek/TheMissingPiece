using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using InvestigationService.Data.Context;

namespace InvestigationService.Data;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<InvestigationDbContext>
{
    public InvestigationDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<InvestigationDbContext>();
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Investigations")
            ?? "Host=localhost;Port=5432;Database=investigations;Username=design;Password=design";
        optionsBuilder.UseNpgsql(connectionString);
        return new InvestigationDbContext(optionsBuilder.Options);
    }
}
