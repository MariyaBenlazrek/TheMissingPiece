# Milestone 4 — Consolidated Threat Model

This document covers the six security areas required by Milestone 4: authentication, authorization/profile data, image upload/storage, session/device lifecycle, and configuration/secrets. Picture-specific threats and tests are detailed in [`Milestone4-ProfilePicture.md`](./Milestone4-ProfilePicture.md); this document consolidates the broader picture with linked mitigations and test evidence.

## Asset inventory

| Asset | Location | Sensitivity |
|---|---|---|
| User profiles (display name, email) | `IdentityService` SQLite (`Users` table) | PII — medium |
| Profile picture bytes | `FileProfilePictureStore` (env-specific dir) | Private user content — medium |
| Bearer tokens | Client memory (never in URLs, logs, or storage) | Credential — high |
| Dev Keycloak secrets (`admin/admin`, `player`) | `docker-compose.yml`, `infra/keycloak/missingpiece-realm.json` | Dev-only — low |
| JWT signing keys | Not in repo; `Auth:Authority` discovery at runtime | Production — high |

---

## 1. Authentication

**Threat:** Attacker presents forged, expired, wrong-issuer, or wrong-audience tokens to reach protected endpoints.

**Mitigation:** Every API is a resource server using `AddJwtBearer` configured from `Auth:Authority` and `Auth:Audience`. The handler validates signature, issuer, audience, and lifetime. Tokens are never trusted from decoded contents or client-supplied headers. Config is validated at startup (M4-06) so a missing/malformed authority fails the service, not the first request.

**Evidence:**
- `src/*/Api/Program.cs` — `AddJwtBearer(o => { o.Authority = ...; o.Audience = ...; })` on all six services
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

**Threat:** A stolen bearer token, or a token copied between devices, grants access. Sign-out does not revoke access.

**Mitigation:**
- **Cross-device is data-level, not token-level.** Device B signs in independently and receives its own token; only the shared, persisted profile picture follows the account. No token, session cookie, or handoff URL is copied between devices.
- Tokens have bounded lifetime and are validated on every request (`ValidateLifetime = true`, `ClockSkew = TimeSpan.Zero` in tests).
- **Known limitation (accepted):** sign-out clears the browser token only; the API does not maintain a revocation list. Tokens expire naturally. This is a scope decision for this milestone — real revocation requires a token denylist and is out of scope for a course project.

**Evidence:**
- `tests/IdentityService.IntegrationTests/CrossDeviceJourneyTests.cs` — Device A uploads with its token, Device B signs in independently with a separate token and a separate API instance, retrieves the same picture; stranger refused; signed-out and expired device get 401.
- `tests/Platform.IntegrationTests/TestAuth.cs` — test-only signing key (never used outside tests).

---

## 6. Configuration and secrets

**Threat:** Secrets committed to source control or embedded in the client bundle; misconfiguration silently disabled by fallbacks; production-facing settings leaked in error responses.

**Mitigation:**
- `Auth:Authority` and `Auth:Audience` come from `appsettings.json` (non-secret defaults) and are overridden per environment via `appsettings.Development.json` (local Keycloak) or environment variables / approved secret store in production.
- **No secrets in the repo** — verified by `git log --all -S "BEGIN.*PRIVATE KEY"` and `git log --all -S "SigningKey"` (empty) and by `git log --all -S "VITE_DEV_TOKEN"` (matches only the `.env.example` placeholder, no token value).
- **Client never holds a bearer token in code.** `MissingPiece.Client/.env.example` is placeholder-only; `.env*` is gitignored; source files don't reference `VITE_DEV_TOKEN` (verified by `Select-String` search).
- **Fail-fast on config errors** (M4-06): missing/malformed `Auth` or `ProfilePictures` aborts startup via `ValidateOnStart()` instead of failing on the first request.
- **Dev-only credentials documented, not hidden.** `docker-compose.yml` Keycloak `admin/admin` and realm JSON `player` password are dev fixtures. They must be replaced outside local development; this is noted here for auditability.

**Evidence:**
- M4-06: `src/IdentityService.Domain/Options/AuthOptions.cs` + `ProfilePictureOptions.cs` + `ValidateOnStart` registrations
- `tests/IdentityService.UnitTests/AuthOptionsTests.cs` + `ProfilePictureOptionsTests.cs`
- Grep evidence documented above

---

## Residual risks (accepted for this milestone)

| Risk | Why accepted | Follow-up |
|---|---|---|
| Sign-out does not revoke tokens | Would require a token denylist + cache; out of scope for a course project | Documented; tokens expire naturally |
| Dev credentials in `docker-compose.yml` and realm JSON | Local-only Keycloak; not committed to a production deploy | Flagged; rotate before any non-local deploy |
| `InterviewService.IntegrationTests` does not compile on `master` | Pre-existing (flagged in PR #27, not M4) | Fix in a follow-up issue; does not affect M4 evidence for Identity/Investigation |
| 2 `ProgressService.IntegrationTests` fail on `master` | Pre-existing (flagged in PR #27, not M4) | Fix in a follow-up issue; M4 evidence uses Identity + Investigation + platform tests |
| No service-to-service contracts for picture endpoints | No service calls them; client↔API only | M4-08 covers one pre-existing call (`EvidenceClient`) as evidence the pattern works |

## Test evidence summary

| Level | Project | Count | Result |
|---|---|---|---|
| Unit | `IdentityService.UnitTests` | | pass |
| Integration | `IdentityService.IntegrationTests` | 42 | pass (after drive-by fix) |
| Integration (contract) | `InvestigationService.IntegrationTests` | 19 | pass (M4-08) |
| E2E | `Platform.IntegrationTests` | 13 | pass (unaffected) |
