using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CaseService.Data.Context;

/// <summary>Design-time only, so `dotnet ef migrations` works without the web host.</summary>
public class CaseDbContextFactory : IDesignTimeDbContextFactory<CaseDbContext>
{
    public CaseDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<CaseDbContext>().UseNpgsql(DesignTimeConnection("ConnectionStrings__Cases", "cases")).Options);

    /// <summary>Design-time placeholder only. Runtime reads configuration and does not use this value.</summary>
    private static string DesignTimeConnection(string variable, string database) =>
        Environment.GetEnvironmentVariable(variable)
        ?? $"Host=localhost;Port=5432;Database={database};Username=design;Password=design";
}
