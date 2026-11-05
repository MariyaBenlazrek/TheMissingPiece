using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using InvestigationService.Data.Context;

namespace InvestigationService.Data;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<InvestigationDbContext>
{
    public InvestigationDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<InvestigationDbContext>();
        optionsBuilder.UseSqlite("Data Source=investigations.db");
        return new InvestigationDbContext(optionsBuilder.Options);
    }
}
