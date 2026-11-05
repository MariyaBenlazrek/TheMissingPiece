using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CaseService.Data.Context;

/// <summary>Design-time only, so `dotnet ef migrations` works without the web host.</summary>
public class CaseDbContextFactory : IDesignTimeDbContextFactory<CaseDbContext>
{
    public CaseDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<CaseDbContext>().UseSqlite("Data Source=cases.db").Options);
}
