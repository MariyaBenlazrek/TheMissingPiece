using IdentityService.Data.Entities;
using IdentityService.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace IdentityService.Data.Context;

public class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : DbContext(options)
{
    public DbSet<UserProfile> Users => Set<UserProfile>();
    public DbSet<RevokedAccessToken> RevokedTokens => Set<RevokedAccessToken>();

    protected override void OnModelCreating(ModelBuilder b) =>
        b.ApplyConfigurationsFromAssembly(typeof(IdentityDbContext).Assembly);
}

/// <summary>Design-time only, so `dotnet ef migrations` works without the web host.</summary>
public class IdentityDbContextFactory : Microsoft.EntityFrameworkCore.Design.IDesignTimeDbContextFactory<IdentityDbContext>
{
    public IdentityDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<IdentityDbContext>().UseNpgsql(DesignTimeConnection()).Options);

    /// <summary>Design-time placeholder only. Runtime reads configuration and does not use this value.</summary>
    private static string DesignTimeConnection() =>
        Environment.GetEnvironmentVariable("ConnectionStrings__Identity")
        ?? "Host=localhost;Port=5432;Database=identity;Username=design;Password=design";
}
