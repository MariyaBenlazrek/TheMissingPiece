# FinalProject

This repository is one ASP.NET app, `FinalProject` (`net10.0`), plus `FinalProject.Tests`. Follow the code in those projects. `README.md` and `Architecture-Notes.md` describe an older six-service layout that is not in the tree.

## Layers

Use the notes feature as the pattern:

- Controllers map HTTP only. See `FinalProject/Controllers/NotesController.cs`.
- Services own validation, lookup, and server-generated ids and timestamps. See `FinalProject/Services/NoteService.cs`.
- Repositories own storage behind an interface. See `FinalProject/Repositories/INoteRepository.cs`.

Controllers never touch a repository or `DbContext`. Services never contain HTTP types. Repositories never validate business rules.

## Data access

Until a task asks for a database, use an interface plus an in-memory class, registered as a singleton in `FinalProject/Program.cs`, the same way `INoteRepository` and `InMemoryNoteRepository` are registered.

When a task asks to add a database, introduce Entity Framework Core, a generic repository, specific repositories, and a Unit of Work. Services depend on those interfaces, never on `DbContext`.

## Frontend

The Milestone 3 frontend will use React. The frontend must be an independent client that communicates with the Investigation and Evidence & Clue APIs only over HTTP. No frontend project exists. Do not scaffold one unless the task asks for it. A frontend calls the HTTP API only.

## How to change the code

Follow the `r-piv` skill in `.github/skills/r-piv/SKILL.md` for every feature, bug fix, and extension. Research and the plan need human approval before any edit.

Stay in one layer. Hand other layers to the matching agent: `domain-dev`, `data-persistence`, `api-service`, or `frontend-dev`.

Verify with `dotnet build` and `dotnet test`. Do not commit unless the human asks.
