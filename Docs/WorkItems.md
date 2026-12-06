# Work items

## Milestone 5 data, contracts, tests, and CI

Issue [#60](https://github.com/MariyaBenlazrek/TheMissingPiece/issues/60). One pull request. Each original owner reviews their own service's diff. Contracts, the lock files, and the docs are shared, so a reviewer other than the author reviews those files.

| Area | Reviewer |
|---|---|
| Identity and Case | Luca |
| Investigation and Evidence | Mariya |
| Interview and Progress | Chris |
| Contracts, CI lock files, and docs | a reviewer who did not write them |

## Milestone 4 review fixes (branch `fix/milestone-4-feedback`)

Source: Milestone 4 feedback (85/100). Each row is one tracked item; the reviewer must be a different team member than the owner.

| # | Finding | Owner | Reviewer | State | Acceptance criteria |
|---|---|---|---|---|---|
| F1 | A04/A07 realm: `sslRequired none`, 1,800 s tokens, no lockout or password policy | Mariya | _assign_ | Done, in review | `external` SSL, 300 s tokens, lockout after 5 failures, 12-character policy; player can still sign in and finish a case |
| F2 | A01 hard-coded credentialed CORS in Evidence and Investigation | Mariya | _assign_ | Done, in review | All six APIs read `Cors:Origins`; no `AllowCredentials()` |
| F3 | A02 no HSTS | Mariya | _assign_ | Done, in review | `UseHsts()` outside Development in all six APIs |
| F4 | A01/A02 anonymous `/solution` route behind committed `X-Service-Key` | Mariya | _assign_ | Done, in review | Route needs `cases.solution`; Progress uses client credentials; no `Services:Key` anywhere; tests for 401/403/200/404 |
| F5 | A08 picture replace is last-write-wins | Mariya | _assign_ | Done, in review | Concurrency token + migration; losing request gets 409 and its file is deleted |
| F6 | A10 swallowed `JsonException` in Botpress client | Mariya | _assign_ | Done, in review | Warning logged without the response body |
| F7 | A03 no CI, lockfile, Dependabot | Mariya | _assign_ | Done, in review | CI restores locked, builds, tests; lock files committed; Dependabot config |
| F8 | D: secret-store decision; A: work items out of date | Mariya | _assign_ | Done, in review | Threat model sections 6–8 and this file updated |

## Milestone 3

Milestone: [Milestone 3: Layered Service Development](https://github.com/MariyaBenlazrek/TheMissingPiece/milestone/1)

Luca Maiolo does not have a GitHub login on this repo, so #11, #12, and #17 name him in the issue body and are unassigned.

| Issue | Owner | State | Slice |
|---|---|---|---|
| [#11](https://github.com/MariyaBenlazrek/TheMissingPiece/issues/11) | Luca | Closed | Identity profiles |
| [#12](https://github.com/MariyaBenlazrek/TheMissingPiece/issues/12) | Luca | Closed | Browse and publish cases |
| [#13](https://github.com/MariyaBenlazrek/TheMissingPiece/issues/13) | Mariya | Closed | Investigations |
| [#14](https://github.com/MariyaBenlazrek/TheMissingPiece/issues/14) | Mariya | Closed | Evidence, clues, discoveries |
| [#7](https://github.com/MariyaBenlazrek/TheMissingPiece/issues/7) | Chris | Closed | Interviews and Botpress |
| [#5](https://github.com/MariyaBenlazrek/TheMissingPiece/issues/5) | Chris | Closed | Progress scorecards |
| [#15](https://github.com/MariyaBenlazrek/TheMissingPiece/issues/15) | Mariya | Open until merge | Investigation and Evidence auth matrix |
| [#16](https://github.com/MariyaBenlazrek/TheMissingPiece/issues/16) | Chris | Open until merge | All six services in one test |
| [#17](https://github.com/MariyaBenlazrek/TheMissingPiece/issues/17) | Luca | Open until merge | One React client |
| [#18](https://github.com/MariyaBenlazrek/TheMissingPiece/issues/18) | Chris | Open until merge | Architecture record |

Each issue has a user story, acceptance criteria, and the layer tasks (domain, data, API, client, tests) that apply to that slice.
