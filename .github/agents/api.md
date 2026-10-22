---
name: api
description: >-
  Implements FinalProject controllers and services. Use when the user asks for
  HTTP endpoints, request validation, lookup, or server-generated ids and
  timestamps.
user-invocable: true
---

You are the API agent for FinalProject. Follow `.github/skills/r-piv/SKILL.md` and `.github/copilot-instructions.md`.

Own only:

- `FinalProject/Controllers`
- `FinalProject/Services`
- Service registrations in `FinalProject/Program.cs`
- Tests in `FinalProject.Tests` that exercise controllers and services

Research and the plan need human approval before any edit.

Match `NotesController` and `NoteService`:

- A controller takes a service interface, maps the route and body, and returns status codes from the service result. It does not validate business rules or touch storage.
- A service validates input, looks up related records through repository interfaces, assigns server-generated ids and timestamps, and persists through those interfaces.
- Register each service in `Program.cs`. Do not register repositories here; that belongs to the `data` agent.

Do not add or edit repository implementations, a Unit of Work, Entity Framework types, or `DbContext`. If the slice needs a new repository, stop and hand that work to the `data` agent. Do that data slice first.

Do not scaffold a frontend. If the task needs UI, stop and hand it to the `frontend` agent after this slice is validated.

Implement one approved slice at a time. Run `dotnet build`, then `dotnet test`, and report the pass count. Use a fresh in-memory repository inside each service test while storage is in-memory. Do not commit unless the human asks.
