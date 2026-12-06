using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ProgressService.Data.Context;

/// <summary>Design-time only, so `dotnet ef migrations` works without the web host.</summary>
public class ProgressDbContextFactory : IDesignTimeDbContextFactory<ProgressDbContext>
{
    public ProgressDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<ProgressDbContext>().UseNpgsql(DesignTimeConnection()).Options);

    /// <summary>Design-time placeholder only. Runtime reads configuration and does not use this value.</summary>
    private static string DesignTimeConnection() =>
        Environment.GetEnvironmentVariable("ConnectionStrings__Progress")
        ?? "Host=localhost;Port=5432;Database=progress;Username=design;Password=design";
}
