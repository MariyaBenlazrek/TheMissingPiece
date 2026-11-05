# Investigation and Evidence/Clue Services

Two ASP.NET Core Web APIs (.NET 10) for a detective-game backend:

- **Investigation Service (Service 3)** - tracks a player's investigation of a case, notes, status and a single accusation.
- **Evidence and Clue Service (Service 5)** - stores evidence and clues per case and records which evidence an investigation has discovered.

No frontend is included in this repository. The services are consumed over HTTP only.

## Architecture and layering

```
HTTP -> Controller -> Application service -> Repository -> EF Core DbContext -> SQL Server
						  |
						  +-> Domain entities (rules and validation)

Investigation API --(HTTP, service token)--> Evidence API   (read discoveries)
```

Projects under `src/`:

| Project | Role |
|---|---|
| `InvestigationService.Api` | Controllers, application service, auth, exception handler, Evidence HTTP client |
| `InvestigationService.Domain` | `Investigation` entity and domain exceptions |
| `InvestigationService.Data` | `InvestigationDbContext`, repository, EF configuration, migrations |
| `EvidenceService.Api` | Controllers, application service, auth, exception handler |
| `EvidenceService.Domain` | `Evidence`, `Clue`, `DiscoveredEvidence`, `DiscoveryRequirement`, domain exceptions |
| `EvidenceService.Data` | `EvidenceDbContext`, repositories, migrations |

Layering as read in the code: controllers only call the application service of their own service; services call repositories; repositories own the DbContext. No Unit of Work is used.

## Prerequisites

- .NET 10 SDK
- SQL Server LocalDB (connection strings use `(localdb)\mssqllocaldb`)

## Setup and run

In Development, each service applies its EF migrations at startup, so the databases are created on first run. Swagger UI is enabled in Development only.

| Service | HTTPS | HTTP | Database |
|---|---|---|---|
| Investigation | https://localhost:45446 | http://localhost:45447 | InvestigationServiceDb (Development profile: InvestigationServiceDb_Dev) |
| Evidence and Clue | https://localhost:45448 | http://localhost:45449 | EvidenceServiceDb |

Run each service in its own terminal from the repository root:

```
dotnet run --project src/EvidenceService.Api
dotnet run --project src/InvestigationService.Api
```

Both expose an anonymous `GET /health` that returns 200. Ports come from each project's launch settings. Not verified: I did not start the services while writing this document; I only ran the build and the tests.

## Configuration

Keys in each service's `appsettings.json` (secret values are not shown here):

| Key | Service | Meaning |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | both | SQL Server LocalDB connection string |
| `ConnectionStrings:EvidenceServiceUrl` | Investigation | Evidence API base URL. Default `http://localhost:45449/api` |
| `Jwt:Authority` | both | Token authority |
| `Jwt:Issuer` | both | Expected token issuer |
| `Jwt:Audience` | both | Expected token audience |
| `Jwt:SigningKey` | both | Symmetric HMAC key used to sign and validate tokens (not printed here) |

CORS: both services allow the origins `http://localhost:5173` and `http://localhost:3000` with any method and header.

## Authentication and scopes

Both services validate JWT bearer tokens (issuer, audience, lifetime, no clock skew). The user id is read from the `sub` claim and must be a non-empty GUID for Investigation endpoints. Scopes are read from the `scope` or `scp` claim, space-separated.

| Policy | Required scope | Used for |
|---|---|---|
| `investigations.read` | `investigations.read` | Investigation GET endpoints |
| `investigations.write` | `investigations.write` | Investigation POST and PATCH |
| `evidence.read` | `evidence.read` | Evidence, clue and discovery GET |
| `evidence.write` | `evidence.write` | Evidence, clue and discovery POST |

Missing or invalid tokens return 401; a valid token without the scope returns 403. There is no token endpoint in these services.

### Getting a development token

Both services share the same issuer, audience and signing key, all in `appsettings.json`. A token is accepted if it is a JWT signed with HMAC-SHA256 using that key, with that issuer and audience, an unexpired `exp`, a `sub` claim containing a user GUID, and a `scope` claim listing the scopes you need.

`scripts/GenerateToken.cs` is limited: it hardcodes the `sub`, grants only `investigations.read`, and expires after 365 days. For write or evidence scopes, create a token yourself with any JWT tool, using the settings above and a `scope` claim such as `investigations.read investigations.write evidence.read evidence.write`. The integration tests under `tests/` build tokens the same way. Never commit a generated token.

## Investigation Service API

Base route `api/investigations`. Status codes come from the controller's `ProducesResponseType` attributes plus the exception handler mapping, and are marked where they differ. All protected endpoints can also return 401 and 403.

| Method | Route | Scope | Request | Response | Status codes |
|---|---|---|---|---|---|
| GET | `/api/investigations/{id}` | read | none | `InvestigationResponse` | 200, 404 |
| GET | `/api/investigations` | read | none | list of `InvestigationResponse` (current user's) | 200 |
| POST | `/api/investigations` | write | `CreateInvestigationRequest` (`caseId`) | `InvestigationResponse` | 201, 400, 409 |
| PATCH | `/api/investigations/{id}` | write | `UpdateInvestigationRequest` (`notes`, `status`) | `InvestigationResponse` | 200, 404, 409; 400 (see below) |
| POST | `/api/investigations/{id}/accusation` | write | `SubmitAccusationRequest` (`suspectId`, `motive`) | `InvestigationResponse` | 200, 400, 404, 409 |
| GET | `/health` | anonymous | none | empty | 200 |

- PATCH 400 (unknown status or notes over 2000 characters) comes from the exception handler. It is not declared on the controller's attributes.
- A user only sees their own investigations; another user's id returns 404.
- Not verified at runtime: the status codes were read from code and covered by the integration tests listed under "Running tests", but not every code was exercised against a running service.

`InvestigationResponse` fields: `investigationId`, `userId`, `caseId`, `status`, `startedAt`, `completedAt`, `notes`, `accusedSuspectId`, `accusedMotive`, `accusationSubmittedAt`, `discoveredEvidence` (list of `discoveryId`, `evidenceId`, `discoveredAt`).

Error mapping (Investigation exception handler, ProblemDetails-shaped body):

| Exception | Status |
|---|---|
| Unauthorized (invalid subject) | 401 |
| Argument errors, invalid suspect, invalid motive, case not found or not published | 400 |
| Investigation not found | 404 |
| Duplicate investigation, already accused, not in progress, already completed, concurrency conflict | 409 |
| Case service unavailable | 503 |
| Anything else | 500 (no detail returned) |

## Evidence and Clue Service API

| Method | Route | Scope | Request | Response | Status codes |
|---|---|---|---|---|---|
| GET | `/api/evidence/{evidenceId}` | read | none | `EvidenceResponse` | 200, 400, 404, 409 |
| GET | `/api/evidence/case/{caseId}` | read | none | list of `EvidenceResponse` | 200, 400, 404, 409 |
| POST | `/api/evidence` | write | `CreateEvidenceRequest` | `EvidenceResponse` | 201, 400, 404, 409 |
| GET | `/api/clues/{clueId}` | read | none | `ClueResponse` | 200, 400, 404, 409 |
| GET | `/api/clues/case/{caseId}` | read | none | list of `ClueResponse` | 200, 400, 404, 409 |
| POST | `/api/clues` | write | `CreateClueRequest` | `ClueResponse` | 201, 400, 404, 409 |
| GET | `/api/discoveries/investigation/{investigationId}` | read | none | list of `DiscoveredEvidenceResponse` | 200, 400, 404, 409 |
| POST | `/api/discoveries` | write | `RecordEvidenceDiscoveryRequest` (`investigationId`, `evidenceId`) | `DiscoveredEvidenceResponse` | 201, 400, 404, 409 |
| GET | `/health` | anonymous | none | empty | 200 |

The 400, 404 and 409 codes are declared on every action; in practice a list GET only returns 200 and the single-item GETs return 200 or 404. 401 and 403 apply to all protected routes.

Evidence service errors are returned as `application/problem+json`:

| Exception | Status |
|---|---|
| Argument errors (domain validation) | 400 |
| Not found (unknown evidence or clue id, unknown required evidence, unknown discovery evidence) | 404 |
| Duplicate discovery, duplicate evidence name or clue name within a case | 409 |
| Anything else | 500 (no detail returned) |

## Business rules

Investigation (domain entity and application service):

- One investigation per user and case. A second start returns 409 (checked in the service and backed by a unique database index).
- An empty case id is rejected.
- One accusation per investigation; a second returns 409.
- An accusation is only accepted while the investigation is in progress (otherwise 409). The suspect id must not be empty and the motive must be 3 to 500 characters (400).
- A successful accusation completes the investigation.
- PATCH accepts notes (max 2000 characters after trimming, otherwise 400) and a status of InProgress, Completed or Abandoned (case-insensitive); any other value returns 400. Only Completed is acted on; InProgress and Abandoned are accepted and ignored.
- Completing an already-completed investigation returns 409 and leaves `completedAt` unchanged.
- Updates use an optimistic concurrency version; a lost race returns 409.

Evidence and Clue:

- Evidence requires case id, name, description and location. Clues require case id, name and description.
- A clue's `requiredEvidenceId`, if supplied, must refer to existing evidence (404 otherwise). It is stored only; clue gating is not implemented.
- Evidence and clue names are unique per case (409 on a duplicate).
- Recording a discovery requires that the evidence exists (404). A repeated discovery of the same evidence for the same investigation returns 409. Discoveries are listed by investigation id.

## Cross-service call

When an investigation is returned, the Investigation Service calls the Evidence Service `GET /discoveries/investigation/{id}` (relative to the configured base URL, default `http://localhost:45449/api`) and returns the result in `discoveredEvidence`.

- Authentication: the client signs its own short-lived service token (subject `investigation-service`, scope `evidence.read`, one hour) with the shared JWT settings. The end user's token is not forwarded.
- Timeout: 10 seconds.
- Failure handling: any failure (network error, timeout, non-success status) is logged as a warning and an empty list is returned. If the Evidence API is down, the investigation endpoints still return 200 with an empty `discoveredEvidence`, which cannot be told apart from an investigation with no evidence.

## Running tests

```
dotnet build FinalProject.slnx
dotnet test FinalProject.slnx
```

Test projects under `tests/`: `InvestigationService.UnitTests`, `InvestigationService.IntegrationTests`, `EvidenceService.UnitTests`, `EvidenceService.IntegrationTests`. Repository unit tests use in-memory SQLite, integration tests run the real application pipeline with test tokens, and the Evidence client tests use a fake HTTP handler with no network.

## Example requests

Replace `<TOKEN>` with a token you generated (see "Getting a development token"). Do not commit real tokens.

```
# Start an investigation (needs investigations.write)
curl -X POST http://localhost:45447/api/investigations -H "Authorization: Bearer <TOKEN>" -H "Content-Type: application/json" -d "{\"caseId\":\"<CASE_GUID>\"}"

# List my investigations (needs investigations.read)
curl http://localhost:45447/api/investigations -H "Authorization: Bearer <TOKEN>"

# Update notes
curl -X PATCH http://localhost:45447/api/investigations/<INVESTIGATION_GUID> -H "Authorization: Bearer <TOKEN>" -H "Content-Type: application/json" -d "{\"notes\":\"Checked the study\"}"

# Submit an accusation
curl -X POST http://localhost:45447/api/investigations/<INVESTIGATION_GUID>/accusation -H "Authorization: Bearer <TOKEN>" -H "Content-Type: application/json" -d "{\"suspectId\":\"<SUSPECT_GUID>\",\"motive\":\"Inheritance\"}"

# Create evidence (needs evidence.write)
curl -X POST http://localhost:45449/api/evidence -H "Authorization: Bearer <TOKEN>" -H "Content-Type: application/json" -d "{\"caseId\":\"<CASE_GUID>\",\"name\":\"Letter\",\"description\":\"A torn letter\",\"locationFound\":\"Study\",\"isImportant\":true}"

# Record a discovery
curl -X POST http://localhost:45449/api/discoveries -H "Authorization: Bearer <TOKEN>" -H "Content-Type: application/json" -d "{\"investigationId\":\"<INVESTIGATION_GUID>\",\"evidenceId\":\"<EVIDENCE_GUID>\"}"

# List evidence for a case (needs evidence.read)
curl http://localhost:45449/api/evidence/case/<CASE_GUID> -H "Authorization: Bearer <TOKEN>"
```

## Known limitations

- Clue gating is not implemented; `requiredEvidenceId` is only stored and checked for existence. The `DiscoveryRequirement` entity is not used by the service.
- Discoveries are not checked against investigation ownership or existence; the Evidence Service accepts any investigation id.
- The Investigation EvidenceClient falls back to an empty list when the Evidence API is down.
- The Abandoned status is unreachable: PATCH accepts it but ignores it.
- The JWT signing key is committed in `appsettings.json` (development use only).
- Vulnerable NuGet packages are reported by the build (NU1903): `Microsoft.OpenApi` 2.3.0 and `SQLitePCLRaw.lib.e_sqlite3` 2.1.10.
- There is no token endpoint, and `scripts/GenerateToken.cs` only grants `investigations.read` with a hardcoded subject and a 365-day expiry. `scripts/JwtGenerator/` is empty.
- `Milestone3-Implementation.md` contains stale routes (for example `/mine`, `/accusations` and query-string evidence routes); this README reflects the code.
- `FinalProjectWeb2.sln` references two projects (`FinalProject` and `FinalProject.Tests`) that do not exist. Use `FinalProject.slnx`.
- The Investigation exception handler writes `application/json`, while the Evidence handler writes `application/problem+json`.
- PATCH 400 on the Investigation Service comes from the exception handler and is not declared on the controller.
- Migrations run automatically only in Development.

## Team and service ownership

| Service | Owner |
|---|---|
| 1 Identity | Luca |
| 2 Case | Luca |
| 3 Investigation | Mariya Benlazrek |
| 4 Interview | Chris |
| 5 Evidence and Clue | Mariya Benlazrek |
| 6 Scoring | Chris |
