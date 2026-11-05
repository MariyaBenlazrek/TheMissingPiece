---
name: testing
description: >-
  Test conventions for the layered services: xUnit unit tests for Domain and
  WebApplicationFactory integration tests for API auth and endpoints. Use when
  writing or reviewing tests.
---

# Testing skill

## Unit tests (`tests/*.UnitTests`)
- xUnit, no mocks of Domain types. One behavior per test, named `Method_Condition_Result`.
- Cover invalid input, boundaries, and invariants, not only the happy path.

## Integration tests (`tests/*.IntegrationTests`)
- Use `WebApplicationFactory<Program>`; expose `public partial class Program {}` in the Api project.
- Replace the database with an isolated in-memory/SQLite instance per test.
- Mint test JWTs with a test-only symmetric key injected via `ConfigureTestServices` /
  `JwtBearerOptions`; the key never appears in production config.

## Required auth matrix (per protected endpoint)
| Case | Expected |
|---|---|
| No bearer token | 401 |
| Malformed / expired / wrong-issuer / wrong-audience token | 401 |
| Valid token, missing required scope | 403 |
| Valid token, required scope | 2xx |
| Valid token with a different scope (read vs write) | 403 |
| Endpoint marked `[AllowAnonymous]`, no token | 2xx |

## Done when
`dotnet build` and `dotnet test` report zero errors and zero warnings.
