# Milestone 3: Backend Services & React Client - Implementation Summary

## Overview

Milestone 3 completes the Investigation Service (Service 3) and Evidence & Clue Service (Service 5) with full API coverage, authentication/authorization, comprehensive tests, and a standalone React/Vite TypeScript client.

## Backend Services Completion

### Investigation Service

**Status**: ✅ Complete

**Components**:
- **Domain** (`InvestigationService.Domain`): Investigation aggregate with status tracking, accusation validation, and concurrency control
- **Data** (`InvestigationService.Data`): EF Core persistence with SQL Server (production), SQLite (testing), migrations, and repository pattern
- **API** (`InvestigationService.Api`): ASP.NET Core Web API with JWT bearer auth, scope policies, exception handling, and ProblemDetails

**Key Features**:
- Investigation lifecycle: NotStarted → InProgress → Complete
- Accusation submission with duplicate prevention and timestamp tracking
- User ownership enforced via JWT `sub` claim
- Scope-based authorization: `investigations.read` and `investigations.write`
- Concurrency conflict detection via EF Core version tokens

**Endpoints**:
- `GET /api/investigations/:investigationId` - Get single investigation (read scope)
- `GET /api/investigations/mine` - List user's investigations (read scope)
- `POST /api/investigations` - Create investigation (write scope)
- `PATCH /api/investigations/:investigationId` - Update notes/status (write scope)
- `POST /api/investigations/:investigationId/accusations` - Submit accusation (write scope)
- `GET /health` - Public health check

**Tests**:
- 13 unit tests (domain and repository)
- 7 integration tests (authentication, authorization, ownership, accusation workflow)
- All passing ✅

### Evidence & Clue Service

**Status**: ✅ Complete

**Components**:
- **Domain** (`EvidenceService.Domain`): Evidence, Clue, DiscoveredEvidence (identifier-only), and DiscoveryRequirement entities
- **Data** (`EvidenceService.Data`): EF Core persistence with SQL Server (production), SQLite (testing), migrations, and repositories
- **API** (`EvidenceService.Api`): ASP.NET Core Web API with JWT bearer auth, scope policies, exception handling, and ProblemDetails

**Key Features**:
- Evidence metadata management (name, description, location, importance)
- Clue metadata with optional evidence unlock requirements
- DiscoveredEvidence tracking investigation-scoped evidence discoveries with timestamps
- DiscoveryRequirement enforcing evidence unlock logic
- Unique constraints on Discovery (investigation + evidence per pair) and Requirements
- Duplicate discovery prevention

**Endpoints**:
- `GET /api/evidence/:evidenceId` - Get single evidence (read scope)
- `GET /api/evidence?caseId=...` - List evidence by case (read scope)
- `POST /api/evidence` - Create evidence (write scope)
- `GET /api/clues/:clueId` - Get single clue (read scope)
- `GET /api/clues?caseId=...` - List clues by case (read scope)
- `POST /api/clues` - Create clue (write scope)
- `GET /api/discoveries/investigation/:investigationId` - List discoveries for investigation (read scope)
- `POST /api/discoveries` - Record evidence discovery (write scope)
- `GET /health` - Public health check

**Tests**:
- 7 unit/repository tests (domain invariants, discovery constraints, duplicate prevention)
- 8 integration tests (authentication, authorization, CRUD, discovery workflow, duplicates)
- All passing ✅

### Authentication & Authorization

**JWT Configuration**:
- `MapInboundClaims: false` → claims are NOT mapped to mapped claim types
- `ClockSkew: TimeSpan.Zero` → strict token expiry validation
- Configured issuer, audience, and signing key validation
- NameClaimType: `JwtRegisteredClaimNames.Sub` → user ID derived from `sub` claim
- Bearer scheme in Swagger/OpenAPI

**Scope Policies**:
- `investigations.read` / `investigations.write` → Investigation Service
- `evidence.read` / `evidence.write` → Evidence Service
- Custom `RequireScope()` assertion to check `scope` and `scp` claims
- Fallback policy requires authenticated user

**Identity Flow**:
- Controllers derive user ID from `HttpContext.User.FindFirst("sub")` claim
- Controllers NEVER accept user ID from request body
- Application services enforce ownership (Investigation) and scope validation
- No cross-service project references; identifier-only relationships

### Data Persistence

**EF Core Setup**:
- Fluent API mapping in dedicated configuration classes
- ValueGeneratedNever on ID properties (Guid.NewGuid() in domain)
- Required fields, max length constraints, indexes
- Concurrency tokens (Investigation.Version)
- Unique constraints (Investigation: UserId+CaseId; Evidence/Clue: CaseId+Name; Discovery: InvestigationId+EvidenceId; Requirement: EvidenceId+RequiredEvidenceId)

**Migrations**:
- `InitialInvestigation` migration for Investigation schema
- `InitialEvidence` migration for Evidence/Clue/Discovery/Requirement schema
- Clean, generated migrations with proper model snapshots

**Repository Pattern**:
- Abstracted via interfaces (IInvestigationRepository, IEvidenceRepository, IClueRepository, IDiscoveredEvidenceRepository, IDiscoveryRequirementRepository)
- Registered as scoped services in DI
- No-tracking reads; tracked updates; duplicate detection via exception translation

### Exception Handling

**Centralized ProblemDetails Handler**:
- `ApiExceptionHandler` and `EvidenceApiExceptionHandler` implement `IExceptionHandler`
- Maps domain exceptions to HTTP status codes:
  - `ArgumentException` → 400 Bad Request
  - `KeyNotFoundException` → 404 Not Found
  - `DuplicateDiscoveryException`, `NotInProgressException`, `AlreadyAccusedException` → 409 Conflict
  - `UnauthorizedAccessException`, `CaseNotFoundException` → 400-403 (context-dependent)
  - All others → 500 Internal Server Error
- Responses include Title (exception type name) and Detail (exception message)

### OpenAPI/Swagger

**Integration**:
- Swashbuckle 10.0.1 with Microsoft.OpenApi 2.x (not older 1.x namespace)
- Correct namespace: `Microsoft.OpenApi.OpenApiSecurityScheme`, `ParameterLocation`, `SecuritySchemeType`
- Bearer JWT scheme definition in Swagger UI
- ProducesResponseType metadata on controller endpoints
- Development-only Swagger UI with `.AllowAnonymous()` for schema endpoint

## React Client

**Status**: ✅ Complete

**Technology Stack**:
- React 19 (beta)
- TypeScript 5.2
- Vite 5.0
- React Router 6
- Axios HTTP client
- No E2E tests (scope limited to client structure)

**File Structure**:
```
src/InvestigationEvidence.Client/
├── src/
│   ├── services/apiClient.ts      # Axios wrapper + client instances
│   ├── types/contracts.ts         # TypeScript interfaces for API contracts
│   ├── context/
│   │   ├── AuthContext.tsx        # JWT token management
│   │   └── LoadingContext.tsx     # Shared loading/error state
│   ├── hooks/
│   │   ├── useInvestigations.ts   # Investigation API hooks
│   │   └── useEvidence.ts         # Evidence API hooks
│   ├── components/
│   │   └── Common.tsx             # LoadingSpinner, ErrorBanner
│   ├── pages/
│   │   ├── LoginPage.tsx          # JWT token input
│   │   ├── InvestigationListPage.tsx
│   │   ├── InvestigationDetailPage.tsx
│   │   └── CreateInvestigationPage.tsx
│   ├── App.tsx                    # Router + protected routes
│   ├── main.tsx                   # React DOM entry point
│   └── index.css                  # Basic styling
├── vite.config.ts
├── tsconfig.json
├── package.json
├── README.md
└── .gitignore
```

**Features**:
- Login page accepts JWT token (from development/test token generators)
- Protected routes require authentication
- Investigation list, detail (with notes/status updates), and create pages
- Evidence discovery recording within investigation detail
- Accusation submission with duplicate prevention feedback
- Context-based state management (Auth + Loading/Error)
- Custom hooks for Investigation and Evidence API calls
- Error banner and loading spinner shared components
- localStorage persistence of auth token
- API client configured from environment variables (VITE_INVESTIGATION_API_URL, VITE_EVIDENCE_API_URL)

## Test Coverage Summary

| Project | Tests | Passed | Failed |
|---------|-------|--------|--------|
| InvestigationService.UnitTests | 13 | 13 | 0 |
| InvestigationService.IntegrationTests | 7 | 7 | 0 |
| EvidenceService.UnitTests | 7 | 7 | 0 |
| EvidenceService.IntegrationTests | 8 | 8 | 0 |
| **Total** | **35** | **35** | **0** |

### Test Categories

**Unit Tests**:
- Domain: Creation, validation, invariants, metadata trimming
- Repository: SQLite-backed persistence, unique constraints, duplicate prevention

**Integration Tests**:
- Authentication: Missing token, malformed token, expired token rejection
- Authorization: Scope validation, policy enforcement
- Ownership: User isolation on read/write operations
- Workflow: Create, update, submit accusation, record discovery
- Error handling: 404, 409 conflict responses

## Architecture Notes

### Layering Rules

**Investigation Service**:
```
Controllers (HTTP only)
  ↓ (depends on)
ApplicationService (validation, orchestration, ID/timestamp generation)
  ↓ (depends on)
Domain (Investigation aggregate, exceptions)
Data (Repository, DbContext)
```

- Controllers derive user from JWT, call ApplicationService
- ApplicationService enforces ownership, calls Repository
- Repository handles storage, translates exceptions
- Domain entities pure, no external dependencies

**Evidence Service**:
```
Controllers (HTTP only)
  ↓ (depends on)
ApplicationService (validation, orchestration)
  ↓ (depends on)
Domain (Evidence, Clue, DiscoveredEvidence, DiscoveryRequirement)
Data (Repositories, DbContext)
```

- Identifier-only relationships to Investigation (no backref)
- Discovery records timestamp and investigation scope
- Requirement entities support future unlock logic

### Dependency Direction

- No circular dependencies
- No cross-service project references (API-to-API only via HTTP)
- Data layer never references other services
- Domain layer has zero external dependencies

### Testing Strategy

**Unit Tests**:
- Domain invariant validation
- Repository constraints (unique, duplicate prevention)
- SQLite in-memory shared connection for determinism

**Integration Tests**:
- WebApplicationFactory with SQLite replacement
- Locally signed HMAC JWT tokens with configurable scopes
- Test environment configuration
- Full HTTP request/response cycles
- Exception-to-HTTP mapping validation

## Deployment Considerations

### Production Configuration

**Investigation Service**:
```
Jwt:
  Authority: <OAuth provider issuer>
  Issuer: <issuer URL>
  Audience: <audience claim value>
  SigningKey: <base64-encoded key OR null if using Authority>
```

**Evidence Service**:
```
Jwt:
  Authority: <OAuth provider issuer>
  Issuer: <issuer URL>
  Audience: <audience claim value>
  SigningKey: <base64-encoded key OR null if using Authority>
ConnectionStrings:
  DefaultConnection: <SQL Server connection string>
```

**React Client**:
```
VITE_INVESTIGATION_API_URL=https://api.example.com/investigation
VITE_EVIDENCE_API_URL=https://api.example.com/evidence
```

### Database Migrations

Run migrations on startup (Development environment):
```csharp
app.MapWhen(ctx => app.Environment.IsDevelopment(), app =>
{
	using var scope = app.Services.CreateScope();
	var context = scope.ServiceProvider.GetRequiredService<DbContext>();
	context.Database.Migrate();
});
```

Production builds assume pre-migrated SQL Server.

## Known Limitations & Future Work

1. **Discovery Requirements**: Clue unlock logic not yet exposed via API; structure prepared for future implementation
2. **CORS**: Not configured; each service runs on different port locally; production CORS policy needed
3. **Rate Limiting**: No rate limiting; consider implementing per-scope in production
4. **Logging**: Basic Microsoft.Extensions.Logging; consider structured logging (Serilog) for production
5. **Client Error Handling**: Basic error display; consider toast notifications or more granular error recovery
6. **TypeScript Strict Mode**: All features enabled; linter configured but not enforced in CI/CD
7. **Package Vulnerabilities**: NU1903 warning on Microsoft.OpenApi 2.3.0 and SQLitePCLRaw 2.1.10; dependency governance needed

## Build & Test Commands

```bash
# Build entire solution
dotnet build

# Run all tests
dotnet test

# Run Investigation Service tests only
dotnet test tests/InvestigationService.UnitTests tests/InvestigationService.IntegrationTests

# Run Evidence Service tests only
dotnet test tests/EvidenceService.UnitTests tests/EvidenceService.IntegrationTests

# Build React client
cd src/InvestigationEvidence.Client
npm install
npm run build

# Start React client development server
npm run dev

# Start Investigation API (port 5000)
dotnet run --project src/InvestigationService.Api/InvestigationService.Api.csproj

# Start Evidence API (port 5001)
dotnet run --project src/EvidenceService.Api/EvidenceService.Api.csproj
```

## Files Modified/Created

### Backend

**New Projects**:
- src/InvestigationService.Api/
- src/EvidenceService.Api/
- src/EvidenceService.Data/ (Repositories + DiscoveryRequirement entity + migrations)
- tests/EvidenceService.UnitTests/
- tests/EvidenceService.IntegrationTests/

**Modified**:
- src/InvestigationService.Data/ (Cleaned migration, fixed DbContext)
- src/InvestigationService.Api/Program.cs (Swashbuckle 10.0.1, JWT config)
- FinalProject.slnx (Added EvidenceService.Api, test projects)

### Frontend

**New Client**:
- src/InvestigationEvidence.Client/ (Complete React + TypeScript + Vite project)

## Git Status

- Branch: `milestone3-mariya`
- No commits made (per task requirement)
- Ready for review/approval before push to origin
