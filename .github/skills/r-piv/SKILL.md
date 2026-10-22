---
name: r-piv
description: >-
  Runs Research, Plan, Implement, Validate for FinalProject. Use when the user
  asks for a feature, bug fix, or extension of the API, data layer, or frontend.
---

# R-PIV for FinalProject

Repeat this loop for one small change. The human approves Research and the plan before any edit. Do not skip ahead. Do not commit, push, or open a pull request unless the human asks.

This is the four-phase form of the loop in `skills/ai-sdlc.md`. It does not create GitHub issues or use the GitHub MCP server.

Stay inside the active agent's layer:

- `data` — `FinalProject/Repositories`, and a future EF Core Unit of Work when the task asks for a database. Also repository registrations in `Program.cs`.
- `api` — `FinalProject/Controllers`, `FinalProject/Services`, and service registrations in `Program.cs`.
- `frontend` — UI only, and only when the task asks for a frontend.

If the approved plan needs another layer, stop and name the agent that should take the next slice. Cross-layer order is data, then API, then frontend. Each agent validates its own slice before the handoff.

## 1. Research

Read the request and the relevant files. Restate the behavior, inputs, outputs, constraints, existing files, and any blocker. Name which layer this slice belongs to.

Do not write a plan. Do not edit files. Wait for the human to confirm.

## 2. Plan

Produce an ordered plan for this layer only:

- Files to add or change.
- How records are found and stored.
- How invalid input and missing records are handled.
- The build and test steps.

Wait for adjustments. Do not edit files until the human approves the plan.

## 3. Implement

Complete one slice at a time. For each slice, name the files and the behavior, wait for approval, edit only those files, run `dotnet build`, and stop.

Within this agent's layer, use this order:

1. The layer's production code.
2. Tests for that behavior, only after the behavior above is approved.

Data slices use an interface and an in-memory implementation, including one seeded id when a not-found result is required. Switch to a generic repository, specific repositories, a Unit of Work, and Entity Framework Core only when the task asks for a database.

Do not commit during a slice.

## 4. Validate

Run `dotnet build` and `dotnet test`. Cover the new behavior, including success, listing, invalid input, and a missing record when the behavior has those cases. While storage is in-memory, use a fresh repository instance inside each test. Report the pass count.

If the build or tests fail, fix only the files in this slice and run them again. Then stop, or hand off to the next layer's agent.
