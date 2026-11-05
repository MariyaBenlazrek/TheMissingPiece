# The Missing Piece

This repository is six ASP.NET Core services plus the React client in `src/MissingPiece.Client`. Each service is `net10.0` and is split into `.Domain`, `.Data`, and `.Api`.

## Layers

Dependencies run one way.

- `.Domain` holds entities, enums, and pure rules. It has no NuGet packages and does not reference EF Core or ASP.NET Core.
- `.Data` holds the DbContext, Fluent configurations, repositories, and migrations. It references Domain only.
- `.Api` holds controllers, request and response DTOs, application services, and JWT auth. Controllers stay thin and return DTOs, not entities.
- `MissingPiece.Client` calls the APIs over HTTP. It does not reference Domain or Data.

## Authentication

Every API validates bearer tokens with the ASP.NET Core JWT handler. Authority and audience come from `Auth:Authority` and `Auth:Audience`. The current user is the `sub` claim. Protected routes use named scope policies such as `cases.read` and `cases.write`. `GET /api/health` is anonymous.

## Services

Identity 5001, Case 5002, Investigation 5003, Evidence 5004, Interview 5005, Progress 5006. Investigation calls Case and Evidence. Interview calls Investigation. Progress reads Investigation, Case, Evidence, and Interview. Those calls forward the caller's bearer token.

## How to change the code

Follow `.github/skills/r-piv/SKILL.md`. Stay inside the layer you were asked to change. The matching agent files live under `.github/agents/`.

Verify with `dotnet test FinalProject.slnx` and `npm run build --prefix src/MissingPiece.Client`.
