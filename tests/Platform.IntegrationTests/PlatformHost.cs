using CaseService.Data.Context;
using EvidenceService.Data.Context;
using IdentityService.Data.Context;
using InterviewService.Data.Context;
using InvestigationService.Data.Context;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using ProgressService.Data.Context;

namespace Platform.IntegrationTests;

public sealed class PlatformHost<TProgram>(string connectionName, IReadOnlyDictionary<string, string?> settings, HostRouter router)
    : WebApplicationFactory<TProgram> where TProgram : class
{
    private readonly string _db = Path.Combine(Path.GetTempPath(), $"missingpiece-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting($"ConnectionStrings:{connectionName}", $"Data Source={_db}");
        foreach (var (key, value) in settings)
            builder.UseSetting(key, value);

        builder.ConfigureServices(services =>
        {
            switch (connectionName)
            {
                case "Identity":
                    UseSqlite<IdentityDbContext>(services);
                    break;
                case "Cases":
                    UseSqlite<CaseDbContext>(services);
                    break;
                case "Evidence":
                    UseSqlite<EvidenceDbContext>(services);
                    break;
                case "Investigations":
                    UseSqlite<InvestigationDbContext>(services);
                    break;
                case "Interviews":
                    UseSqlite<InterviewDbContext>(services);
                    break;
                case "Progress":
                    UseSqlite<ProgressDbContext>(services);
                    break;
                default:
                    throw new InvalidOperationException($"No database is registered for {connectionName}.");
            }

            TestAuth.Use(services);
            // Typed clients are named after the service interface. Progress uses the default client.
            foreach (var name in new[] { "ICaseClient", "IEvidenceClient", "IInvestigationLookup", "IInvestigationAccess", "ICompletedInterviewCount", "IRevocationLookup", "" })
            {
                services.AddHttpClient(name)
                    .ConfigurePrimaryHttpMessageHandler(() => new ForwardingHandler(router));
            }
        });
    }

    private void UseSqlite<TContext>(IServiceCollection services) where TContext : DbContext
    {
        services.RemoveAll<TContext>();
        services.RemoveAll<DbContextOptions<TContext>>();
        services.RemoveAll<IDbContextOptionsConfiguration<TContext>>();
        services.AddDbContext<TContext>(options => options.UseSqlite($"Data Source={_db}"));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try { File.Delete(_db); } catch { /* the host may still be releasing the file */ }
    }
}
