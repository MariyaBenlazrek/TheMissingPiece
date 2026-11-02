# Milestone 3: Layered Service Development

Scope of this branch: **Identity** and **Case** services (Luca), a shared React client, six repository agents and a testing skill.
Mariya's (Investigation, Evidence) and Chris's (Interview, Progress) services follow the same pattern.

## 1. Layered architecture

```
MissingPiece.Client (React) --HTTP/JSON--> {Case,Identity}Service.Api -> .Data -> .Domain
```

| Layer | Contents | Rules |
|---|---|---|
| `*.Domain` | Entities, enums, `DomainException`, pure rules (`AccusationEvaluator`, `EmailRules`) | No package references at all |
| `*.Data` | `DbContext`, Fluent configurations, repositories, EF migrations (SQLite) | References Domain only |
| `*.Api` | Thin controllers, request/response DTOs, application services, JWT auth | Controllers never return entities; domain rule violations become 400 |
| `MissingPiece.Client` | React + TypeScript (Vite), `oidc-client-ts` | Talks to the APIs over HTTP only |

Why React: the detective UI is screen-heavy and the client must stay isolated from backend assemblies; HTTP/JSON is the only contract.
Ports: Identity 5001, Case 5002, client 5173.

Design notes
- Case content is shared; the hidden `Solution` is stored but never mapped to any response DTO.
- Players see only published cases; `cases.write` holders also see drafts. A case cannot be published without a suspect and a location (domain rule).
- The Identity service stores profiles keyed by the token `sub`. Passwords and sign-in belong to the OIDC provider, so the API never handles them. Profiles are always created as `Player`; the client cannot choose a role.

## 2. Authentication & authorization

Roles in the chosen flow
- Client: the React SPA (public client, no secret). Resource owner: the player. Authorization server: any OIDC provider (Keycloak/Entra/Auth0). Resource servers: Case and Identity APIs.
- Flow: authorization code + PKCE; the SPA sends the access token as `Authorization: Bearer`.

Token validation (`AddJwtBearer`, configuration only, no secrets in source)
| Setting | Source |
|---|---|
| `Auth:Authority` | appsettings / environment (issuer + signing keys via discovery) |
| `Auth:Audience` | `case-service` / `identity-service` |
| Validated | signature, issuer, audience, lifetime (framework handler, no hand-rolled checks) |

`UseAuthentication()` runs before `UseAuthorization()`. The current user is `sub` from the validated token.

Endpoint to policy map
| Service | Endpoint | Policy |
|---|---|---|
| Both | `GET /api/health` | public (`[AllowAnonymous]`) |
| Case | `GET /api/cases`, `GET /api/cases/{id}` | `cases.read` |
| Case | `POST /api/cases`, `/{id}/suspects`, `/{id}/locations`, `/{id}/publish`, `/{id}/unpublish` | `cases.write` |
| Identity | `GET /api/users/me` | `identity.read` |
| Identity | `PUT /api/users/me`, `PUT /api/users/me/preferences` | `identity.write` |
| Identity | `GET /api/users/{userId}` | `identity.read`; own id, or `identity.admin` for others (else 403) |

## 3. Tests

`dotnet test FinalProject.slnx`: 61 passing (22 unit, 27 integration for the new services, plus the 12 existing).
Integration tests (`WebApplicationFactory`, throwaway SQLite file, test-only signing key) cover: no token 401; garbage, expired, wrong-issuer, wrong-audience and wrong-signature tokens 401; missing scope 403; read scope cannot write and write scope cannot read; allowed scope 2xx; public health without a token; a user reading another user's profile 403.

## 4. Work division and work items

| Owner | Slice |
|---|---|
| Luca | Identity Service, Case Service, shared client shell (login, cases, profile) |
| Mariya | Investigation, Evidence |
| Chris | Interview, Progress |

Work items (Azure DevOps, commits reference `AB#<id>`): each feature has the 6 tasks Domain, Data, DTO/App service, Endpoints/OpenAPI, Client screens, Tests. See `Docs/WorkItems.md`.

## 5. Agents and human gates

Agents in `.github/agents/`: `domain-dev`, `data-persistence`, `api-service`, `frontend-dev`, `testing`, `code-review` (read-only); skills `r-piv` and `testing`.

Where the work needed manual correction (honest log)
- EF Core inserted children added to a tracked `Case` as updates because their ids are client-generated; fixed with `ValueGeneratedNever()`. Caught by an integration test, not by review.
- The generated client first failed `tsc` (`erasableSyntaxOnly` rejects constructor parameter properties).

Not yet done: Azure DevOps board, peer approval on the PR, Code Review agent report and the human gate sign-off log. Fill these in during PR review; the reflection on gate effectiveness needs the team's actual experience.
