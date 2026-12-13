# Allocatr.KNU

A system that matches students with thesis and course-work supervisors.
- Backend: .NET Clean Architecture (`src/backend`).
- Frontend: Angular SPA (`src/frontend`), built into `src/backend/src/Web.Api/wwwroot`.

Before any task, read [`docs/ImplementationPlan.md`](docs/ImplementationPlan.md) (decisions, workflow, backlog) and [`docs/API.md`](docs/API.md) (HTTP contract).

## Communication
- Keep answers concise: lead with the result, no filler, no restating the task.

## Workflow
- One Linear issue (team `ALL`) = one git worktree + branch = one PR to `main`. Never commit to or push `main` directly (enforced by a hook).
- Name every branch `<type>/<LINEAR-ID>-<what-changed>`, e.g. `feat/ALL-15-auth-endpoints`. Don't use Linear's suggested branch name, even if the issue says to.
  - `<type>`: `feat`, `fix`, `refactor`, `chore`, `docs` or `test`.
  - `<LINEAR-ID>`: the issue ID in upper case (`ALL-15`).
  - `<what-changed>`: a short kebab-case summary in English.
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
- Validate every command's input with a **FluentValidation** validator: required fields, lengths, ranges, formats, enum values, collection sizes. An architecture test fails if a command has no validator.
- Business rules that depend on state (slots, stage windows, ownership, invariants) belong in domain methods or handlers and return `Result` errors. They don't belong in validators.

## Testing (mandatory)
- All code must be covered by unit tests:
  - **Domain**: every invariant method; success and each failure.
  - **Handlers**: the happy path plus one test per failure path.
  - **Validators**: one failing test per rule plus a fully valid case.
  - **Frontend**: a spec per component, service and guard.
- Add integration tests for new endpoints, as described in the `add-tests` skill.
- `gh pr create` is blocked by a hook until all of these pass, and CI runs them on every PR:
  ```bash
  cd src/backend && dotnet build Allocatr.slnx && dotnet test Allocatr.slnx   # architecture + unit (+ integration; needs Docker)
  cd src/frontend && npm run build && npm test -- --watch=false
  ```
  Never skip or delete a test to get past it, and never merge a PR with failing CI. Without Docker the hook skips the integration tests; say so in the PR.
- Hooks live in `.claude/hooks/`. Never work around a blocked command; fix the cause. Test changes to them with `python3 -m unittest discover -s .claude/hooks`.

## Acceptance: independent verification (mandatory)
Before opening a PR, spawn a fresh subagent (`general-purpose`) with **no inherited context** (never `fork`). It must not see your reasoning, so its review is unbiased.
- Give it only: the Linear issue ID and its acceptance criteria, the branch name, and an instruction to read this file, `docs/ImplementationPlan.md`, `docs/API.md` and the diff against `main` (`git diff main...HEAD`).
- Ask it to verify, and report concrete gaps with file:line:
  1. **Completeness**: every acceptance criterion of the issue is implemented. Nothing was skipped, stubbed or left as TODO.
  2. **Corner cases**: tests cover boundaries and edge cases, not just the happy path. Examples: empty/null/whitespace input, min/max lengths and ranges, duplicates, not-found IDs, wrong owner/role (403), concurrency or slot limits, stage-window edges, invalid enum values, and every `XxxErrors` entry the code can return.
  3. **Rule compliance**: validators for every command, `Result` errors instead of exceptions, inward-only dependencies, secrets only in `.env` (+ `template.env`), `docs/API.md` and `docs/ImplementationPlan.md` updated.
  4. **Tests pass**: it runs the commands above itself and reports the results.
- Fix every gap it reports, then spawn a **new** fresh subagent to re-verify. Repeat until it reports no gaps.
- Summarize its final verdict in the PR description.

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
