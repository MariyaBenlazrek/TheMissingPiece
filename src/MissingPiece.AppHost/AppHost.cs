// The Missing Piece: local composition of every resource with .NET Aspire.
// `aspire run` starts PostgreSQL (six databases), Keycloak, the six APIs, and the React client.
// Each API can still be started on its own with `dotnet run`; this AppHost is a development orchestrator, not a runtime dependency.
var builder = DistributedApplication.CreateBuilder(args);

// Azure Container Apps environment: `aspire deploy` publishes every resource below into it (plus a container registry
// and Log Analytics workspace). Express: the lightweight, per-second-billed environment type Azure creates for new subscriptions here.
// It has no managed dashboard, no storage and no TCP ingress. Ignored by `aspire run`, which keeps using local containers and processes.
#pragma warning disable ASPIREACAEXPRESS001 // AsExpress is a preview API
builder.AddAzureContainerAppEnvironment("aca-env").AsExpress();
#pragma warning restore ASPIREACAEXPRESS001

// Secrets are AppHost parameters, read from user secrets (Parameters:<name>) or prompted for by the dashboard. Never in source.
var keycloakAdminUser = builder.AddParameter("keycloak-admin-username");
var keycloakAdminPassword = builder.AddParameter("keycloak-admin-password", secret: true);
var playerPassword = builder.AddParameter("player-password", secret: true);
var progressClientSecret = builder.AddParameter("progress-client-secret", secret: true);

// One PostgreSQL server, one database per service. Each service only receives its own connection string.
// Locally it is a container (data volume keeps data across restarts). On Azure it is a Flexible Server, because express
// environments cannot run a TCP database container. The admin password is a secret parameter (Container App secret, not Key Vault: express has no Key Vault references).
var postgresUser = builder.AddParameter("postgres-admin-username", "mpadmin");
var postgresPassword = builder.AddParameter("postgres-admin-password", secret: true);
var postgres = builder.AddAzurePostgresFlexibleServer("postgres")
    .WithPasswordAuthentication(postgresUser, postgresPassword)
    .RunAsContainer(c => c.WithDataVolume("missingpiece-postgres-data"));
var identityDb = postgres.AddDatabase("identity-db", "identity");
var casesDb = postgres.AddDatabase("cases-db", "cases");
var investigationsDb = postgres.AddDatabase("investigations-db", "investigations");
var evidenceDb = postgres.AddDatabase("evidence-db", "evidence");
var interviewsDb = postgres.AddDatabase("interviews-db", "interviews");
var progressDb = postgres.AddDatabase("progress-db", "progress");

// Locally Aspire injects the connection string. On Azure the APIs get an explicit one: referencing the Flexible Server resource
// would store the strings in Key Vault, which express environments cannot read.
void WithDb<T, TDb>(IResourceBuilder<T> app, IResourceBuilder<TDb> db, string name, string database)
    where T : IResourceWithEnvironment, IResourceWithWaitSupport
    where TDb : class, IResourceWithConnectionString
{
    if (builder.ExecutionContext.IsRunMode) app.WithReference(db, connectionName: name).WaitFor(db);
    else app.WithEnvironment($"ConnectionStrings__{name}",
        ReferenceExpression.Create($"Host={postgres.Resource.HostName};Database={database};Username={postgresUser};Password={postgresPassword};Ssl Mode=Require"));
}

// The browser-facing client URL. Locally it is the fixed Vite port. On Azure it is a parameter, because the client and Keycloak
// reference each other (Keycloak needs the client redirect URI, the client needs the Keycloak URL): deploy once, read the client
// URL from the output, set `Parameters:client-public-url`, and deploy again.
IResourceBuilder<ParameterResource>? clientPublicUrl = builder.ExecutionContext.IsPublishMode ? builder.AddParameter("client-public-url") : null;
var clientUrl = clientPublicUrl is null ? ReferenceExpression.Create($"http://localhost:5173") : ReferenceExpression.Create($"{clientPublicUrl}");

// Keycloak from infra/keycloak/Dockerfile: the committed realm and start script are baked into the image (Azure cannot bind-mount).
// The secrets and client URL are substituted into the realm import when the container starts. Host port 8080 is fixed locally
// because the realm and the client expect that issuer URL; behind Azure ingress the forwarded headers make the issuer https.
var keycloak = builder.AddDockerfile("keycloak", "../../infra/keycloak")
    .WithHttpEndpoint(port: builder.ExecutionContext.IsRunMode ? 8080 : null, targetPort: 8080, name: "http")
    .WithEnvironment("KC_BOOTSTRAP_ADMIN_USERNAME", keycloakAdminUser)
    .WithEnvironment("KC_BOOTSTRAP_ADMIN_PASSWORD", keycloakAdminPassword)
    .WithEnvironment("PLAYER_PASSWORD", playerPassword)
    .WithEnvironment("PROGRESS_CLIENT_SECRET", progressClientSecret)
    .WithEnvironment("CLIENT_URL", clientUrl)
    .WithEnvironment("KC_PROXY_HEADERS", "xforwarded")
    .WithHttpHealthCheck("/realms/missingpiece")
    // Keycloak's JVM is OOM-killed at the default container size; 1 vCPU / 2Gi is enough for start-dev.
    .PublishAsAzureContainerApp((infra, app) =>
    {
        var resources = app.Template.Containers[0].Value!.Resources = new Azure.Provisioning.AppContainers.AppContainerResources();
        resources.Cpu = 1.0;
        resources.Memory = "2Gi";
    })
    .WithExternalHttpEndpoints();

// Token issuer seen by the APIs. On Azure this is the public https Keycloak URL, the same one the browser signs in against.
var authority = ReferenceExpression.Create($"{keycloak.GetEndpoint("http")}/realms/missingpiece");

// Ingress decision (Azure): external for the client, Keycloak and all six APIs, because the production client calls each API
// directly from the browser (api.ts) and signs in against Keycloak. PostgreSQL stays internal. Every API still requires a JWT.
// The six APIs. Resource names are the service-discovery names: "https+http://case-api" resolves to the Case API.
// Services:* settings override the localhost defaults in appsettings.json, so the same code runs with or without Aspire.
var identityApi = builder.AddDotnetProject("identity-api", "../IdentityService.Api/IdentityService.Api.csproj")
    .WithEnvironment("Auth__Authority", authority).WaitFor(keycloak)
    .WithHttpHealthCheck("/health")
    .WithExternalHttpEndpoints();

var caseApi = builder.AddDotnetProject("case-api", "../CaseService.Api/CaseService.Api.csproj")
    .WithEnvironment("Auth__Authority", authority).WaitFor(keycloak)
    .WithReference(identityApi).WithEnvironment("Services__Identity", "https+http://identity-api/")
    .WithHttpHealthCheck("/health")
    .WithExternalHttpEndpoints();

var evidenceApi = builder.AddDotnetProject("evidence-api", "../EvidenceService.Api/EvidenceService.Api.csproj")
    .WithEnvironment("Auth__Authority", authority).WaitFor(keycloak)
    .WithReference(identityApi).WithEnvironment("Services__Identity", "https+http://identity-api/")
    .WithHttpHealthCheck("/health")
    .WithExternalHttpEndpoints();

var investigationApi = builder.AddDotnetProject("investigation-api", "../InvestigationService.Api/InvestigationService.Api.csproj")
    .WithEnvironment("Auth__Authority", authority).WaitFor(keycloak)
    .WithReference(identityApi).WithEnvironment("Services__Identity", "https+http://identity-api/")
    .WithReference(caseApi).WithEnvironment("Services__Case", "https+http://case-api/")
    .WithReference(evidenceApi).WithEnvironment("Services__Evidence", "https+http://evidence-api/api/")
    .WithHttpHealthCheck("/health")
    .WithExternalHttpEndpoints();

var interviewApi = builder.AddDotnetProject("interview-api", "../InterviewService.Api/InterviewService.Api.csproj")
    .WithEnvironment("Auth__Authority", authority).WaitFor(keycloak)
    .WithReference(identityApi).WithEnvironment("Services__Identity", "https+http://identity-api/")
    .WithReference(investigationApi).WithEnvironment("Services__Investigation", "https+http://investigation-api/")
    .WithHttpHealthCheck("/health")
    .WithExternalHttpEndpoints();

// Evidence also calls Investigation and Interview; added after those resources exist.
evidenceApi
    .WithReference(investigationApi).WithEnvironment("Services__Investigation", "https+http://investigation-api/")
    .WithReference(interviewApi).WithEnvironment("Services__Interview", "https+http://interview-api/");

var progressApi = builder.AddDotnetProject("progress-api", "../ProgressService.Api/ProgressService.Api.csproj")
    .WithEnvironment("Auth__Authority", authority).WaitFor(keycloak)
    .WithEnvironment("ServiceAuth__ClientSecret", progressClientSecret)
    .WithReference(identityApi).WithEnvironment("Services__Identity", "https+http://identity-api/")
    .WithReference(caseApi).WithEnvironment("Services__Case", "https+http://case-api/")
    .WithReference(investigationApi).WithEnvironment("Services__Investigation", "https+http://investigation-api/")
    .WithReference(evidenceApi).WithEnvironment("Services__Evidence", "https+http://evidence-api/api/")
    .WithReference(interviewApi).WithEnvironment("Services__Interview", "https+http://interview-api/")
    .WithHttpHealthCheck("/health")
    .WithExternalHttpEndpoints();

WithDb(identityApi, identityDb, "Identity", "identity");
WithDb(caseApi, casesDb, "Cases", "cases");
WithDb(investigationApi, investigationsDb, "Investigations", "investigations");
WithDb(evidenceApi, evidenceDb, "Evidence", "evidence");
WithDb(interviewApi, interviewsDb, "Interviews", "interviews");
WithDb(progressApi, progressDb, "Progress", "progress");

// CORS: the APIs allow only the client origin. appsettings.json already allows localhost:5173, so only Azure needs the override.
if (builder.ExecutionContext.IsPublishMode)
{
    // The container user cannot write under /app; /tmp is writable (and ephemeral, which is fine for the demo).
    identityApi.WithEnvironment("ProfilePictures__Path", "/tmp/profile-pictures");
    identityApi.WithEnvironment("Cors__Origins__0", clientUrl);
    caseApi.WithEnvironment("Cors__Origins__0", clientUrl);
    evidenceApi.WithEnvironment("Cors__Origins__0", clientUrl);
    investigationApi.WithEnvironment("Cors__Origins__0", clientUrl);
    interviewApi.WithEnvironment("Cors__Origins__0", clientUrl);
    progressApi.WithEnvironment("Cors__Origins__0", clientUrl);
}

if (builder.ExecutionContext.IsRunMode)
{
    // React client (Vite dev server). Port 5173 is fixed because the Keycloak realm only accepts that redirect URI.
    // The Vite proxy forwards /api/* to the APIs using the service addresses injected by these references.
    builder.AddViteApp("client", "../MissingPiece.Client")
        .WithEndpoint("http", endpoint => endpoint.Port = 5173)
        .WithReference(identityApi)
        .WithReference(caseApi)
        .WithReference(investigationApi)
        .WithReference(evidenceApi)
        .WithReference(interviewApi)
        .WithReference(progressApi)
        .WaitFor(keycloak)
        .WithExternalHttpEndpoints();
}
else
{
    // Azure: nginx image with the built client. The browser calls every API directly, so it receives their public URLs
    // as settings (written to config.js at start) instead of build-time values.
    builder.AddDockerfile("client", "../MissingPiece.Client")
        .WithHttpEndpoint(targetPort: 80, name: "http")
        .WithEnvironment("OIDC_AUTHORITY", authority)
        .WithEnvironment("IDENTITY_API", identityApi.GetEndpoint("http"))
        .WithEnvironment("CASE_API", caseApi.GetEndpoint("http"))
        .WithEnvironment("INVESTIGATION_API", investigationApi.GetEndpoint("http"))
        .WithEnvironment("EVIDENCE_API", evidenceApi.GetEndpoint("http"))
        .WithEnvironment("INTERVIEW_API", interviewApi.GetEndpoint("http"))
        .WithEnvironment("PROGRESS_API", progressApi.GetEndpoint("http"))
        .WithExternalHttpEndpoints();
}

builder.Build().Run();
