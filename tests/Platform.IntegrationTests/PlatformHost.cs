using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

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
            TestAuth.Use(services);
            // Typed clients are named after the service interface. Progress uses the default client.
            foreach (var name in new[] { "ICaseClient", "IEvidenceClient", "IInvestigationLookup", "IInvestigationAccess", "ICompletedInterviewCount", "IRevocationLookup", "" })
            {
                services.AddHttpClient(name)
                    .ConfigurePrimaryHttpMessageHandler(() => new ForwardingHandler(router));
            }
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try { File.Delete(_db); } catch { /* the host may still be releasing the file */ }
    }
}
