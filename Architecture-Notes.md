# Architecture Notes - Milestone 1

## Service boundaries

We split the platform into six services around business capability, matching
the distinction the course asks us to demonstrate:

- **IdentityService** - who a user is.
- **CaseService** - the shared, fictional mystery content (one Case exists once,
  many players investigate it).
- **InvestigationService** - a single player's personal progress through a case.
  This is separate from CaseService specifically because case content is shared
  but investigation state is per-player.
- **EvidenceService** - the evidence items that exist for a case (shared content,
  same reasoning as CaseService).
- **InterviewService** - suspect interview sessions. Kept separate so the eventual
  Botpress integration is isolated to one service rather than spread everywhere.
- **ProgressService** - owns no data of its own; it's a pure computation service
  that combines InvestigationService + EvidenceService data into a completion
  percentage. This demonstrates that not every service needs its own database.

This gives us 6 services

## Why REST for these interactions

We used REST wherever one service needs an immediate answer before it can proceed:

- InvestigationService needs to know a Case exists **before** it lets a player
  start investigating it - a direct GET call fits naturally.
- InvestigationService needs to know an Evidence item exists **before** recording
  a discovery.
- InterviewService needs to know an Investigation exists **before** starting a
  session tied to it.
- ProgressService needs live data from two other services to compute a number
  right now, on request.



## Separation of business logic and data access

Every service follows the same layering:
- **Controllers** - HTTP in/out only, no business rules
- **Services** - business logic, including the HTTP "client" classes that call
  other services (e.g. `CaseClient`, `EvidenceClient`)
- **Repositories** - data access, currently in-memory, behind an interface so a
  real database can be swapped in without touching business logic

## Cross-service dependency graph

```
InvestigationService --> CaseService        (validate CaseId)
InvestigationService --> EvidenceService    (validate EvidenceId)
InterviewService     --> InvestigationService (validate InvestigationId)
ProgressService       --> InvestigationService (read investigation + discoveries)
ProgressService       --> EvidenceService     (read total evidence for the case)
```

IdentityService currently has no outgoing or incoming dependencies from other
services - it can run completely on its own, which is useful for demonstrating
independence.

## Risks / trade-offs

- **Synchronous coupling**: if CaseService is down, InvestigationService cannot
  start new investigations. In Milestone 2, EvidenceDiscovered / InterviewCompleted
  style events could reduce some of this - e.g. ProgressService could subscribe to
  events instead of pulling data on every request.
- **In-memory storage**: all data resets when a service restarts. Acceptable for
  Milestone 1; will need real databases (likely one per service, per the course's
  service-isolation goal) by Milestone 3-4.
- **No auth yet**: any caller can currently claim to be any UserId. This is
  explicitly out of scope until Milestone 3, but is worth calling out as a known
  gap in this milestone's demo.
- **Botpress not yet integrated**: InterviewService currently just records session
  start/end without any conversational logic, to keep Milestone 1 focused on
  service boundaries rather than the game content itself.
