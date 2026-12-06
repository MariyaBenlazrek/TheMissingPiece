# Architecture notes

Six ASP.NET Core services and one React client. Each service is a Domain, Data, and Api project. Domain has no packages. Data references Domain and owns that service's EF Core model. Api references Data. Case, Evidence, Investigation, and Progress also reference `TheMissingPiece.Contracts` for the two response types that cross a service boundary. No service references another service's project. The client calls the APIs over HTTP.

## Databases

Each service has its own PostgreSQL database: `identity`, `cases`, `investigations`, `evidence`, `interviews`, and `progress`. One local Postgres container creates them. Connection strings come from user secrets or environment variables and are not committed. Case, Identity, Interview, and Progress apply migrations on startup. Evidence and Investigation apply them in Development. Automated tests use SQLite and `EnsureCreated`, so the test suite does not need PostgreSQL.

## Service calls

- The client calls all six APIs.
- Investigation calls Case to check that a case is published, Evidence for discoveries, and Identity to see if the caller's token was revoked.
- Evidence calls Investigation for access, Interview for completed interviews, and Identity for revocation.
- Interview calls Investigation to confirm the investigation, and Identity for revocation.
- Progress calls Investigation, Case, Evidence, and Interview for live counts, Case for the hidden solution, and Identity for revocation.
- Case calls Identity for revocation.

Identity does not call the other services. `GET /api/health`, `/health` and `/alive` are public on every API. Other routes require a bearer token from Keycloak.

## Local composition with .NET Aspire

`src/MissingPiece.AppHost` composes the whole system for development: one PostgreSQL container with six databases, Keycloak with the imported realm, the six APIs, and the Vite client. Every API references `src/MissingPiece.ServiceDefaults` and calls `AddServiceDefaults()` and `MapDefaultEndpoints()`.

- **Service discovery.** The AppHost names each API (`case-api`, `evidence-api`, ...) and sets `Services:*` to `https+http://<name>/`. ServiceDefaults adds service discovery to every `HttpClient`, so those names resolve to the running endpoints. `appsettings.json` keeps fixed localhost addresses, so an API started alone with `dotnet run` still works.
- **Data ownership.** `WithReference(db, connectionName: ...)` gives each API only its own database's connection string.
- **Secrets.** The Keycloak admin credentials, the player password and the Progress client secret are AppHost parameters kept in user secrets. Progress and Keycloak receive the same client-secret parameter, so they cannot drift apart. The Postgres password is generated.
- **Health.** `/health` (readiness) and `/alive` (liveness) are mapped in every environment and allow anonymous access, because each API's fallback policy otherwise requires a signed-in user. They return only a status. The dashboard uses `/health`; Azure Container Apps probes will use the same endpoints.
- **Trade-off: no automatic retries.** The Aspire template adds the standard resilience handler (retries, circuit breaker) to every `HttpClient`. We removed it. Each cross-service call already has a short timeout and a fallback, and the token-revocation check runs on every request, so retries would multiply latency during an outage and hide failures instead of failing fast. The cost is that one transient network error fails a request instead of being retried.
