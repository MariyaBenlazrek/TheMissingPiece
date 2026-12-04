# Milestone 4 Part 2: Review of Home Service Booking Platform team

## Review info

| Item | Value |
|---|---|
| Reviewing team | The Missing Piece |
| Reviewer | Mariya Benlazrek |
| Reviewed team | Home Service Booking Platform team |
| Reviewed repository | https://dev.azure.com/2468641/Home%20Service%20Booking%20Platform/_git/HomeServiceBookingPlatform |
| Branch | `origin/milestone-4` (checked out detached) |
| Commit SHA | `1ec5c23bf9f9342833749baca55e1fe6ccb90f07` |
| Review date | 2026-11-30 |

**Branch choice:** `feature/milestone-4-security` exists but is outdated (`f373c14`, 2026-11-18, missing the profile picture work). I reviewed `origin/milestone-4`, their integration branch with the merged Milestone 4 pull requests.

## Build/run result

Environment: Windows, .NET SDK 10.0.401, system culture `fr-CA` (comma decimal separator). No migrations or `dotnet ef` commands were run, and no application was started.

| Command | Result |
|---|---|
| `dotnet build HomeServiceBookingPlatform.slnx --nologo` | Succeeded, 0 warnings, 0 errors |
| `dotnet test HomeServiceBookingPlatform.slnx --nologo --no-build` | 842 passed, 33 failed, 0 skipped, 875 total |
| `ApiSecurity.IntegrationTests` | 261 passed, 7 failed |
| `HomeServiceBookingPlatform.Api.Tests` | 239 passed, 26 failed |
| Other 11 test projects | All passed |
| Diagnostic rerun of the two failing projects with `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1` (that run only) | 268/268 and 265/265 passed |

Server error behind the 7 `ApiSecurity.IntegrationTests` failures (`Expected: Created`, `Actual: InternalServerError`):

```text
System.ArgumentException: 0.01 is not a valid value for Decimal. (Parameter 'value')
 ---> System.FormatException: The input string '0.01' was not in a correct format.
   at System.ComponentModel.DataAnnotations.RangeAttribute.SetupConversion()
```

The 26 `HomeServiceBookingPlatform.Api.Tests` failures are `Assert.Equal() Failure: Values differ`; 25 report `Actual: InternalServerError` and one reports `Actual: NotFound`.

Failed tests:

```text
ApiSecurity.IntegrationTests (7)
CatalogAvailabilityAuthorizationTests.Public_lookups_and_manager_only_writes_match_the_access_matrix(resourceName: "Catalog", legacy: False)
CatalogAvailabilityAuthorizationTests.Public_lookups_and_manager_only_writes_match_the_access_matrix(resourceName: "Catalog", legacy: True)
PaymentAuthorizationBoundaryTests.Authorized_manager_can_read_existing_records_and_create_a_persisted_record(resource: "Legacy")
PaymentAuthorizationBoundaryTests.Authorized_manager_can_read_existing_records_and_create_a_persisted_record(resource: "Payment")
ResourceAuthorizationTests.Source_linked_controller_keeps_its_operation_policy_in_legacy_host(scope: "catalog.manage", expected: Created)
ResourceAuthorizationTests.Valid_signed_manager_token_executes_the_protected_operation(resource: "Catalog")
ResourceAuthorizationTests.Valid_signed_manager_token_executes_the_protected_operation(resource: "Payment")

HomeServiceBookingPlatform.Api.Tests (26)
CatalogTests.Any_booking_reference_prevents_offering_deletion
CatalogTests.Invalid_fields_and_missing_records_return_expected_statuses
CatalogTests.Invalid_price_returns_bad_request_without_saving(price: 0)
CatalogTests.Invalid_price_returns_bad_request_without_saving(price: -1)
CatalogTests.Invalid_price_returns_bad_request_without_saving(price: 1,123)
CatalogTests.Invalid_price_returns_bad_request_without_saving(price: 100000000)
CatalogTests.Offering_can_be_created_read_updated_and_deleted
ClientTests.Edit_rejects_mismatched_route_and_form_identity(path: "/Catalog/Edit/5", id: "4")
ClientTests.Invalid_catalog_input_preserves_values_without_calling_API
ClientTests.Razor_forms_render_with_antiforgery_and_expected_actions(path: "/Catalog/Create", button: "Create service")
ClientTests.Razor_forms_render_with_antiforgery_and_expected_actions(path: "/Catalog/Edit/5", button: "Save changes")
ClientTests.Valid_catalog_create_sends_contract_and_redirects_to_details
ManagedRecordClientTests.Ambiguous_saves_keep_form_values_and_do_not_retry(controller: "Payment", failure: "malformed")
ManagedRecordClientTests.Ambiguous_saves_keep_form_values_and_do_not_retry(controller: "Payment", failure: "redirect")
ManagedRecordClientTests.Ambiguous_saves_keep_form_values_and_do_not_retry(controller: "Payment", failure: "server")
ManagedRecordClientTests.Ambiguous_saves_keep_form_values_and_do_not_retry(controller: "Payment", failure: "timeout")
ManagedRecordClientTests.Ambiguous_saves_keep_form_values_and_do_not_retry(controller: "Payment", failure: "transport")
ManagedRecordClientTests.Permission_feedback_preserves_the_session_and_form_without_retry(controller: "Payment", status: Forbidden, mutation: True)
ManagedRecordClientTests.Permission_feedback_preserves_the_session_and_form_without_retry(controller: "Payment", status: Unauthorized, mutation: True)
WorkspaceManagementClientTests.API_access_failures_keep_form_and_distinguish_login_from_permission(status: Forbidden, signIn: False)
WorkspaceManagementClientTests.API_access_failures_keep_form_and_distinguish_login_from_permission(status: Unauthorized, signIn: True)
WorkspaceManagementClientTests.Missing_saved_token_offers_fresh_sign_in_without_api_mutation(controller: "Catalog")
WorkspaceManagementClientTests.Missing_saved_token_offers_fresh_sign_in_without_api_mutation(controller: "Payment")
WorkspaceManagementClientTests.Protected_mutations_forward_only_access_token_once(controller: "Catalog", action: "Create", id: 0, apiPath: "/services", method: "POST")
WorkspaceManagementClientTests.Protected_mutations_forward_only_access_token_once(controller: "Catalog", action: "Edit", id: 5, apiPath: "/services/5", method: "PUT")
WorkspaceManagementClientTests.Protected_mutations_forward_only_access_token_once(controller: "Payment", action: "Create", id: 0, apiPath: "/payments", method: "POST")
```

## Method

**Docs read:** README, architecture, local development, integration, security (including the milestone threat model), User API threat model, User API contract and test evidence, REST contracts (relevant sections), `.github/copilot-instructions.md`, all agents and skills. No `.github/skills/project-review/SKILL.md` exists, so the review followed our own procedure.

**Areas checked:** JWT authentication, authorization and ownership, secrets and configuration (tracked files and a targeted history search), profile picture handling, layering, security and picture test coverage, agent and skill guidance.

**Tooling:** Claude Code assisted with reading, searching, building and testing. The reviewed repository was treated as read-only; only the approved build and test commands wrote output (gitignored build folders).

**Human confirmation:** Two approval gates. Findings were confirmed or rejected individually at Gate 1; work items and guidance changes were approved at Gate 2. Duplicates were checked against their Azure DevOps board by the reviewer.

**Limits:** The applications, the web UI, Keycloak and SQL Server were not run. Statements about runtime behaviour that rest on code reading are marked as such.

**Overall security result:** No P0 issue was found. The private profile and picture routes accept no user ID, the owner comes from token claims, JWT signature, issuer, audience and lifetime checks are enabled, and no committed secret was found.

## Confirmed findings

| # | Title | Severity | Area | Status |
|---|---|---|---|---|
| 15 | Make decimal validation limits independent of the server culture | P1 | tests | Draft – to be filed |
| 1 | Let managers view and keep a customer's email when editing a profile | P2 | tests | Draft – to be filed |
| 2 | Test that access tokens never reach client logs | P2 | tests | Draft – to be filed |
| 3 | Add tests for the web profile picture upload | P2 | profile picture | Draft – to be filed |
| 4 | Require an authorization decision and test for every endpoint in agent guidance | P2 | agent guidance | Draft – to be filed |
| 8 | Define and test the status for a non-multipart picture upload | P3 | profile picture | Draft comment – to be added to existing #63 |
| 6 | Update documentation that says public user lookups return email | P3 | agent guidance | Draft – to be filed |
| 9 | Reject identity mappings that give two sign-ins the same user ID | P3 | authorization | Draft – to be filed |
| 12 | Move the picture workflow from the controller into the application service | P3 | layering | Draft – to be filed |
| 13 | Match each agent's tool list to its stated role | P3 | agent guidance | Draft – to be filed |
| 14 | Align the persistence skill with the single migration owner | P3 | agent guidance | Draft – to be filed |

## Work items

Each new item is linked to parent #39 "Milestone 4 – Security and Private Profile Pictures" and has no assignee. All paths refer to commit `1ec5c23`.

---

### Finding 15

**Title:** Make decimal validation limits independent of the server culture
**Severity:** P1 | **Area:** tests | **Milestone:** Milestone 4 | **Reviewing team:** The Missing Piece
**Parent:** #39

#### Description
Filed by reviewing team The Missing Piece.

On a host with a comma decimal separator (`fr-CA`), requests that validate a price or payment amount fail with 500. The decimal range limits are written with a period and parsed using the current culture. Managers on such a host can't create or update offerings or create payments, and the documented all-passing test run doesn't reproduce.

#### Evidence
- `dotnet test HomeServiceBookingPlatform.slnx --nologo --no-build`: 842 passed, 33 failed, 875 total
- Rerun of the two failing projects with `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1`: 268/268 and 265/265 passed
- Server error: `System.ArgumentException: 0.01 is not a valid value for Decimal.` from `RangeAttribute.SetupConversion()`
- `src/Catalog.Api/Contracts/CatalogContracts.cs:10`
- `src/Payment.Api/Contracts.cs:5`
- `HomeServiceBookingPlatform/Contracts/PaymentContracts.cs:10`
- `src/HomeServiceBookingPlatform.Client/Models/WorkspaceModels.cs:19`
- `src/HomeServiceBookingPlatform.Client/Models/PaymentModels.cs:9`

#### Acceptance criteria
- [ ] A valid price or amount is accepted under both a period-decimal and a comma-decimal server culture
- [ ] An out-of-range value returns a validation error, not 500, under both cultures
- [ ] An automated test covers both

#### Recommendation for their skills/agents
Have the testing skill require validation tests under a comma-decimal culture.

---

### Finding 1

**Title:** Let managers view and keep a customer's email when editing a profile
**Severity:** P2 | **Area:** tests | **Milestone:** Milestone 4 | **Reviewing team:** The Missing Piece
**Parent:** #39 | **Related:** #68 "Stop returning user email addresses to anonymous callers"

#### Description
Filed by reviewing team The Missing Piece. This regression comes from the change tracked by #68.

The public directory now returns only `id` and `name`, but the client's manager screens still read email from it. By code inspection, the details page shows a blank email and the edit form can't prefill it. A manager must retype the required email to save any change, which risks overwriting it with a wrong value. Client tests miss this because their fake API still returns email. The UI was not run.

#### Evidence
- `src/User.Api/Contracts/UserContracts.cs:18-19`
- `src/HomeServiceBookingPlatform.Client/Controllers/UserController.cs:94-105`
- `src/HomeServiceBookingPlatform.Client/Models/ProfileModels.cs:6, 23-28`
- `tests/HomeServiceBookingPlatform.Api.Tests/ClientFactory.cs:208-209`
- `tests/HomeServiceBookingPlatform.Api.Tests/ProfileClientTests.cs:26-32`

#### Acceptance criteria
- [ ] An authorized manager sees the current email on the details and edit screens, and saving without changing it keeps it
- [ ] Anonymous and non-manager callers still receive no email
- [ ] An automated test covers both, using a fake that matches the real API contract

#### Recommendation for their skills/agents
When a response contract changes, require checking every consumer and updating its test fakes.

---

### Finding 2

**Title:** Test that access tokens never reach client logs
**Severity:** P2 | **Area:** tests | **Milestone:** Milestone 4 | **Reviewing team:** The Missing Piece
**Parent:** #39

#### Description
Filed by reviewing team The Missing Piece.

After a 401, the client decodes the access token and logs its issuer, audiences, expiry and whether the Customer role is present. The current code does not log the raw token, email or subject. No automated test protects that, so a later diagnostic change could leak credentials unnoticed.

#### Evidence
- `src/HomeServiceBookingPlatform.Client/Services/ProfileApiClients.cs:65-90, 92-125`
- `tests/HomeServiceBookingPlatform.Api.Tests/MyProfileSessionClientTests.cs:30-65` checks page content and URLs, not logs
- Search of `tests/` for log capture: none found

#### Acceptance criteria
- [ ] A successful private request writes no token to the logs
- [ ] A rejected (401) request logs its diagnostics without the raw token, email or subject
- [ ] An automated test covers both by capturing log output

#### Recommendation for their skills/agents
Have the testing skill require a log assertion for every path that handles a credential.

---

### Finding 3

**Title:** Add tests for the web profile picture upload
**Severity:** P2 | **Area:** profile picture | **Milestone:** Milestone 4 | **Reviewing team:** The Missing Piece
**Parent:** #39 | **Related:** #67

#### Description
Filed by reviewing team The Missing Piece.

The web client's picture upload has no automated test. A break in forwarding, error display, antiforgery or sign-in protection would not be caught. API-level upload tests exist but don't exercise this path.

#### Evidence
- `src/HomeServiceBookingPlatform.Client/Controllers/UserController.cs:21-50`
- `tests/HomeServiceBookingPlatform.Api.Tests/MyProfileSessionClientTests.cs:15-65`: GET requests only

#### Acceptance criteria
- [ ] A signed-in upload with a valid antiforgery token forwards the file and shows success
- [ ] A rejected file shows an error; a missing antiforgery token or signed-out session makes no API call
- [ ] An automated test covers both

#### Recommendation for their skills/agents
Require tests for every state-changing client action, not only page loads.

---

### Finding 4

**Title:** Require an authorization decision and test for every endpoint in agent guidance
**Severity:** P2 | **Area:** agent guidance | **Milestone:** Milestone 4 | **Reviewing team:** The Missing Piece
**Parent:** #39

#### Description
Filed by reviewing team The Missing Piece.

The endpoint skill says to check authorization only where it is already implemented. An agent following it would not flag a new endpoint that should be protected but isn't. The API agent doesn't require a named policy, and the review agent has no specific check for a missing authorization test.

#### Evidence
- `.github/skills/api-endpoints/SKILL.md:37-45` (line 41)
- `.github/agents/api-service.agent.md:38-61`
- `.github/agents/code-review.agent.md:10-18`

#### Acceptance criteria
- [ ] Guidance requires every endpoint to have a named policy or an explicit public marking
- [ ] Guidance requires the review agent to report an endpoint with no decision or no authorization test
- [ ] An automated test covers both: protected endpoints reject unauthorized callers, and an endpoint without an explicit decision fails the check

#### Recommendation for their skills/agents
Replace the "only where implemented" wording with the requirement above.

---

### Finding 6

**Title:** Update documentation that says public user lookups return email
**Severity:** P3 | **Area:** agent guidance | **Milestone:** Milestone 4 | **Reviewing team:** The Missing Piece
**Parent:** #39

#### Description
Filed by reviewing team The Missing Piece.

The API returns only `id` and `name`, but two documents still describe email in public lookups. Their skills direct agents to read these documents, so an agent or developer could reintroduce email exposure.

#### Evidence
- `docs/contracts.md:27, 104, 108`
- `docs/security.md:122`
- `src/User.Api/Contracts/UserContracts.cs:18-19`

#### Acceptance criteria
- [ ] Documented public lookup responses and examples match the API
- [ ] No document says anonymous callers receive email
- [ ] An automated test covers both: public responses contain the documented fields and no email

#### Recommendation for their skills/agents
When a response contract changes, require updating its documentation in the same change.

---

### Finding 9

**Title:** Reject identity mappings that give two sign-ins the same user ID
**Severity:** P3 | **Area:** authorization | **Milestone:** Milestone 4 | **Reviewing team:** The Missing Piece
**Parent:** #39 | **Related:** #40 (shared profile identity resolution)

#### Description
Filed by reviewing team The Missing Piece.

Startup rejects duplicate issuer/subject pairs but not two pairs that point to the same user ID. A configuration typo would let one customer read and replace another's private profile and picture. This requires a misconfiguration; a caller can't trigger it. If several sign-ins per profile are intended, that should be stated instead.

#### Evidence
- `src/HomeServiceBookingPlatform.ApiSecurity/Identity/CustomerIdentityRegistration.cs:14-23`
- `tests/ApiSecurity.UnitTests/CustomerIdentityRegistrationTests.cs:58, 99`: no same-user-ID case

#### Acceptance criteria
- [ ] Mappings with distinct user IDs start successfully
- [ ] Two different sign-ins mapped to one user ID stop startup, unless explicitly documented as allowed
- [ ] An automated test covers both

#### Recommendation for their skills/agents
None.

---

### Finding 12

**Title:** Move the picture workflow from the controller into the application service
**Severity:** P3 | **Area:** layering | **Milestone:** Milestone 4 | **Reviewing team:** The Missing Piece
**Parent:** #39

#### Description
Filed by reviewing team The Missing Piece.

The picture endpoints call the data store directly, and the upload action coordinates size checks, validation and saving. Other profile operations go through the application service. This makes the upload rules harder to test and reuse without HTTP.

#### Evidence
- `src/User.Api/Controllers/UserController.cs:20-35, 54-106`

#### Acceptance criteria
- [ ] Valid uploads and reads behave as before, with coordination in the application service
- [ ] Invalid uploads still return 400 and leave the saved picture unchanged
- [ ] An automated test covers both

#### Recommendation for their skills/agents
Have the review agent report controllers that call data stores directly.

---

### Finding 13

**Title:** Match each agent's tool list to its stated role
**Severity:** P3 | **Area:** agent guidance | **Milestone:** Milestone 4 | **Reviewing team:** The Missing Piece
**Parent:** #39

#### Description
Filed by reviewing team The Missing Piece.

The review agent is called read-only but has no tool restriction. The domain and testing agents must build or run tests but have no tool for running commands. A reviewer could edit files, and the other two can't produce the validation evidence they require.

#### Evidence
- `.github/agents/code-review.agent.md:1-8`
- `.github/agents/domain-dev.agent.md:4, 46-50`
- `.github/agents/testing.agent.md:4, 35`

#### Acceptance criteria
- [ ] The domain and testing agents can run their required build and test commands
- [ ] The review agent cannot edit files
- [ ] A reviewer confirms each agent's declared tools match its stated role

#### Recommendation for their skills/agents
Declare an explicit tool list for every agent.

---

### Finding 14

**Title:** Align the persistence skill with the single migration owner
**Severity:** P3 | **Area:** agent guidance | **Milestone:** Milestone 4 | **Reviewing team:** The Missing Piece
**Parent:** #39

#### Description
Filed by reviewing team The Missing Piece.

The persistence skill lists a `Migrations/` folder as required structure for the User and Provider data projects. The architecture says only the original host owns migrations. An agent could create a second migration history against the shared database.

#### Evidence
- `.github/skills/user-provider-persistence/SKILL.md:22-27`
- `docs/architecture.md:58-62`

#### Acceptance criteria
- [ ] The skill directs schema changes to the single migration owner
- [ ] The skill forbids migrations in the service data projects
- [ ] An automated test covers both: migrations exist only in the owning project

#### Recommendation for their skills/agents
Link the skill to the migration ownership section.

---

### Evidence comment for existing #63 (finding 8)

> Review evidence from The Missing Piece, `milestone-4` at `1ec5c23`.
>
> A non-multipart picture upload from a valid customer was recorded as 403 (`docs/user-api-test-evidence.md:32, 41`; `docs/user-api-contract.md:124-128`). We did not reproduce it.
>
> **Possible cause (unverified, from code inspection):** `[Consumes("multipart/form-data")]` (`src/User.Api/Controllers/UserController.cs:72`) may route the request to the framework's 415 endpoint, which then falls under the manager-only fallback policy (`src/HomeServiceBookingPlatform.ApiSecurity/WorkspaceApiSecurity.cs:85-86`).
>
> Suggested acceptance criteria:
> - [ ] A valid multipart upload from a mapped customer still returns 204
> - [ ] A non-multipart upload from a mapped customer returns 415 and leaves the saved picture unchanged
> - [ ] An automated test covers both

### Evidence comment for existing #59 (rejected finding 7)

> Review evidence from The Missing Piece: confirmed by inspection at `1ec5c23` that `UserController.GetMyPicture` (`src/User.Api/Controllers/UserController.cs:54-68`) sets no `Cache-Control` header.

### Evidence comment for existing #64 (rejected finding 10)

> Review evidence from The Missing Piece: confirmed by inspection at `1ec5c23` that `UserController.PutMyPicture` (`src/User.Api/Controllers/UserController.cs:70-106`) declares no request size limit of its own. Not tested against Kestrel.

## Findings considered and rejected

| Finding | Reason |
|---|---|
| 5: `Booking.Api` has no tracked connection string | Setup is documented: `docs/integration.md:186` says to configure `ConnectionStrings:ApplicationDatabase` through the approved local secret mechanism |
| 7: private picture response sets no `Cache-Control` | Already tracked by #59 |
| 10: picture upload has no request size limit of its own | Already tracked by #64 |
| 11: no test that a 500 response body hides internal details | Low value; already tracked by #60 |
| Reading or replacing another user's picture by changing an ID | Private routes take no ID; isolation and cross-device tests exist |
| Weak JWT validation | Signature, issuer, audience and lifetime checks are configured, with negative tests |
| Missing image format or size checks | The image is decoded, matched to its declared type, and limited in bytes and dimensions, with tests |
| Committed secrets | No matches in tracked configuration; the one `Password=` history hit checked is test data |
| Anonymous user directory exposes names | Documented as a deliberate classroom decision |
| Booking read/create lack the account-separation rule | The code comment limits that rule to status and provider flows; reads stay owner-scoped |
| Web picture proxy has no `nosniff` or type allowlist | The API stores only decoded PNG/JPEG; their docs list the gap |
| Simultaneous first uploads can fail one request | Documented; the saved picture stays intact |
| Picture metadata is kept | Pictures are served only to their owner |
| Domain or client layering violations | Domain projects have no EF Core or ASP.NET Core references; the client references no backend project |

## Skill/agent updates for our repo

### Finding 2: log check

`.github/skills/testing/SKILL.md`, new section before "Done when":

```diff
 | Endpoint marked `[AllowAnonymous]`, no token | 2xx |
 
+## Required log check (any code that handles a token or credential)
+- Capture log output on the success path and the rejected path.
+- Assert it contains no raw token, password, email, or subject identifier.
+
 ## Done when
```

### Finding 4: no change needed

`api-service.agent.md` already requires named policies and explicit marking of public endpoints. `code-review.agent.md` (checks 5 and 7) and the testing skill's auth matrix cover review and tests. `api.agent.md` has no such rule, but it is treated as obsolete: it covers `FinalProject/Controllers` and `FinalProject/Services`, which do not exist.

### Finding 13: domain agent tools

`.github/agents/domain-dev.agent.md`, front matter:

```diff
-tools: [read, edit, search]
+tools: [read, edit, search, execute]
```

### Finding 15: culture independence

`.github/skills/testing/SKILL.md`, new section before "Done when", after the log check section:

```diff
+## Culture independence
+- Parse numeric and date limits written as text with the invariant culture.
+- Test numeric and date validation under a comma-decimal culture as well as the default.
+
 ## Done when
```

### Cleanup note for our team (separate from this review)

- Our `.github/agents` folder has duplicate API, data and frontend agents (`api` and `api-service`, `data` and `data-persistence`, `frontend` and `frontend-dev`).
- The `api`, `data` and `frontend` agents and the `r-piv` skill describe a single `FinalProject` layout, which differs from the layered layout in `copilot-instructions.md`.
- `r-piv` refers to `skills/ai-sdlc.md`. That file is in the repository root `skills/` folder, not under `.github/skills/`.

## Confirmation

Findings confirmed by: Mariya Benlazrek

## Submission checklist

- [ ] Branch `feature/milestone-4-part-2-review` created in our repository
- [ ] Review record committed (`Docs/reviews/milestone-4-part-2-review.md`)
- [ ] Guidance updates committed
- [ ] Work items filed or handed to the owning team, and status links updated
- [ ] Evidence comments added to #63, #59 and #64
- [ ] Pull request opened to the integration branch
- [ ] Pull request link submitted on Lea