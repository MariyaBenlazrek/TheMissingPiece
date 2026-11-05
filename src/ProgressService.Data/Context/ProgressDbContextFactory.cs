using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ProgressService.Data.Context;

/// <summary>Design-time only, so `dotnet ef migrations` works without the web host.</summary>
public class ProgressDbContextFactory : IDesignTimeDbContextFactory<ProgressDbContext>
{
    public ProgressDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<ProgressDbContext>().UseSqlite("Data Source=progress.db").Options);
}
