# Milestone 4 — Consolidated Threat Model

This document covers the six security areas required by Milestone 4: authentication, authorization/profile data, image upload/storage, session/device lifecycle, and configuration/secrets. Picture-specific threats and tests are detailed in [`Milestone4-ProfilePicture.md`](./Milestone4-ProfilePicture.md); this document consolidates the broader picture with linked mitigations and test evidence.

## Asset inventory

| Asset | Location | Sensitivity |
|---|---|---|
| User profiles (display name, email) | `IdentityService` SQLite (`Users` table) | PII — medium |
| Profile picture bytes | `FileProfilePictureStore` (env-specific dir) | Private user content — medium |
| Bearer tokens | Client memory (never in URLs, logs, or storage) | Credential — high |
| Keycloak admin and player passwords | Gitignored `.env`, substituted into the realm at container start | Dev-only — low |
| JWT signing keys | Not in repo; `Auth:Authority` discovery at runtime | Production — high |

---

## 1. Authentication

**Threat:** Attacker presents forged, expired, wrong-issuer, or wrong-audience tokens to reach protected endpoints.

**Mitigation:** Every API is a resource server using `AddJwtBearer` configured from `Auth:Authority` and `Auth:Audience`. The handler validates signature, issuer, audience, and lifetime, with `ClockSkew` set to zero. A token with no `jti` is rejected. Tokens are never trusted from decoded contents or client-supplied headers. Config is validated at startup on every API so a missing or malformed authority or audience fails the service, not the first request. `ProfilePictures` startup validation stays on Identity, the only service that stores pictures.

**Identity provider hardening (feedback fix, A04/A07):** the Keycloak realm (`infra/keycloak/missingpiece-realm.json`) now sets:
- `sslRequired: "external"`, so token requests from outside localhost and private networks must use HTTPS (previously `none`).
- `accessTokenLifespan: 300` (5 minutes, previously 1,800 s). The client renews tokens automatically with the refresh token, which also shortens how long a stolen access token is useful.
- Brute-force protection: after 5 failed logins the account is temporarily locked, starting at 60 s and growing up to 15 minutes. The lockout is not permanent, so an attacker cannot lock a player out for good.
- A password policy: at least 12 characters, and not equal to the username or email.

**Evidence:**
- `src/*/Api/Program.cs` — `AddJwtBearer(o => { o.Authority = ...; o.Audience = ...; })` on all six services
- `infra/keycloak/missingpiece-realm.json` — `sslRequired`, `accessTokenLifespan`, `bruteForceProtected`, `failureFactor`, `passwordPolicy`
- Manual check: after `docker compose down` and `up`, the player signs in and completes a case; five wrong passwords lock the account and the correct password is refused until the wait ends.
- M4-06: `src/IdentityService.Domain/Options/AuthOptions.cs` + `ValidateOnStart` in `IdentityService.Api/Program.cs`
- `tests/IdentityService.IntegrationTests/AuthTests.cs` — missing, expired, malformed, wrong-issuer, wrong-audience all rejected with 401; valid accepted.

---

## 2. Authorization and IDOR

**Threat:** A signed-in user reads or modifies another user's profile or picture by changing an ID in the request; a caller without the required scope performs an admin-only action.

**Mitigation:** Least-privilege scope policies (`identity.read`, `identity.write`, `identity.admin`, `progress.read/write/admin`, `cases.read/write`, etc.). Ownership checks on every self-or-other route: `userId != Subject && !User.HasScope(...Admin)` → `Forbid()`.

**Evidence:**
- `src/IdentityService.Api/Controllers/UsersController.cs` — ownership + `identity.admin` on GET/PUT picture endpoints
- `src/ProgressService.Api/Controllers/ProgressController.cs` — owner or `progress.admin`
- `tests/IdentityService.IntegrationTests/AuthTests.cs::User_cannot_read_another_users_profile_but_admin_can`
- `tests/IdentityService.IntegrationTests/ProfilePictureTests.cs::Another_user_cannot_read_a_picture_by_changing_the_id_but_admin_can`
- `tests/ProgressService.IntegrationTests/AuthTests.cs` — non-owner denied, admin allowed

---

## 3. Profile data

**Threat:** Profile data leaks via URLs, logs, or cross-user queries; tokens are embedded in profile responses.

**Mitigation:** Profile is stored in `IdentityService` SQLite keyed by `sub` (never a client-supplied ID). Responses return display name, email, role, and a picture reference — never the raw image bytes, storage key, URL, or token.

**Evidence:**
- `src/IdentityService.Api/Contracts/UserContracts.cs` — DTO shape has no key/URL/token fields
- `tests/IdentityService.IntegrationTests/ProfilePictureTests.cs::Response_never_exposes_a_url_a_key_or_a_token`

---

## 4. Image upload and storage

**Threat:** Attacker uploads an oversized, malformed, or non-image file; uses a crafted filename to escape the storage directory; or guesses another user's image key.

**Mitigation:**
- Format detected from file **bytes** (PNG signature / JPEG SOI), never from filename or `Content-Type`.
- 2 MB cap enforced before read; `[RequestSizeLimit]` at the controller.
- Truncated/corrupt images rejected before any write — the profile is unchanged on failure.
- Storage uses random 32-hex keys; `FileProfilePictureStore` rejects paths containing `..` or path separators (verified by `Keys_that_could_escape_the_directory_are_rejected`).
- Served through `GET /api/users/{id}/picture` behind the authorization boundary, `Cache-Control: private, no-store`, `X-Content-Type-Options: nosniff`. No static path, no URL with a token.
- Storage outages return a generic 503; the underlying `IOException` message and storage path never appear in the response body.

**Evidence:**
- `src/IdentityService.Domain/Services/ProfilePictureRules.cs` — byte-level validation
- `src/IdentityService.Data/Repositories/ProfilePictureStore.cs` — key generation and path checks
- `tests/IdentityService.UnitTests/ProfilePictureRulesTests.cs` — format, size, truncation
- `tests/IdentityService.IntegrationTests/ProfilePictureTests.cs` — 400 cases leave state unchanged, 401/403, replace, outage 503, no leaked path
- `tests/IdentityService.IntegrationTests/ProfilePictureStoreTests.cs` — path-traversal rejection, atomic writes

---

## 5. Session and device lifecycle

**Threat:** A stolen bearer token, or a token copied between devices, grants access after sign-out.

**Mitigation:**
- **Cross-device is data-level, not token-level.** Device B signs in independently and receives its own token; only the shared, persisted profile picture follows the account. No token, session cookie, or handoff URL is copied between devices.
- Tokens are validated on every request. `ClockSkew` is zero in each API, so an expired token is rejected immediately.
- **Sign-out revokes that device's token until it would have expired.** `POST /api/users/me/logout` reads `jti` and `exp` from the validated token and stores them. Identity checks its own table. The other APIs call `GET /api/revocations/{jti}` and do not forward the bearer token. `204` means revoked (401). `404` means still active. The lookup body is empty and contains no account data. It is anonymous because these APIs have no service credential; the value is an unguessable token id. Application logs do not record the id, the bearer token, or the Identity address. If Identity is down, times out, or returns anything other than 204 or 404, the caller returns 503 with a generic message.
- The browser still calls `removeUser()` after the logout request, including when that request fails.

**Evidence:**
- `tests/IdentityService.IntegrationTests/CrossDeviceJourneyTests.cs` — Device A uploads with its token, Device B signs in independently with a separate token and a separate API instance, retrieves the same picture; stranger refused; after A calls logout, A's token is 401 and B still reads the picture; an expired token is 401.
- `tests/IdentityService.IntegrationTests/AuthTests.cs` — a token with no `jti` is 401.
- `tests/CaseService.IntegrationTests/RevocationClientContractTests.cs` — request path, 204/404, and 5xx, timeout, and invalid bodies that do not leak the token id or the response body.
- `tests/Platform.IntegrationTests/TestAuth.cs` — test-only signing key (never used outside tests).

---

## 6. Configuration and secrets

**Threat:** Secrets committed to source control or embedded in the client bundle; misconfiguration silently disabled by fallbacks; production-facing settings leaked in error responses.

**Mitigation:**
- `Auth:Authority` and `Auth:Audience` come from `appsettings.json` (non-secret defaults) and are overridden per environment via `appsettings.Development.json` (local Keycloak) or environment variables / approved secret store in production.
- **No secrets in the repo** — verified by `git log --all -S "BEGIN.*PRIVATE KEY"` and `git log --all -S "SigningKey"` (empty) and by `git log --all -S "VITE_DEV_TOKEN"` (matches only the `.env.example` placeholder, no token value).
- **Client never holds a bearer token in code.** `MissingPiece.Client/.env.example` is placeholder-only; `.env*` is gitignored; source files don't reference `VITE_DEV_TOKEN` (verified by `Select-String` search).
- **Fail-fast on config errors:** Identity validates `Auth` and `ProfilePictures` with `ValidateOnStart()`. Case, Evidence, Interview, Investigation, and Progress reject a missing audience or a non-absolute `Auth:Authority` before they build JWT authentication.
- **CORS comes from configuration (feedback fix, A01).** All six APIs read allowed origins from `Cors:Origins` and use one default policy without `AllowCredentials()`. Evidence and Investigation previously hard-coded `localhost:5173` and `localhost:3000` with credentials outside the Development guard. Bearer tokens travel in the `Authorization` header, so credentialed CORS is not needed. Each deployed environment supplies its own client origin.
- **HSTS outside Development (feedback fix, A02).** All six APIs call `UseHsts()` when the environment is not Development, so browsers keep to HTTPS after the first secure response. `UseHttpsRedirection()` is not added: in the deployed environment TLS ends at the ingress in front of the containers, and the APIs receive plain HTTP from it, so a redirect inside the app would not add protection.
- **Keycloak passwords are not in git.** `docker-compose.yml` reads `KC_BOOTSTRAP_ADMIN_USERNAME` and `KC_BOOTSTRAP_ADMIN_PASSWORD` from a gitignored `.env`. The committed realm file contains `PLAYER_PASSWORD_PLACEHOLDER`; the container substitutes `PLAYER_PASSWORD` at start. `.env.example` has empty values. The earlier `admin`/`admin` defaults in `docker-compose.yml` are gone: compose refuses to start when the variables are not set.

**Evidence:**
- M4-06: `src/IdentityService.Domain/Options/AuthOptions.cs` + `ProfilePictureOptions.cs` + `ValidateOnStart` registrations
- `tests/IdentityService.UnitTests/AuthOptionsTests.cs` + `ProfilePictureOptionsTests.cs`
- Grep evidence documented above
- `src/*/Api/Program.cs` — `AddCors` with `Cors:Origins`, `UseHsts()` outside Development
- `src/EvidenceService.Api/appsettings.json`, `src/InvestigationService.Api/appsettings.json` — `Cors:Origins`

---

## 7. Service-to-service access to hidden case solutions (feedback fix, A01/A02)

**Threat:** `GET /api/cases/{id}/solution` was `[AllowAnonymous]` and gated only by a static `X-Service-Key` whose value was committed in `CaseService.Api/appsettings.json` and `ProgressService.Api/appsettings.json`. Anyone with the repository could read every hidden solution.

**Mitigation:**
- The route now requires a validated access token with the `cases.solution` scope (`ScopePolicies.Solution`). Signature, issuer, audience, lifetime, and `jti` revocation are checked exactly as for player tokens.
- Only the confidential Keycloak client `progress-service` (service account, no browser flows) is granted `cases.solution`. The public player client is not, so a signed-in player gets 403.
- Progress gets its token with OAuth 2.0 client credentials (`ClientCredentialsTokenSource`) and caches it until 30 s before expiry. It never forwards the player's token for this call.
- `Services:Key` and the `X-Service-Key` header are removed from code and configuration. The client secret lives in the gitignored `.env` (substituted into the realm at container start) and in Progress's user secrets or `ServiceAuth__ClientSecret` environment variable.

**Evidence:**
- `src/CaseService.Api/Controllers/CasesController.cs`, `src/CaseService.Api/Auth/ScopePolicies.cs`
- `src/ProgressService.Api/Services/ServiceTokenSource.cs`, `src/ProgressService.Api/Services/ProgressSources.cs`
- `infra/keycloak/missingpiece-realm.json` — `progress-service` client, `cases.solution` scope
- `tests/CaseService.IntegrationTests/SolutionAuthTests.cs` — no token 401, old header 401, player scopes 403, expired 401, service token 200, missing case 404, solution scope cannot list or write cases
- `tests/ProgressService.IntegrationTests/ServiceTokenSourceTests.cs` — request shape, caching, refusal, unreachable provider, missing secret
- `tests/Platform.IntegrationTests/PlayerJourneyTests.cs` (scorecard needs the solution through a fake token endpoint) and `SolutionAccessTests.cs`

---

## 8. Other review findings fixed

| Finding | Fix | Evidence |
|---|---|---|
| A08: simultaneous picture replaces are last-write-wins | `UserProfile.PictureVersion` is a concurrency token that changes on every replace. The losing save raises `DbUpdateConcurrencyException`, the new file is deleted, and the API returns 409 with a fixed message. | `UserProfile.cs`, `UserProfileConfiguration.cs`, migration `20261204190000_AddPictureVersion`, `DomainExceptionHandler.cs`, `tests/IdentityService.IntegrationTests/PictureConcurrencyTests.cs`, `tests/IdentityService.UnitTests/PictureVersionTests.cs` |
| A10: swallowed `catch (JsonException) { }` | Logs a warning with the HTTP status. The body is not logged because it can echo conversation text. | `src/InterviewService.Api/Botpress/HttpBotpressClient.cs` |
| A03: no CI, lockfile, or Dependabot | GitHub Actions restores in locked mode, builds, tests, and lists vulnerable packages; `RestorePackagesWithLockFile` pins every package; Dependabot checks NuGet, npm, and Actions weekly. | `.github/workflows/ci.yml`, `Directory.Build.props`, `packages.lock.json` files, `.github/dependabot.yml` |
| D: production secret store described only vaguely | Development: gitignored `.env` and .NET user secrets. Deployed (Milestone 5, Azure Container Apps): Container App secrets referenced as environment variables (`ServiceAuth__ClientSecret`, Keycloak admin and client secrets); nothing secret in images or `appsettings*.json`. | This section, `.env.example`, `README.md` |

---

## Residual risks (accepted for this milestone)

| Risk | Why accepted | Follow-up |
|---|---|---|
| The revocation lookup puts the token id in the request path | The other APIs have no service credential, so the check is an anonymous GET. Application logs omit the id. A proxy access log can still record the path. | Keep the response empty; do not log the path in application code |
| Image check is structural, not a full decode | A file with valid PNG or JPEG markers and garbage in the middle can be stored. It is served only as `image/*` with `nosniff`. | A decoder that re-encodes the image |
| Pictures are not encrypted at rest beyond the host volume | Course deployment uses a local directory | Object storage with encryption when that store is introduced |

## Test evidence summary

| Level | Project | Count | Result |
|---|---|---|---|
| Unit | `IdentityService.UnitTests` | 38 | pass |
| Integration | `IdentityService.IntegrationTests` | 46 | pass |
| Contract | `CaseService.IntegrationTests` (`RevocationClientContractTests`) | 5 | pass |
| Contract | `InvestigationService.IntegrationTests` (`EvidenceClientContractTests`) | included in 28 | pass |
| Integration | `InterviewService.IntegrationTests` | 17 | pass |
| Integration | `ProgressService.IntegrationTests` | 17 | pass |
| E2E | `Platform.IntegrationTests` | 13 | pass |
