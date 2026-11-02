# Work items (Luca)

## Feature: Identity profiles (Assigned: Luca)
**Story:** As a player I can keep a profile so my investigations are tied to me.
**Acceptance:** PUT /api/users/me creates (201) then updates (200); invalid or duplicate email is 400; GET /api/users/{id} returns 403 for another user's id; all auth tests pass; profile screen validates and shows API errors.
Tasks: 1 Domain (`UserProfile`, `EmailRules`) · 2 Data (context, migration, repository) · 3 DTOs + `UserAppService` · 4 `UsersController` + OpenAPI · 5 Client profile screen · 6 Unit + integration tests

## Feature: Browse published cases (Assigned: Luca)
**Story:** As a player I can list and open published cases; as a case creator I can author and publish them.
**Acceptance:** Players never see drafts or the solution; publishing needs a suspect and a location; `cases.read`/`cases.write` enforced; case list and detail screens work.
Tasks: 1 Domain (`Case`, `Suspect`, `Location`, `AccusationEvaluator`) · 2 Data (context, migration, repository) · 3 DTOs + `CaseAppService` · 4 `CasesController` + OpenAPI · 5 Client case screens · 6 Unit + integration tests
