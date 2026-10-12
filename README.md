# Milestone 1: SOA Foundation - AI Mystery Investigation Platform

Six independently runnable services (2 per teammate once roles are assigned):

| Service | Port | Owns |
|---|---|---|
| IdentityService | 5001 | User accounts |
| CaseService | 5002 | Cases, suspects, locations (shared content) |
| InvestigationService | 5003 | A player's personal progress through a case |
| EvidenceService | 5004 | Evidence items |
| InterviewService | 5005 | Interview sessions (Botpress comes in a later milestone) |
| ProgressService | 5006 | Computed completion % for an investigation |

## Requirements

- .NET 8 SDK installed (`dotnet --version` should print 8.x)

## How to run

Each service needs its **own terminal window**. Start them in roughly this order so
dependent calls succeed:

```bash
cd CaseService && dotnet run          # Terminal 1 - port 5002
cd EvidenceService && dotnet run      # Terminal 2 - port 5004
cd IdentityService && dotnet run      # Terminal 3 - port 5001
cd InvestigationService && dotnet run # Terminal 4 - port 5003 (calls Case + Evidence)
cd InterviewService && dotnet run     # Terminal 5 - port 5005 (calls Investigation)
cd ProgressService && dotnet run      # Terminal 6 - port 5006 (calls Investigation + Evidence)
```

Each service exposes Swagger at `http://localhost:<port>/swagger` for manual testing.

## Demonstrating independence

- Stop InterviewService - CaseService, EvidenceService, IdentityService, and
  InvestigationService all keep working fine. This proves they don't depend on it.
- Stop CaseService, then try `POST /api/investigations` with a new `CaseId` on
  InvestigationService - it will fail because it can no longer validate the case.
  Restart CaseService and try again - it succeeds. This proves the REST dependency
  is real, not just decorative.

## Example end-to-end demo flow

1. `GET http://localhost:5002/api/cases/1` - confirm "The Blackwood Murder" exists
2. `POST http://localhost:5003/api/investigations` with `{ "userId": 1, "caseId": 1 }`
   - InvestigationService calls CaseService in the background to validate CaseId 1
3. `POST http://localhost:5003/api/investigations/1/evidence/1` - records evidence discovery
   - InvestigationService calls EvidenceService in the background to validate Evidence 1
4. `GET http://localhost:5006/api/progress/1` - ProgressService calls both
   InvestigationService and EvidenceService and returns a computed completion percentage

## REST contracts (Milestone 1 scope)

**IdentityService** - `GET /api/users`, `GET /api/users/{id}`, `POST /api/users`

**CaseService** - `GET /api/cases`, `GET /api/cases/{id}`, `GET /api/cases/{id}/suspects`,
`GET /api/cases/{id}/locations`, `POST /api/cases`

**EvidenceService** - `GET /api/evidence?caseId=`, `GET /api/evidence/{id}`, `POST /api/evidence`

**InvestigationService** - `GET /api/investigations/{id}`, `POST /api/investigations`,
`GET /api/investigations/{id}/evidence`, `POST /api/investigations/{id}/evidence/{evidenceId}`

**InterviewService** - `GET /api/interviews/{id}`, `POST /api/interviews`

**ProgressService** - `GET /api/progress/{investigationId}`



## Project layout (per service)

```
Controllers/   -> HTTP endpoints (the REST contract)
Services/      -> business logic + HTTP clients that call other services
Repositories/  -> data access (in-memory for this milestone)
Models/        -> data shapes / DTOs, including each service's own copy of
                  contracts it expects back from services it calls
```
