## Milestone 3: Architecture and Reflection

Team: Luca, Mariya, Chris. Project: *The Missing Piece*, a murder-mystery game built as six services and one React client. This report covers the layered architecture, how the work was split, how the custom agents helped, and how well the human gates worked.

### 1. Layered architecture and frontend integration

The main solution contains six sets of .Domain, .Data and .Api projects under src/ (Identity, Case, Investigation, Interview, Evidence &amp; Clue, Case Progress / Scoring), one shared React client, and test projects under tests/:

src/ServiceName.Domain    entities, enums, exceptions, pure rules  
src/ServiceName.Data      DbContext, EF configurations, migrations, repositories  
src/ServiceName.Api       controllers, DTOs, application services, Program.cs  
src/MissingPiece.Client   one shared React client for all services  
tests/                    unit and integration tests

Dependencies run one way: Domain &lt;- Data &lt;- Api. Domain has no EF Core or ASP.NET references, so its rules can be unit tested in memory.

**Domain.** Entities enforce their own invariants. In the Investigation service, SubmitAccusation allows one accusation per investigation, only while it is in progress, and requires a non-empty suspect id and a valid motive. It then moves the investigation to Completed. The timestamp is passed in rather than read from the clock, so tests can fix the time. The domain checks that the suspect id is not empty. It does not check that the suspect exists. Failures are typed domain exceptions.

**Data.** EF Core configurations and migrations live here, with a unique index on (UserId, CaseId) and a concurrency token on the investigation. Repositories translate concurrency conflicts and confirmed duplicate investigations into domain exceptions and rethrow other database errors.

**Api.** Controllers read the request, call an application service and return a status code. The application service checks ownership and verifies the case, and a single exception handler maps typed exceptions to HTTP codes (400, 404, 409, 503).

**Security.** Each API is a resource server using the ASP.NET Core JWT bearer handler. Authority and audience come from configuration, and no secrets are committed. Named policies investigations.read and investigations.write check the scope or scp claims (space-separated values are split), and a fallback policy requires authentication everywhere except explicit public endpoints. The user id always comes from the validated sub claim, never the request body, and another user's investigation returns 404.

| **Endpoint**                                                       | **Policy**           |
|--------------------------------------------------------------------|----------------------|
| GET /api/investigations, GET /api/investigations/{id}              | investigations.read  |
| POST /api/investigations, POST /api/investigations/{id}/accusation | investigations.write |
| public endpoints (e.g. health)                                     | none                 |

**Cross-service calls and events.** Services never share a database. Investigation verifies a case by calling Luca's Case service over HTTP. There is no message broker in this milestone, so the Investigation API does not publish an accusation event. The accusation is recorded in the Investigation service, and event-driven updates to the Scoring service are future work. The Evidence &amp; Clue service owns and stores evidence, clues and discovery records, and the Investigation API reads the discoveries from Evidence when it returns investigation details.

**Frontend.** The client is a single React app (src/MissingPiece.Client). It signs users in with OIDC, using the authorization code flow with PKCE, and keeps its user store in sessionStorage (not in memory). It covers case, investigation, profile, evidence, interview and scorecard flows. It talks to the services only over HTTP using the public DTOs and never references Data or Domain.

### 2. How the work was divided

| **Member**   | **Services**                                          | **Depends on**                                 |
|--------------|-------------------------------------------------------|------------------------------------------------|
| Luca         | Identity & User, Case; client shell                   | Provides tokens and the Case API to the others |
| Mariya       | Investigation, Evidence & Clue                        | Luca (case lookup, token settings)             |
| Chris        | Interview, Case Progress / Scoring; later UI overhaul | Mariya (investigation and evidence data)       |

Each member owns whole services from Domain to Api. The frontend was a shared client rather than per-member views: Luca built the shell, and Chris later contributed a UI overhaul. Mariya attempted to generate frontend screens for her services with the agent but was not able to, so her work in this milestone was the backend services. Work was tracked through GitHub issues and pull requests.

Dependencies on Luca's services were isolated so work was not blocked while his endpoints were unfinished: the case lookup sits behind an interface that tests can fake, and the JWT settings are configuration values. Integration tests sign their own tokens with a test key.

### 3. How the agents helped, and where they needed correction

**What helped.** The Research, Plan, Implement, Validate (R-PIV) loop made the agent summarize the existing code before changing it, and splitting work by layer (Domain, then Data, then Api) kept each pass small enough to review. The agents produced scaffolding, DTO and exception boilerplate, test setups and a first draft of the auth configuration quickly.

**Agent files.** The original api, data and frontend agent files still refer to the course template (FinalProject/...) and are limited to those folders. The newer service-specific agents sit alongside them in .github/agents/. The template-era agents were not usable for this layout without updating their paths and scope.

**What needed manual correction** (observed during the R-PIV sessions; these are in the session logs, not in the repository):

- The agent reported "0 warnings" from an incremental build that had recompiled nothing. A clean, no-incremental build showed warnings, including NU1903 for Microsoft.OpenApi.
- It produced code that would not compile or run: a nonexistent SetFallbackPolicy overload, ReadAsAsync instead of ReadFromJsonAsync, and a [Timestamp] row version that SQLite does not generate.
- It matched errors by message text and ordered checks so that "already accused" could never be thrown.
- It marked its own plan "approved." Approval stayed with a person.

### 4. Effectiveness of the human gates

**Gate 1 (research and plan review) caught the most defects.** Reviewing the agent's research and plan caught these before the code existed (from the session logs):

- The first research covered only CRUD and let the request body supply UserId, which would let a client act as any user.
- A "list by user id" endpoint would have exposed every user's investigations. We replaced it with a list for the token's user plus ownership checks.
- The scope check used exact claim matching, which fails for tokens carrying several space-separated scopes.
- The Evidence &amp; Clue contract was ambiguous about which service owns discovered evidence. It was settled with Evidence &amp; Clue owning and storing the discovery records, and the Investigation API reading them when it returns investigation details.
- The duplicate check was a race that only a unique index can close.

**Gate 2 (running the code and reading the diff).** The milestone pull request records 13 platform tests, 19 Investigation integration tests and 23 Evidence integration tests passing, plus a successful React build. These are the counts called out in the PR, not necessarily the total test count for the solution. The PR also records the NU1903 warning for Microsoft.OpenApi, so the zero-warnings goal was not fully met. Signed-in browser testing was not completed, because the Keycloak identity server was not running.

**Gate 3 (peer review).** Mariya approved the milestone pull request. The Copilot review did not run because of a quota failure, and no Code Review agent findings were recorded.

**Lessons.** Gate 1 was where review was cheapest, so we asked for the full plan (files, changes, tests) rather than summaries. The agents' own status claims were not reliable evidence, so we checked raw build and test output. Gates 2 and 3 left less written evidence than Gate 1, and a stronger process would record a checklist result in every pull request.
