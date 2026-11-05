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
  MissingPiece.Client          React, Vite, authorization code + PKCE
tests/
  <Service>.UnitTests
  <Service>.IntegrationTests
  Platform.IntegrationTests    all six APIs in one player journey
```

Dependencies run one way: Domain has no packages, Data references Domain, Api references Data. The client talks to the APIs over HTTP and does not reference those projects.

Each API uses its own SQLite file. In Development the API applies EF Core migrations on startup.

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

The APIs are resource servers. Settings live in `Auth:Authority` and `Auth:Audience` (`missingpiece-api`). The handler checks signature, issuer, audience, and lifetime. No signing key is stored in the repo. The React app uses authorization code with PKCE and does not embed a client secret. Local development expects an OIDC provider at `https://localhost:8443/realms/missingpiece`.

## Run and test

```
dotnet test FinalProject.slnx
npm run build --prefix src/MissingPiece.Client
```

Copy `src/MissingPiece.Client/.env.example` to `.env.local` before `npm run dev`. The dev server proxies `/api/*` to ports 5001–5006.

Design notes are in [Docs/Milestone3.md](Docs/Milestone3.md). Work items are in [Docs/WorkItems.md](Docs/WorkItems.md).
