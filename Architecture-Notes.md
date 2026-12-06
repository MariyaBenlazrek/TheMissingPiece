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

Identity does not call the other services. `GET /api/health` is public on every API. Other routes require a bearer token from Keycloak.
