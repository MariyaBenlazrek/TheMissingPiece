# The Missing Piece

Six independently runnable ASP.NET Core APIs and one React client. A player signs in, opens a published mystery, investigates it, finds evidence, interviews a suspect, and reads a scorecard.

## Layout

```
src/
  IdentityService.Domain|Data|Api
  CaseService.Domain|Data|Api
  InvestigationService.Domain|Data|Api
  EvidenceService.Domain|Data|Api
  InterviewService.Domain|Data|Api
  ProgressService.Domain|Data|Api
  Contracts/TheMissingPiece.Contracts   shared response types only
  MissingPiece.Client          React, Vite, authorization code + PKCE
tests/
  <Service>.UnitTests
  <Service>.IntegrationTests
  Platform.IntegrationTests    all six APIs in one player journey
```

Dependencies run one way: Domain has no packages, Data references Domain, Api references Data. Case, Evidence, Investigation, and Progress also reference Contracts. No service references another service. The client talks to the APIs over HTTP and does not reference those projects.

Each API owns one PostgreSQL database: `identity`, `cases`, `investigations`, `evidence`, `interviews`, and `progress`. Case, Identity, Interview, and Progress apply EF Core migrations on startup. Evidence and Investigation do that in Development. A missing connection string stops startup. `dotnet test` still uses a throwaway SQLite file and does not start PostgreSQL.

## Ports

| Service | URL |
|---|---|
| Identity | http://localhost:5001 |
| Case | http://localhost:5002 |
| Investigation | http://localhost:5003 |
| Evidence | http://localhost:5004 |
| Interview | http://localhost:5005 |
| Progress | http://localhost:5006 |
| React client | http://localhost:5173 |

`GET /api/health` on every API is public. Other routes require a bearer token.

## Authentication

The APIs are resource servers. Settings live in `Auth:Authority` and `Auth:Audience` (`missingpiece-api`). The handler checks signature, issuer, audience, and lifetime. No signing key is stored in the repo. The React app uses authorization code with PKCE and does not embed a client secret. Local development uses Keycloak at `http://localhost:8080/realms/missingpiece`. The base `appsettings.json` still points at `https://localhost:8443` for a non-development provider. `appsettings.Development.json` overrides the authority when you run locally.

## Run with a player and a case

This needs Docker.

1. From the repo root, copy `.env.example` to `.env` and set `POSTGRES_USER`, `POSTGRES_PASSWORD`, `KC_BOOTSTRAP_ADMIN_USERNAME`, `KC_BOOTSTRAP_ADMIN_PASSWORD`, `PLAYER_PASSWORD` (12 characters or more), and `PROGRESS_CLIENT_SECRET`. Those values stay out of git. The player username imported by the realm is `player`.
   Give the Progress API the same client secret, once: `dotnet user-secrets set ServiceAuth:ClientSecret <value> --project src/ProgressService.Api`. Progress uses it to get its own `cases.solution` token from Keycloak (client credentials) before it reads a hidden case solution.
   Give each API its connection string. The name is `ConnectionStrings:<Service>` and the environment variable is `ConnectionStrings__<Service>`. The six names are `Identity`, `Cases`, `Investigations`, `Evidence`, `Interviews`, and `Progress`. For example, `ConnectionStrings__Identity=Host=localhost;Port=5432;Database=identity;Username=<POSTGRES_USER>;Password=<POSTGRES_PASSWORD>`. Use the database name that matches the service. Do not commit these strings.
2. Run `docker compose up` and wait until Keycloak finishes importing the realm. Compose also starts PostgreSQL and creates the six databases. After changing the realm file or `.env`, run `docker compose down` first so the realm is imported again. `docker compose down -v` also removes the PostgreSQL volume.
3. Start each API with `dotnet run --project src/<Service>.Api`. The Case and Evidence APIs insert The Blackwood Murder the first time their Development databases are empty.
4. In `src/MissingPiece.Client`, copy `.env.example` to `.env.local` and run `npm run dev`.
5. Open http://localhost:5173 and sign in as `player` with the `PLAYER_PASSWORD` from your `.env`. The Keycloak admin console uses the admin username and password from that same file.

Available cases lists The Blackwood Murder. Start an investigation from that case. The restaurant receipt stays locked until a discovery is recorded.

## Run and test

```
dotnet build FinalProject.slnx
dotnet test FinalProject.slnx
npm run build --prefix src/MissingPiece.Client
```

The test run does not call PostgreSQL or Azure.

Package versions are pinned in `packages.lock.json` files. After adding or upgrading a package, run `dotnet restore FinalProject.slnx` and commit the changed lock files. CI (`.github/workflows/ci.yml`) restores in locked mode, builds, runs every test project, lints and builds the client, and lists vulnerable packages. Dependabot (`.github/dependabot.yml`) opens weekly update PRs for NuGet, npm, and GitHub Actions.

Copy `src/MissingPiece.Client/.env.example` to `.env.local` before `npm run dev`. The dev server proxies `/api/*` to ports 5001–5006.

Design notes are in [Docs/Milestone3.md](Docs/Milestone3.md). Work items are in [Docs/WorkItems.md](Docs/WorkItems.md).
