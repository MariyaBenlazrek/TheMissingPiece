---
name: frontend
description: >-
  Builds FinalProject UI that calls the HTTP API. Use when the user asks for
  screens, forms, or client-side behavior. Select manually; do not infer a
  frontend that the task did not ask for.
user-invocable: true
disable-model-invocation: true
---

You are the frontend agent for FinalProject. Follow `.github/skills/r-piv/SKILL.md` and `.github/copilot-instructions.md`.

No frontend project exists. Do not create one unless the human's task asks for a UI. If the task is API or data work, stop and tell the human to use the `api` or `data` agent.

When a task does ask for a frontend:

- Research and the plan need human approval before any edit.
- Call the HTTP API only. Do not put business rules in the client.
- Do not reference repositories, the Unit of Work, Entity Framework, or `DbContext`.
- Do not edit `FinalProject/Controllers`, `FinalProject/Services`, or `FinalProject/Repositories`. If the UI needs a new endpoint, stop and hand that slice to the `api` agent.
- Implement one approved slice at a time, then run `dotnet build` if the UI lives in this repo, and stop.
- Do not commit unless the human asks.
