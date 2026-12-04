extern alias CaseApi;
extern alias EvidenceApi;
extern alias IdentityApi;
extern alias InterviewApi;
extern alias InvestigationApi;
extern alias ProgressApi;

namespace Platform.IntegrationTests;

public sealed class PlatformFixture : IAsyncLifetime
{
    private readonly HostRouter _router = new();
    private readonly List<IDisposable> _hosts = [];

    public HttpClient Identity { get; private set; } = null!;
    public HttpClient Cases { get; private set; } = null!;
    public HttpClient Investigations { get; private set; } = null!;
    public HttpClient Evidence { get; private set; } = null!;
    public HttpClient Interviews { get; private set; } = null!;
    public HttpClient Progress { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var identity = new PlatformHost<IdentityApi::Program>("Identity", Empty, _router);
        var cases = new PlatformHost<CaseApi::Program>("Cases", new Dictionary<string, string?>
        {
            ["Services:Identity"] = "http://identity.test/",
        }, _router);
        var evidence = new PlatformHost<EvidenceApi::Program>("Evidence", new Dictionary<string, string?>
        {
            ["Services:Interview"] = "http://interview.test/",
            ["Services:Investigation"] = "http://investigation.test/",
            ["Services:Identity"] = "http://identity.test/",
        }, _router);
        var investigations = new PlatformHost<InvestigationApi::Program>("Investigations", new Dictionary<string, string?>
        {
            ["Services:Case"] = "http://case.test/",
            ["Services:Evidence"] = "http://evidence.test/api/",
            ["Services:Identity"] = "http://identity.test/",
        }, _router);
        var interviews = new PlatformHost<InterviewApi::Program>("Interviews", new Dictionary<string, string?>
        {
            ["Services:Investigation"] = "http://investigation.test/",
            ["Services:Identity"] = "http://identity.test/",
            ["Botpress:WebhookId"] = "",
        }, _router);
        var progress = new PlatformHost<ProgressApi::Program>("Progress", new Dictionary<string, string?>
        {
            ["Services:Investigation"] = "http://investigation.test/",
            ["Services:Case"] = "http://case.test/",
            ["Services:Evidence"] = "http://evidence.test/api/",
            ["Services:Interview"] = "http://interview.test/",
            ["Services:Identity"] = "http://identity.test/",
            ["ServiceAuth:ClientId"] = ServiceClientId,
            ["ServiceAuth:ClientSecret"] = ServiceClientSecret,
            ["ServiceAuth:TokenEndpoint"] = "http://idp.test/token",
        }, _router);

        _hosts.AddRange([identity, cases, evidence, investigations, interviews, progress]);

        Identity = Client(identity);
        Cases = Client(cases);
        Evidence = Client(evidence);
        Investigations = Client(investigations);
        Interviews = Client(interviews);
        Progress = Client(progress);

        _router.Map("identity.test", identity.Server.CreateHandler());
        _router.Map("case.test", cases.Server.CreateHandler());
        _router.Map("evidence.test", evidence.Server.CreateHandler());
        _router.Map("investigation.test", investigations.Server.CreateHandler());
        _router.Map("interview.test", interviews.Server.CreateHandler());
        _router.Map("progress.test", progress.Server.CreateHandler());
        _router.Map("idp.test", new FakeTokenEndpoint(ServiceClientId, ServiceClientSecret));

        await Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        Identity.Dispose();
        Cases.Dispose();
        Investigations.Dispose();
        Evidence.Dispose();
        Interviews.Dispose();
        Progress.Dispose();
        foreach (var host in _hosts) host.Dispose();
        return Task.CompletedTask;
    }

    private static HttpClient Client<TProgram>(PlatformHost<TProgram> host) where TProgram : class
    {
        var client = host.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(20);
        return client;
    }

    private static readonly Dictionary<string, string?> Empty = new();
    private const string ServiceClientId = "progress-service";
    private const string ServiceClientSecret = "test-only-client-secret"; // never used outside tests
}

[CollectionDefinition("platform")]
public sealed class PlatformCollection : ICollectionFixture<PlatformFixture>;
