# Allocatr.KNU

A system that matches students with thesis and course-work supervisors.
- Backend: .NET Clean Architecture (`src/backend`).
- Frontend: Angular SPA (`src/frontend`), built into `src/backend/src/Web.Api/wwwroot`.

Before any task, read [`docs/ImplementationPlan.md`](docs/ImplementationPlan.md) (decisions, workflow, backlog) and [`docs/API.md`](docs/API.md) (HTTP contract).

## Communication
- Keep answers concise: lead with the result, no filler, no restating the task.

## Workflow
- One Linear issue (team `ALL`) = one git worktree + branch (use Linear's branch name) = one PR to `main`. Never commit to `main` directly.
- Keep `docs/API.md` and `docs/ImplementationPlan.md` in sync with the code, in the same PR.

## Backend: Clean Architecture
- Follow the skills in [`src/backend/.claude/skills/`](src/backend/.claude/skills/) for every change:
  - `add-entity`: domain entities
  - `add-feature`: use-case slices and endpoints
  - `add-tests`: tests
  - `ca-review`: self-review before opening a PR
- Dependencies point inward only: `Web.Api → Infrastructure → Application → Domain → SharedKernel`. Domain and Application never reference EF Core, ASP.NET or Infrastructure types. The architecture tests enforce this.
- Use cases are vertical slices: a command/query + handler + validator + endpoint. No MediatR.
- Expected failures are returned as `Result` with an `Error` from the feature's `XxxErrors` catalog. Never throw them as exceptions.

## Validation
- Validate every command's input with a **FluentValidation** validator: required fields, lengths, ranges, formats, enum values, collection sizes. Never skip a validator to keep code short.
- Business rules that depend on state (slots, stage windows, ownership, invariants) belong in domain methods or handlers and return `Result` errors. They don't belong in validators.

## Testing (mandatory)
- All code must be covered by unit tests:
  - **Domain**: every invariant method; success and each failure.
  - **Handlers**: the happy path plus one test per failure path.
  - **Validators**: one failing test per rule plus a fully valid case.
  - **Frontend**: a spec per component, service and guard.
- Add integration tests for new endpoints, as described in the `add-tests` skill.
- Before opening or merging a PR, all of these must pass:
  ```bash
  cd src/backend && dotnet build && dotnet test   # architecture + unit (+ integration; needs Docker)
  cd src/frontend && npm run build && npm test -- --watch=false
  ```
  Don't open a PR with failing or skipped tests. If you can't run a suite, say so in the PR.

## Secrets & configuration
- Every password, key, token or connection string goes in `src/backend/.env` (git-ignored). Never put one in `appsettings*.json`, code, `docker-compose*.yml` or tests.
- When you add a new secret, add it to [`src/backend/template.env`](src/backend/template.env) with a placeholder value and a short comment, in the same PR.
- Use ASP.NET env-var keys (`Section__Key`). `Web.Api` loads `.env` on start (DotNetEnv), and docker compose reads it too.
- Tests never need `.env`: generate throwaway values (e.g. `Guid.NewGuid()`) in the test fixtures.

## Code style
- Prefer **KISS** and **DRY**:
  - Choose the simplest design that satisfies the task, without speculative abstractions, layers or options.
  - Extract shared logic once it repeats; reuse the existing helpers in `SharedKernel`, `Application/Abstractions` and `Web.Api/Extensions`.
- Simplicity never justifies dropping validation, authorization checks or tests.
