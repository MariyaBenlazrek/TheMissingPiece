# Milestone 4: Profile picture (upload, persistence, private access, cross-device)

Owner: Luca. Service: Identity (`src/IdentityService.*`), client profile card. Issues: #21 (rules), #22 (storage), #23 (endpoints), #24 (journey tests), #25 (client), #26 (this document).

## Design

The picture belongs to the account. It is stored once, by the Identity service, and every device reads it through the API after signing in on its own. No token, session or link is copied between devices.

| Piece | Where |
|---|---|
| Validation rules (pure) | `IdentityService.Domain/Services/ProfilePictureRules.cs` |
| Picture fields on the profile (opaque key, content type, updated time) | `UserProfile`, migration `AddProfilePicture` |
| Blob storage behind an interface | `IProfilePictureStore`, `FileProfilePictureStore` |
| Endpoints and error mapping | `UsersController`, `UserAppService`, `DomainExceptionHandler` |

Rules
- Formats: PNG and JPEG only. The format is detected from the first bytes of the file, never from the file name.
- Size: 1 byte to 2 MB. An oversized upload is refused from its declared length before it is read into memory.
- The declared `Content-Type` must match the detected format (a PNG sent as `image/jpeg` is refused).
- Truncated or corrupt images are refused (PNG: signature, non-zero IHDR size, IEND trailer; JPEG: start and end markers). This is a structure check, not a full decode (see limits below).
- A bad upload is refused before anything is written: the saved picture and the stored files stay as they were.

Storage and consistency
- File name = random 32-hex key. It is not derived from the user id, the file name, or the content, and the store refuses any key that is not 32 hex characters, so a tampered database value cannot escape the directory.
- A file is written to a temp name and then moved, so readers never see half a picture.
- Order on replace: save the new file, update the profile, then delete the old file. If the database save fails the new file is deleted again. A crash between steps can leave one unreferenced file, never a profile pointing at nothing.
- The directory comes from `ProfilePictures:Path` (environment specific). For more than one instance, point it at shared persistent storage (a mounted volume). It sits outside any web root, so files are never served directly.

## Endpoints and required scopes

| Endpoint | Policy | Notes |
|---|---|---|
| `PUT /api/users/me/picture` (multipart, field `file`) | `identity.write` | Caller comes from the token `sub`. There is no user id in the route, so nobody can replace another user's picture. 404 if no profile yet. |
| `GET /api/users/me/picture` | `identity.read` | 404 if none. |
| `GET /api/users/{userId}/picture` | `identity.read` | Own id, or `identity.admin`. Another user gets 403 (same rule as the profile). |
| `GET /api/users/me` | `identity.read` | Now includes `hasPicture` and `pictureUpdatedAt`. It never contains a URL, key or token. |

Image responses carry `Cache-Control: private, no-store` and `X-Content-Type-Options: nosniff`. There are no public links and no temporary access links: the image is only returned to a caller with a valid token. The client fetches it with the bearer header and shows it through a blob URL.

## Cross-device flow

1. Device A signs in with the identity provider (authorization code + PKCE) and gets its own access token. It creates its profile and uploads the picture (`PUT /api/users/me/picture`). The service checks the token and scope, validates the image, stores it, and saves the key on the profile.
2. Device B signs in separately and gets a different token for the same account. `GET /api/users/me` shows `hasPicture: true`, and `GET /api/users/me/picture` returns the same bytes.
3. If Device A uploads a new picture, Device B gets the new one on its next request.
4. Another account signing in (on any device) gets 403 for this user's picture and cannot change it.
5. Signing out of a device posts `POST /api/users/me/logout`, which revokes that device's access token until it expires, then removes the user from the browser. The next request with that token gets 401. Other devices keep their own tokens and keep working.

## Threat model

| Area | Threat | Mitigation | Verified by |
|---|---|---|---|
| Authentication | Missing, expired, malformed, wrong-issuer or wrong-audience token | JWT bearer handler validates signature, issuer, audience, lifetime; identity comes only from `sub` | Existing auth tests; picture 401 tests |
| Authorization | User reads or replaces another user's picture by changing an id | Own-id-or-admin rule on read; write has no id | `Another_user_cannot_read...`, `Another_users_upload_never_replaces...` |
| Authorization | Token with only the read scope uploads (or write-only reads) | Separate `identity.read` / `identity.write` policies | `Missing_token_is_401_and_wrong_scope_is_403` |
| Upload | Type confusion (HTML, SVG, GIF, executable sent as an image); lying `Content-Type` | Format from bytes, allow-list of PNG/JPEG, declared type must match, `nosniff` on responses | `Bad_upload_is_400...` (8 cases) and unit tests |
| Upload | Oversized file (memory and disk exhaustion) | 2 MB cap checked on declared length and bytes; request size limit on the endpoint | `over-2MB` case |
| Upload | Malformed or truncated image | Structure checks, nothing written on failure | `truncated-png`, `empty` cases |
| Storage | Path traversal through a stored key; guessing file names | Random keys, strict key pattern, files outside the web root | `Keys_that_could_escape...` |
| Storage | Half-written or orphaned files; profile pointing at nothing | Temp file + move; save order; cleanup when the database save fails | `No_temp_files...`, `Replacing_the_picture...` |
| Storage | Outage reveals paths or secrets | Generic 503 message, details logged server side only, profile unchanged | `Storage_outage_is_a_generic_503...`, `ProfilePictureContractTests` |
| Storage | Store returns a key that is not 32 hex characters | Rejected before the profile is updated; the response does not contain the key | `Invalid_storage_key_does_not_change_the_profile...` |
| Data exposure | Image cached or shared; tokens in URLs or logs | `private, no-store`; no URLs in profile data; the client uses a header and a blob URL; nothing logs tokens | `Response_never_exposes...`, header assertions |
| Device / session lifecycle | Token copied between devices; a signed-out device keeps access | Each device signs in on its own; logout revokes that token's `jti` on every API; the browser still clears the local user | `CrossDeviceJourneyTests` |

Known limits (accepted for this milestone)
- Image check is structural, not a decode. A file with valid markers and garbage in the middle is stored but is served only as a download-safe `image/*` type with `nosniff`. A decoder (for example ImageSharp, with re-encoding to strip metadata) is the next step.
- Sign-out revokes the current access token until its expiry. It does not end every session for the account. Device B keeps the token it signed in with.
- No malware scanning, no per-user rate limit on uploads, no image dimension limit.
- Pictures are not encrypted at rest beyond what the host volume provides.

## Configuration and secrets

- `ProfilePictures:Path` (environment variable `ProfilePictures__Path`): picture directory. Default `profile-pictures` next to the service. It is ignored by git.
- `Auth:Authority` and `Auth:Audience` are unchanged. Every API rejects a missing audience or a non-absolute authority at startup, and JWT clock skew is zero. The tests sign their own tokens with a test-only key that exists only in the test project.
- Keycloak admin and player passwords come from a gitignored `.env`. The realm file in git has a placeholder, not a working password.
- A future move to object storage (S3, Azure Blob) only needs a new `IProfilePictureStore`; its credentials would come from the environment or the team's secret store, never from source or the client.

## Test results

Run `dotnet test FinalProject.slnx`. Identity service for this feature:

| Level | What | Count |
|---|---|---|
| Unit | `ProfilePictureRulesTests`: formats, size boundary (exactly 2 MB and one byte over), misleading types, truncated, zero-size, key handling | 11 |
| Integration (storage) | `ProfilePictureStoreTests`: random keys, persistence across instances, traversal keys, no temp files | 9 |
| Integration (API) | `ProfilePictureTests`: success, headers, 400 cases with unchanged state, 401/403, other user, admin, replace, outage 503 | 18 |
| End to end (API level) | `CrossDeviceJourneyTests`: A uploads, B signs in independently and reads and sees updates; stranger refused; A's logout revokes A's token while B still reads; expired token is 401 | 3 |
| Contract (API) | `ProfilePictureContractTests`: response shape with no key, URL, or token; private cache headers; storage outage 503; invalid storage key leaves the profile unchanged | 3 |

The picture API is called by the client, not by another service. The service-to-service contract added for sign-out is `RevocationClientContractTests`: the other APIs ask Identity whether a token id is revoked, and a failed or invalid dependency response does not leak the token id or the body. `EvidenceClientContractTests` still covers the Investigation-to-Evidence call.

## Manual verification (real identity provider)

Not automated because it needs Keycloak and a browser. Start `docker compose up`, the Identity API, and the client (`npm run dev`).

1. Browser 1 (normal window): sign in as the dev user from the realm import, open Profile, save a name and email, choose a PNG under 2 MB. The picture appears.
2. Browser 2 (private window, standing in for another device): sign in as the same user, open Profile. The same picture appears without any upload.
3. In browser 1 choose a different JPEG. Reload in browser 2: the new picture appears.
4. In browser 1 choose a `.gif`, an oversize file, and a text file renamed to `.png`. Each is refused with a message and the picture stays the same.
5. In browser 2 press Sign out. Reload: it goes to sign-in and no picture is shown. Browser 1 still works.
6. In DevTools, confirm the image request has an `Authorization` header and the URL contains no token (the page uses a `blob:` URL), and the response has `Cache-Control: private, no-store`.
