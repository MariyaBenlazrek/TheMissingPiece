# Milestone 3: Layered services working together

## Architecture

The Missing Piece is six resource servers and one React client. A case is shared content. An investigation belongs to one player. Evidence definitions live with the case, and the discoveries belong to that player's investigation. Interviews and the scorecard follow the same split: the conversation and the score are per player, the suspect list is part of the case.

```
MissingPiece.Client -- HTTP/JSON --> Api --> Data --> Domain
```

| Layer | What it holds | What it must not do |
|---|---|---|
| `*.Domain` | Entities, enums, invariants | Reference EF Core, ASP.NET Core, or an outer project |
| `*.Data` | DbContext, Fluent maps, repositories, SQLite migrations | Reference Api or the client |
| `*.Api` | Controllers, DTOs, application services, JWT policies | Return domain entities or read the user id from the body |
| `MissingPiece.Client` | React screens | Reference a backend assembly or open the database |

React is the client because the screens are a browser flow and the course requires the UI to stay on the HTTP contract. The app uses authorization code with PKCE (`oidc-client-ts`). Tokens stay in memory. There is no client secret in the repository.

The dev server proxies each `/api` prefix to the service port: Identity 5001, Case 5002, Investigation 5003, Evidence 5004, Interview 5005, Progress 5006.

## Who owned which slice

| Person | Services and screens |
|---|---|
| Luca | Identity, Case, and the client shell (sign-in, cases, profile) |
| Mariya | Investigation, Evidence, and the auth-matrix tests for those two APIs |
| Chris | Interview, Progress, and the six-service test |

The client now continues past Luca's shell: from a published case the player starts an investigation, sees found and locked evidence, interviews a suspect, and reads the scorecard. Those screens still call only the public HTTP endpoints.

## How the services call each other

REST is used where the caller needs an answer before it can continue. The call forwards the player's bearer token, so the next service applies the same scopes and the same `sub`.

| Caller | Call | Why it waits |
|---|---|---|
| Investigation | `GET /api/cases/{id}` | An investigation can start only when Case says the case is visible |
| Investigation | `GET /api/discoveries/investigation/{id}` | The investigation response lists what Evidence has recorded |
| Interview | `GET /api/investigations/{id}` | An interview starts only for an investigation the caller owns |
| Progress | Investigation, Case, Evidence, Interview | A scorecard read replaces stored zeros with live counts |

Interview uses `ScriptedBotpressClient` when `Botpress:WebhookId` is empty. The scripted suspect reply is "I was at home." The .NET service still stores the messages. Botpress is not the source of truth for the investigation.

An event broker is not part of this milestone. The calls above are the integration.

## Authentication and authorization

Roles in the flow: the React app is the public client, the player is the resource owner, any OIDC provider (local Keycloak at `https://localhost:8443/realms/missingpiece`) is the authorization server, and the six APIs are resource servers.

| Setting | Value |
|---|---|
| `Auth:Authority` | Issuer, from configuration. Signing keys come from discovery |
| `Auth:Audience` | `missingpiece-api` |
| Checked by the JWT bearer handler | Signature, issuer, audience, expiry |
| Current user | `sub` on the validated token |

`UseAuthentication()` runs before `UseAuthorization()`. No production signing key is committed. Tests mint tokens with a test-only HMAC key and clear the authority so they do not call the identity provider.

| Service | Public | Read policy | Write policy | Extra |
|---|---|---|---|---|
| Identity | `GET /api/health` | `identity.read` on GET profile | `identity.write` on PUT profile | `identity.admin` to read another player |
| Case | `GET /api/health` | `cases.read` on list and get | `cases.write` on create, suspects, locations, publish | |
| Investigation | `GET /api/health` | `investigations.read` | `investigations.write` on create, patch, accusation | Another player's id is 404 |
| Evidence | `GET /api/health` | `evidence.read` | `evidence.write` on create and record discovery | |
| Interview | `GET /api/health` | `interviews.read` | `interviews.write` on start, message, complete | Another subject is 403 |
| Progress | `GET /api/health` | `progress.read` | `progress.write` on counts and accusation | `progress.admin` to create; admin may read another scorecard |

## Tests

Each service keeps its own unit tests and a `WebApplicationFactory` integration suite. Identity, Case, Interview, and Progress already rejected a missing token, a bad token (garbage, expired, wrong issuer, wrong audience, wrong signature), a token without the required scope, and a scope used on the wrong verb. Investigation and Evidence now do the same, and the Evidence host checks lifetime again.

`tests/Platform.IntegrationTests` boots all six hosts with one issuer and one test key. The player's token creates a profile, fails to investigate an unknown case, publishes a case, starts the investigation, records evidence and a clue, and reads that discovery back from Investigation. It then interviews the suspect, completes the session, and reads a scorecard whose evidence, interview, and clue counts come from the other services rather than from stored zeros. A second subject is refused. A separate test checks that each protected route is 401 without a token and that every health route is public.

`dotnet test FinalProject.slnx` is the single command. The client check is `npm run build` in `src/MissingPiece.Client`.

## Agents and human gates

The layer agents in `.github/agents/` stayed as they were, including the older `api`, `data`, and `frontend` files. They kept edits inside one project and kept EF Core out of Domain.

The checks that still needed a person: the six-service test is the one that shows whether a forwarded token and a DTO field name actually line up, and a reviewer has to confirm the diff does not add a secret or a second frontend. The pull request for this milestone records the build, the tests, the one-way project references, the auth cases, and the policy map above.
