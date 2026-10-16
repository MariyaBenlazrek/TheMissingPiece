---
name: ai-sdlc
description: >-
  Runs the issue-driven Research, Plan, Implement, Validate loop for this
  repository with GitHub Copilot and the GitHub MCP server. Use when the user
  asks to extend FinalProject, follow the AI SDLC, prime an issue, write an
  implementation plan, or open a reviewed pull request.
---

# AI SDLC for FinalProject

Repeat this loop for one small extension of the existing API. The human approves every checkpoint. Do not skip ahead.

Repository: `MariyaBenlazrek/FinalProjectWeb2`. Base branch: `master`.

## 1. Connect

Confirm the GitHub MCP server `io.github.github/github-mcp-server` is running and points at `https://api.githubcopilot.com/mcp/`. The configuration must not contain a personal access token. Prove the connection by listing issues and naming this repository. Change nothing.

## 2. Issue

Work on a feature branch created from `master`. In a new Agent chat, draft the issue in chat first. Include the desired behavior, inputs, outputs, constraints, out of scope, and how to verify it. Wait for the human to edit and approve it. Create the issue only after that approval, then return the issue number and URL.

## 3. Triage

In a new Agent chat, read the issue and search existing issues and code. Report related issues, related files, whether it duplicates existing work, and whether it conflicts. Post that note as an issue comment. Do not edit files.

## 4. Interview

In a new Agent chat, read the issue and the relevant files. Restate the behavior, inputs, outputs, constraints, existing files, and any blocker. Wait for the human to confirm. Do not write a plan or edit files.

## 5. Plan

In a new Agent chat, produce an ordered plan: files to add or change, how records are found and stored, how invalid input and missing records are handled, and the build and test steps. Wait for adjustments. Post the approved plan as a comment on the issue. Do not edit files.

## 6. Implement

Stay in one Agent chat and complete one slice at a time. For each slice, name the files and behavior, wait for approval, edit only those files, run `dotnet build`, and stop.

Use this order:

1. Repository interfaces and in-memory implementations, including one seeded id when a not-found result is required.
2. The service that owns validation, lookup, server-generated ids and timestamps, and persistence.
3. The controller and singleton registrations in `Program.cs`.
4. Tests, only after the behavior above is approved.

Do not commit or open a pull request during a slice.

## 7. Validate

Run `dotnet build` and `dotnet test`. If no test project exists, say so, then add `FinalProject.Tests` to `FinalProject.slnx` and cover the new behavior, including success, listing, invalid input, and a missing record. Use a fresh in-memory repository pair inside each test. Report the pass count.

## 8. Pull request and review

Commit the approved files, push the feature branch, and open a pull request into `master` that links the issue. Do not merge.

In a new Agent chat, review the diff. Post a comment that lists each finding as fixed or deferred. When the required behavior is correct, still record the accepted limits, such as in-memory storage, empty error bodies, and behavior the issue left out of scope.

## 9. Reflection

Ask the human to write 100 to 150 words on what the loop got right, what failed, and what they had to judge. Do not invent that reflection.
