using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace InterviewService.Data.Context;

/// <summary>Design-time only, so `dotnet ef migrations` works without the web host.</summary>
public class InterviewDbContextFactory : IDesignTimeDbContextFactory<InterviewDbContext>
{
    public InterviewDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<InterviewDbContext>().UseNpgsql(DesignTimeConnection()).Options);

    /// <summary>Design-time placeholder only. Runtime reads configuration and does not use this value.</summary>
    private static string DesignTimeConnection() =>
        Environment.GetEnvironmentVariable("ConnectionStrings__Interviews")
        ?? "Host=localhost;Port=5432;Database=interviews;Username=design;Password=design";
}
