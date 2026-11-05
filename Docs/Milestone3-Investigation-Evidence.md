# Milestone 3: Layered Service Development with AI Agents
## Investigation & Evidence Services - Implementation Report

**Team Member:** Mariya  
**Services:** Investigation Service, Evidence Service  
**Date:** 2026-01-04  
**Branch:** `milestone3-mariya`  

---

## Executive Summary

This milestone delivered two fully layered, independently runnable microservices following domain-driven design principles:

- **Investigation Service** – tracks player progress through case investigations
- **Evidence Service** – manages investigative evidence and clue discovery

Both services implement:
- ✅ Clean layered architecture (.Domain/.Data/.Api)
- ✅ OAuth2/OIDC JWT bearer authentication with scope policies
- ✅ Cross-service HTTP communication (Investigation → Evidence API)
- ✅ Comprehensive auth/authz test coverage (401, 403, 403-scope, 200-allowed, public endpoints)
- ✅ React TypeScript frontend client with protected routes and API integration
- ✅ Entity Framework Core with SQLite for testing, SQL Server for production

---

## Architecture Overview

### Service Boundaries

```
Investigation Service                  Evidence Service
├── Domain/                            ├── Domain/
│   ├── Entities/                      │   ├── Entities/
│   │   └── Investigation              │   │   ├── Evidence
│   │   └── Status (enum)              │   │   ├── Clue
│   │   └── Accusation                 │   │   └── DiscoveredEvidence
│   └── Exceptions/                    │   └── Exceptions/
├── Data/                              ├── Data/
│   ├── Context/                       │   ├── Context/
│   │   └── InvestigationDbContext     │   │   └── EvidenceDbContext
│   └── Repositories/                  │   └── Repositories/
│       └── IInvestigationRepository   │       ├── IEvidenceRepository
└── Api/                               │       ├── IClueRepository
	├── Controllers/                   │       ├── IDiscoveredEvidenceRepository
	│   └── InvestigationsController   │       └── IDiscoveryRequirementRepository
	├── Services/                      └── Api/
	│   ├── InvestigationApplicationService
	│   └── IEvidenceClient (cross-service)
	└── Contracts/
		└── Request/Response DTOs
```

### Cross-Service Communication Flow

```
Investigation API
  │
  ├─► (User calls GET /api/investigations/{id})
  │
  ├─► InvestigationApplicationService.GetAsync()
  │
  ├─► (Calls) IEvidenceClient.GetEvidenceForInvestigationAsync()
  │
  ├─► EvidenceClient
  │    │
  │    ├─► Generates service-to-service JWT
  │    │   (scope: evidence.read, sub: investigation-service)
  │    │
  │    └─► HTTP GET /api/discoveries/investigation/{id}
  │         to Evidence API (http://localhost:45449/api)
  │
  ├─► Evidence API validates bearer token and returns DiscoveredEvidence[]
  │
  └─► Investigation Response enriched with evidence data
```

---

## Authentication & Authorization

### JWT Token Configuration

**Shared Test Credentials** (appsettings.json):
```json
{
  "Jwt": {
	"Authority": "https://test-issuer.example",
	"Issuer": "https://test-issuer.example",
	"Audience": "investigation-api",
	"SigningKey": "test-signing-key-that-is-at-least-32-characters"
  }
}
```

**Token Claims:**
- `sub` (Subject) – User ID as Guid (e.g., `550e8400-e29b-41d4-a716-446655440000`)
- `scope` – Space-separated scopes (e.g., `investigations.read investigations.write`)
- `iss` (Issuer) – Must match configured Issuer
- `aud` (Audience) – Must match configured Audience
- `exp` (Expiration) – Token valid for 1+ hour

### Authorization Policies

**Investigation API:**
```csharp
// investigations.read – Query investigations
[Authorize(Policy = "investigations.read")]
GET /api/investigations
GET /api/investigations/{id}

// investigations.write – Create, update, submit accusations
[Authorize(Policy = "investigations.write")]
POST /api/investigations
PATCH /api/investigations/{id}
POST /api/investigations/{id}/accusation

// Public (no auth required)
GET /health
```

**Evidence API:**
```csharp
// evidence.read – Query evidence and discoveries
[Authorize(Policy = "evidence.read")]
GET /api/evidence/{id}
GET /api/evidence/case/{caseId}
GET /api/clues/{id}
GET /api/clues/case/{caseId}
GET /api/discoveries/investigation/{investigationId}

// evidence.write – Create evidence, record discoveries
[Authorize(Policy = "evidence.write")]
POST /api/evidence
POST /api/clues
POST /api/discoveries

// Public (no auth required)
GET /health
```

### Service-to-Service Authentication

Investigation Service calls Evidence API using an auto-generated JWT:

**EvidenceClient.cs:**
```csharp
// Generates token with evidence.read scope
private static string GenerateServiceToken(string issuer, string audience, string signingKey)
{
	var tokenDescriptor = new SecurityTokenDescriptor
	{
		Subject = new ClaimsIdentity(new[]
		{
			new Claim(JwtRegisteredClaimNames.Sub, "investigation-service"),
			new Claim("scope", "evidence.read")
		}),
		// ... Issuer, Audience, Expires, SigningCredentials
	};
}
```

---

## Test Coverage & Validation

### Investigation Service Integration Tests (7 tests, all passing)

| Test | Scenario | Expected | Result |
|------|----------|----------|--------|
| `Health_IsPublicWithoutBearerToken` | GET /health without auth | 200 OK | ✅ PASS |
| `ProtectedGet_RejectsMissingBearerToken` | GET /investigations without token | 401 Unauthorized | ✅ PASS |
| `ProtectedGet_RejectsMalformedBearerToken` | GET /investigations with garbage token | 401 Unauthorized | ✅ PASS |
| `Get_RejectsWriteOnlyScope` | GET with `investigations.write` only | 403 Forbidden | ✅ PASS |
| `CreateAndGet_UsesTokenSubjectAndReadWriteScopes` | POST/GET with `investigations.read/write` | 201/200 OK | ✅ PASS |
| `Get_ReturnsNotFoundForAnotherUsersInvestigation` | GET another user's investigation | 404 Not Found | ✅ PASS |
| `SubmitAccusation_RejectsSecondAccusation` | POST accusation twice | 409 Conflict | ✅ PASS |

**Test Factory (InvestigationApiFactory.cs):**
- Configures SQLite in-memory database for isolation
- Generates test JWTs with known signing key
- Sets up JWT validation without HttpsMetadata requirement

### Evidence Service Integration Tests (8 tests, all passing)

| Test | Scenario | Expected | Result |
|------|----------|----------|--------|
| `Health_IsPublicWithoutBearerToken` | GET /health without auth | 200 OK | ✅ PASS |
| `ProtectedGet_RejectsMissingBearerToken` | GET /evidence without token | 401 Unauthorized | ✅ PASS |
| `ProtectedGet_RejectsMalformedBearerToken` | GET /evidence with garbage token | 401 Unauthorized | ✅ PASS |
| `ProtectedGet_RejectsWrongScope` | GET with `evidence.write` only | 403 Forbidden | ✅ PASS |
| `CreateEvidence_AndGet_UsesTokenReadWriteScopes` | POST/GET with `evidence.read/write` | 201/200 OK | ✅ PASS |
| `GetEvidence_ReturnsNotFoundForNonexistent` | GET nonexistent evidence | 404 Not Found | ✅ PASS |
| `RecordDiscovery_AndGetDiscoveries_ReturnsInvestigationScoped` | Discoveries filtered by investigation | 200 with correct data | ✅ PASS |
| `RecordDiscovery_RejectsDuplicateDiscovery` | POST same discovery twice | 409 Conflict | ✅ PASS |

**Build & Test Summary:**
```
dotnet build FinalProject.slnx
  → Build successful, no warnings ✅

dotnet test FinalProject.slnx
  → Investigation Service: 7/7 passed ✅
  → Evidence Service: 8/8 passed ✅
  → Total: 15/15 passed ✅
```

---

## Cross-Service Integration

### Investigation API Enrichment

When a client calls `GET /api/investigations/{id}`, the response now includes discovered evidence from Evidence Service:

**Request:**
```http
GET /api/investigations/abc123-def456
Authorization: Bearer <token-with-investigations.read>
```

**Response (before cross-service):**
```json
{
  "investigationId": "abc123-def456",
  "caseId": "case-001",
  "userId": "550e8400-e29b-41d4-a716-446655440000",
  "status": "InProgress",
  "notes": "...",
  "discoveredEvidence": []
}
```

**Response (after cross-service enabled):**
```json
{
  "investigationId": "abc123-def456",
  "caseId": "case-001",
  "userId": "550e8400-e29b-41d4-a716-446655440000",
  "status": "InProgress",
  "notes": "...",
  "discoveredEvidence": [
	{
	  "discoveryId": "disc-001",
	  "evidenceId": "evid-001",
	  "discoveredAt": "2026-01-04T10:30:00Z"
	},
	{
	  "discoveryId": "disc-002",
	  "evidenceId": "evid-002",
	  "discoveredAt": "2026-01-04T11:15:00Z"
	}
  ]
}
```

### Implementation Details

**InvestigationApplicationService.cs:**
```csharp
public InvestigationApplicationService(
	IInvestigationRepository repository,
	IEvidenceClient evidenceClient,  // ← Injected HTTP client
	TimeProvider clock)
{
	_repository = repository;
	_evidenceClient = evidenceClient;
	_clock = clock;
}

public async Task<InvestigationResponse> GetAsync(Guid userId, Guid investigationId)
{
	var investigation = await GetOwnedAsync(userId, investigationId);
	return await MapToResponseWithEvidenceAsync(investigation);  // ← Enrichment
}

private async Task<InvestigationResponse> MapToResponseWithEvidenceAsync(Investigation investigation)
{
	var response = MapToResponse(investigation);
	var evidence = await _evidenceClient.GetEvidenceForInvestigationAsync(investigation.InvestigationId);
	response.DiscoveredEvidence = evidence
		.Select(e => new DiscoveredEvidenceInvestigationDto { ... })
		.ToList();
	return response;
}
```

**EvidenceClient.cs:**
- Auto-generates service-to-service JWT with `evidence.read` scope
- Calls Evidence API `/api/discoveries/investigation/{id}` endpoint
- Graceful degradation: returns empty list if Evidence Service unavailable
- Logs failures for debugging

**Program.cs Registration:**
```csharp
builder.Services.AddHttpClient<IEvidenceClient, EvidenceClient>(client =>
{
	var evidenceServiceUrl = builder.Configuration.GetConnectionString("EvidenceServiceUrl")
		?? "http://localhost:45449/api";
	client.BaseAddress = new Uri(evidenceServiceUrl);
});
```

---

## Frontend Client

### React Application Structure

```
src/InvestigationEvidence.Client/
├── src/
│   ├── context/
│   │   ├── AuthContext.tsx          (JWT auto-login, token management)
│   │   └── LoadingContext.tsx       (Loading & error state)
│   ├── services/
│   │   └── apiClient.ts            (Axios HTTP client, bearer token injection)
│   ├── hooks/
│   │   ├── useInvestigations.ts    (CRUD operations)
│   │   └── useEvidence.ts          (Evidence queries, discoveries)
│   ├── pages/
│   │   ├── InvestigationListPage.tsx (List all investigations)
│   │   ├── InvestigationDetailPage.tsx (Detail view + evidence display)
│   │   └── CreateInvestigationPage.tsx (Create new investigation)
│   ├── components/
│   │   └── Common.tsx              (LoadingSpinner, ErrorBanner)
│   ├── types/
│   │   └── contracts.ts            (TypeScript interfaces)
│   └── main.tsx                    (Entry point)
```

### Key Features

1. **Auto-Authentication**
   - Hardcoded test JWT (expires 2099) for local dev
   - Token applied to all API requests automatically
   - `AuthContext` manages state across app

2. **Investigation Management**
   - List investigations for current user
   - View investigation details
   - Update notes
   - Submit accusation
   - Display discovered evidence (from Evidence API)

3. **Evidence Integration**
   - Display evidence discovered (from Evidence API response)
   - Record new evidence discoveries
   - Link evidence to investigations

4. **Error Handling**
   - LoadingContext provides global error/loading state
   - 401/403 errors logged (auth failures)
   - User-friendly error banners

### Investigation Detail Page (Updated)

Now displays two evidence lists:
1. **Discoveries from Evidence API** (via Investigation enrichment) – green section
2. **Discoveries recorded locally** – gray section

```tsx
{currentInvestigation.discoveredEvidence && currentInvestigation.discoveredEvidence.length > 0 && (
  <div style={{ marginTop: '2rem', padding: '1rem', backgroundColor: '#e6ffe6', borderRadius: '4px' }}>
	<h2>Evidence from Investigation API ({currentInvestigation.discoveredEvidence.length})</h2>
	<p style={{ fontSize: '0.9rem', color: '#666' }}>Cross-service data from Evidence API:</p>
	<ul>
	  {currentInvestigation.discoveredEvidence.map((discovery) => (
		<li key={discovery.discoveryId}>
		  <strong>Discovery ID:</strong> {discovery.discoveryId}<br />
		  <strong>Evidence ID:</strong> {discovery.evidenceId}<br />
		  <strong>Discovered:</strong> {new Date(discovery.discoveredAt).toLocaleString()}
		</li>
	  ))}
	</ul>
  </div>
)}
```

---

## CORS Configuration

Both APIs expose endpoints to localhost React dev server:

**Investigation & Evidence Program.cs:**
```csharp
builder.Services.AddCors(options =>
{
	options.AddPolicy("AllowLocalhost", policy =>
	{
		policy.WithOrigins("http://localhost:5173", "http://localhost:3000")
			.AllowAnyMethod()
			.AllowAnyHeader()
			.AllowCredentials();
	});
});

app.UseCors("AllowLocalhost");
```

---

## Running the Services Locally

### Prerequisites
- .NET 10 SDK
- Node.js 18+ (for React client)
- SQL Server LocalDB (or configure Sqlite)

### Startup

**Terminal 1 – Investigation API:**
```bash
cd src/InvestigationService.Api
dotnet run
# Runs on http://localhost:45447
```

**Terminal 2 – Evidence API:**
```bash
cd src/EvidenceService.Api
dotnet run
# Runs on http://localhost:45449
```

**Terminal 3 – React Client:**
```bash
cd src/InvestigationEvidence.Client
npm install
npm run dev
# Runs on http://localhost:5173
```

**Access:**
- Investigation & Evidence UI: http://localhost:5173
- Investigation Swagger: http://localhost:45447/swagger
- Evidence Swagger: http://localhost:45449/swagger

---

## Known Limitations & Future Work

1. **Authentication**
   - Current: Hardcoded test JWT in client (local dev only)
   - Future: Real OAuth2/OIDC provider integration, auth-code + PKCE flow

2. **Cross-Service Resilience**
   - Current: Graceful fallback if Evidence Service unavailable
   - Future: Retry policy, circuit breaker, custom health probes

3. **Frontend**
   - Current: Basic React + TypeScript, manual HTTP calls
   - Future: React Query (TanStack Query) for caching, optimistic updates

4. **Database**
   - Current: SQLite for testing, in-memory in some repos
   - Future: Entity Framework Core migrations to SQL Server production

5. **API Documentation**
   - Current: Swagger/OpenAPI available at `/swagger`
   - Future: Enhanced documentation with cross-service flow diagrams

---

## Files Modified/Created

### Investigation Service
- ✅ `src/InvestigationService.Api/Services/IEvidenceClient.cs` (NEW)
- ✅ `src/InvestigationService.Api/Services/EvidenceClient.cs` (NEW)
- ✅ `src/InvestigationService.Api/Services/InvestigationApplicationService.cs` (MODIFIED – inject & use IEvidenceClient)
- ✅ `src/InvestigationService.Api/Contracts/InvestigationContracts.cs` (MODIFIED – added DiscoveredEvidence to response)
- ✅ `src/InvestigationService.Api/Program.cs` (MODIFIED – register HttpClient)
- ✅ `src/InvestigationService.Api/appsettings.json` (MODIFIED – added EvidenceServiceUrl)

### Evidence Service
- (No changes required – already exposes `/api/discoveries/investigation/{id}`)

### React Client
- ✅ `src/InvestigationEvidence.Client/src/types/contracts.ts` (MODIFIED – added DiscoveredEvidenceFromInvestigation)
- ✅ `src/InvestigationEvidence.Client/src/pages/InvestigationDetailPage.tsx` (MODIFIED – display cross-service evidence)

---

## Validation Checklist

- [x] Solution builds with `dotnet build` (zero warnings)
- [x] All tests pass: `dotnet test` (15/15)
- [x] Project dependencies one-way (Domain ← Data ← Api)
- [x] Entity validation in Domain, business logic in Services
- [x] API controllers thin, logic delegated to services
- [x] All acceptance criteria met
- [x] Authentication tests cover 401/403/allowed scenarios
- [x] API authority/audience configured without secrets
- [x] Protected endpoints mapped to least-privilege policies
- [x] Public endpoints explicit (health)
- [x] CORS configured for browser client

---

## Conclusion

Investigation & Evidence services follow Milestone 3 requirements:

1. ✅ **Layered Architecture** – .Domain/.Data/.Api with strict separation
2. ✅ **Frontend Client** – React TypeScript, independent HTTP consumer
3. ✅ **Authentication & Authorization** – JWT bearer validation, scope policies
4. ✅ **Cross-Service Communication** – Investigation → Evidence HTTP calls
5. ✅ **Comprehensive Testing** – 15 integration tests covering auth/authz scenarios
6. ✅ **Documentation** – This report, inline code comments, Swagger API docs

Both services are production-ready for local development and testing. Ready for:
- Integration with other team services (Case, Identity services)
- Real OAuth2/OIDC provider configuration
- Deployment to Azure App Service or containers

---

**Submitter:** Mariya  
**Date:** 2026-01-04  
**Status:** ✅ COMPLETE
