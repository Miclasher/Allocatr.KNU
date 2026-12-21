# Allocatr.KNU — Implementation Plan

> **Agents: read this file and [API.md](API.md) before starting any task.**
> Every task here is mirrored as an issue in Linear (team **AllocatR.KNU**, key `ALL`). When a task's scope changes, update both.

## 1. Context

Allocatr.KNU matches students of the Faculty of Computer Science and Cybernetics (KNU) with supervisors for course works and bachelor/master theses. It covers onboarding with a corporate email, supervisor verification, campaigns with stages, supervisor quotas, direct invitations, prioritised student applications, topic approval and document generation.

**There is no automatic allocation algorithm.** Allocating students automatically isn't legally allowed. The system is a **two-sided invite system**:
- a supervisor invites a student (`Invitation`), and the student accepts or declines;
- a student applies to up to N supervisors in priority order (`PreferenceList` / `PreferenceItem`). Each supervisor accepts or rejects manually. A rejection passes the application to the student's next choice.

An admin can then correct assignments manually.

Sources of truth:

| What | Where |
|---|---|
| Domain model | [`docs/diagrams/DomainClass.puml`](diagrams/DomainClass.puml) |
| Use cases | [`docs/diagrams/UseCase.puml`](diagrams/UseCase.puml) |
| UI design (Design canvas) | https://claude.ai/artifact/CaTNWXLxTtc6yYbyaaWa8L. Artboards: **Main** (the SPA: 13 screens for student/supervisor/admin), **Onboarding** (UC‑0/1/2), **Components** (light/dark tokens) |
| HTTP contract | [`docs/API.md`](API.md) |
| Backend conventions | [`src/backend/.claude/skills/`](../src/backend/.claude/skills/) (`add-entity`, `add-feature`, `add-tests`, `ca-review`) |

The UI language is Ukrainian. Code, identifiers, commits and PRs are in English.

## 2. Repository layout

```
src/backend/               .NET solution (Clean Architecture, no MediatR)
  src/SharedKernel         Entity, Result (union), Error, IDomainEvent
  src/Domain               entities, enums, domain events, error catalogs
  src/Application          use cases (ICommand/IQuery + handlers), Abstractions/*
  src/Infrastructure       EF Core (Npgsql), Identity, Authentication, Authorization, Outbox, Email, Embeddings
  src/Web.Api              minimal-API endpoints (IEndpoint), middleware, wwwroot (built SPA)
  tests/                   ArchitectureTests, Domain.UnitTests, Application.UnitTests, Web.Api.UnitTests, IntegrationTests (Testcontainers)
src/frontend/              Angular 22 SPA; `ng build` outputs to src/backend/src/Web.Api/wwwroot
docs/                      this plan, API.md, diagrams
.claude/                   Claude Code settings and hooks (`main` guard, pre-PR build/test gate)
.github/                   CI workflow (backend, frontend, hooks), Dependabot
```

To run the whole site in Docker, create `src/backend/.env` from `template.env`, then run `docker compose up --build` in `src/backend` and open http://localhost:5000. The `Web.Api` image builds the SPA first, so its build context is `src/`.

## 3. Architecture decisions

### 3.1 Runtime & Result
- **.NET 11** across the solution (`net11.0`, packages 11.x, Docker base images, CI).
- `SharedKernel.Result` / `Result<T>` are **C# union types**: `Success | Failure(Error)` and `Success<T>(T) | Failure(Error)`. An `Error`, a `T` value or `new Success()` converts implicitly, so handlers return those directly.
- Results are read by matching: an exhaustive `switch`, `is Failure(var error)`, or `ResultExtensions.Match` in endpoints, with `CustomResults.Problem(Error)` for failures. There is no `IsSuccess` or typed `Value`; production code never casts the union's untyped `Value` (tests may compare it with the expected case).

### 3.2 Identity (no external IdP)
Keycloak and similar are too heavy for the university server, so identity is our own.

```
Application/Abstractions/Identity/
  IIdentityProviderService
    Task<Result<Guid>> RegisterUserAsync(RegisterUserModel model, CancellationToken ct)   // creates UserAccount + credential, returns userId
    Task<Result<Guid>> AuthenticateUserAsync(string email, string password, CancellationToken ct) // verifies password, lockout, returns userId
  IEmailVerificationService   // IssueCodeAsync(userId), VerifyCodeAsync(email, code)
Application/Abstractions/Email/IEmailSender
Infrastructure/Identity/
  IdentityProviderService     // Microsoft.Extensions.Identity.Core PasswordHasher<UserAccount>
  IdentityCredential (+ EF config, schema "identity")  // user_id, password_hash, failed_attempts, locked_until
  EmailVerificationCode       // user_id, code_hash, expires_at, attempts, consumed_at
  EmailVerificationService
Infrastructure/Email/SmtpEmailSender  // MailKit; dev → Mailpit container (docker-compose)
```

Rules:
- Only `@knu.ua` and `@student.knu.ua` emails are accepted. Password: at least 10 chars, contains a letter and a digit.
- A code has 6 digits, is stored as a hash, lives 10 min and allows 5 attempts. Resend has a 60 s cooldown.
- Lockout: 5 failed logins → 15 min (`423`), audited as `LOGIN`/`FAILURE`/`CRITICAL`.

### 3.3 Authentication (JWT in an httpOnly cookie)
- `Application/Abstractions/Authentication/ITokenProvider` issues our own HS256 JWT. It carries `sub` = `UserAccount.Id`, `email` and `jti`; its lifetime comes from `Jwt:ExpirationInMinutes`. Config is the existing `Jwt` section in appsettings.
- The JWT is sent in the cookie `allocatr_auth`: `HttpOnly`, `Secure`, `SameSite=Strict`, `Path=/`. Login and verify-email set it; logout deletes it.
- `JwtBearerEvents.OnMessageReceived` reads the token from the cookie. The same origin plus SameSite=Strict covers CSRF.
- `Application/Abstractions/Authentication/IUserContext` exposes `UserId`. It is implemented in `Infrastructure/Authentication/UserContext` with `ClaimsPrincipalExtensions` and `CustomClaims`.

### 3.4 Authorization (ported from Evently)
Source: `../Evently/src/Common/Evently.Common.Infrastructure/Authorization/*`, `…/Authentication/*`, `Evently.Common.Application/Authorization/*`.

```
Application/Abstractions/Authorization/IPermissionService      // GetUserPermissionsAsync(Guid userId) → Result<PermissionsResponse>
Application/Abstractions/Authorization/PermissionsResponse     // (Guid UserId, HashSet<string> Permissions)
Application/Abstractions/Authorization/Permissions             // string constants, see API.md §Permissions
Infrastructure/Authorization/AuthorizationExtensions           // AddAuthorizationInternal()
Infrastructure/Authorization/CustomClaimsTransformation        // adds "permission" claims per request
Infrastructure/Authorization/PermissionAuthorizationHandler
Infrastructure/Authorization/PermissionAuthorizationPolicyProvider
Infrastructure/Authorization/PermissionRequirement
Infrastructure/Authorization/PermissionService                 // derives permissions from profiles, cached in HybridCache ("permissions:{userId}")
```

How permissions are derived:
- Every onboarding or active user gets `profile:manage`. An ACTIVE user also gets `catalog:read`.
- An active `StudentProfile` grants `student:*`.
- A `SupervisorProfile` grants `supervisor:*` only when it is VERIFIED.
- An `AdminProfile` maps its `Permission` enum values to `campaigns:manage`, `structure:manage`, `supervisors:verify`, `allocation:correct`, `gpa:manage` and `audit:read`.

The cache entry is invalidated on role grant/revoke, verification and account blocking. Endpoints use the existing `EndpointExtensions.HasPermission(...)`. Resource ownership is checked in handlers.

### 3.5 Domain events → transactional outbox
- `ApplicationDbContext.SaveChangesAsync` serialises the entities' domain events into `outbox_messages` (id, type, content JSON, occurred_on, processed_on, error) **in the same transaction**. It no longer dispatches them synchronously.
- `Infrastructure/Outbox/OutboxProcessor` is a `BackgroundService`. It polls in batches with `FOR UPDATE SKIP LOCKED`, deserialises each message, runs every `IDomainEventHandler<T>` in a new scope, and records `processed_on` or `error`. Handlers must be idempotent; an `outbox_message_consumers` table records (message id, handler name).
- Consumers: notifications, emails, embedding recomputation and permission-cache invalidation.

### 3.6 Notifications
`Notification` is a domain entity (see DomainClass.puml): `{ id, recipient: UserAccount, type: NotificationType, title, body, link, payload JSON, createdAt, readAt }`. It is created only by domain-event handlers that the outbox processor runs. Selected types also send an email.

### 3.7 Audit log
`AuditLogEntry` is append-only. A SaveChanges interceptor writes one entry per changed aggregate, including `AuditFieldChange` rows. Explicit entries cover LOGIN, DENIED and exports.
- `correlationId` and `requestId` come from `RequestContextLoggingMiddleware`.
- `ipAddress` and `userAgent` come from `HttpContext`.
- The actor comes from `IUserContext`. A null actor means the system.

### 3.8 Semantic search
- A **local** model: ONNX Runtime with a multilingual sentence-embedding model (e.g. `intfloat/multilingual-e5-small`, 384 dims), sitting behind `Application/Abstractions/Embeddings/IEmbeddingService`.
- Vectors are stored with **pgvector** (`Pgvector.EntityFrameworkCore`) on `AcademicProfile.embedding` and `ResearchInterest.embedding`.
- Embeddings are recomputed by an outbox handler when a profile or its interests change.
- Search ranks by cosine similarity. The highlight `{pre, hit, post}` is the best-matching sentence of the research statement.

### 3.9 Domain model
- Entities have private setters and create their own ids (`Guid.CreateVersion7()`). State changes go through methods that return `Result`; callers pass the current time in. `AuditLogEntry` is the exception: it is append-only, so it has `init` properties and no methods.
- Entities refer to other aggregates by id. Navigations exist only inside an aggregate (`AllocationCampaign.Stages`, `PreferenceList.Items`, `UserAccount.Profiles`) and for many-to-many sets. A student's program and department are read through `StudentProfile.GroupId`.
- `PreferenceItem` changes only through its `PreferenceList` (`AcceptItem`, `RejectItem`, `WithdrawItem`), which runs the cascade. A withdrawn application stays withdrawn when the list is edited.
- `SupervisorQuota.FilledSlots` is a stored counter. Accepting an invitation or application and creating a manual assignment take a slot; superseding an assignment frees it.
- Rows that users can change at the same time (quotas, invitations, preference lists, stages, assignments, requests, topics, documents) use Postgres `xmin` as a concurrency token: a lost race throws `DbUpdateConcurrencyException`. A unique index allows one active assignment per student and campaign.
- Activating a campaign opens its first stage. `AllocationCampaign.EnsureStageOpen` is the check behind `409 Campaigns.StageClosed`; `Invitation.Send` runs it itself, other handlers call it.
- Domain events are raised where the plan has a consumer (notifications, permission cache, embeddings). Reference data raises none.
- The database has a schema per area (`structure`, `users`, `research`, `campaigns`, `allocation`, `topics`, `documents`, `auditing`, `notifications`). Enums are stored as strings.
- To add a migration, run `dotnet ef migrations add <Name> --project src/Infrastructure --startup-project src/Web.Api -o Database/Migrations` in `src/backend`. The tool is `dotnet-ef` 11.x, and `ConnectionStrings__Database` must be set (any value works).

### 3.10 Frontend
- Angular 22 with standalone components and **signals services** (no NgRx). Styling is **Tailwind + spartan/ui** (the Angular port of shadcn).
- The design's tokens go into `styles.scss` as CSS variables, with `:root` for light and `.dark` for dark. They are oklch: `--primary: oklch(0.497 0.201 24.2)` etc.; copied from the Components and Main artboards. `--destructive` is the design's red `--primary-text`. Fonts: Inter (UI), Unbounded (display/logo), JetBrains Mono (codes, ids).
- spartan/ui helm components live in `src/app/ui/<name>` and are imported as `@spartan-ng/helm/<name>`. They are our code: button, badge, card, switch, dialog and toast are adapted to the design. Add new ones with the CLI (see `src/frontend/README.md`). `/ui-kit` shows the components in both themes.
- `ApiClient` wraps `HttpClient` with `withCredentials` and maps ProblemDetails to `ApiError { status, code, detail, errors[] }`.
- Routing uses lazy routes per role area: `/s/*` student, `/v/*` supervisor, `/a/*` admin, `/profile`, `/auth/*`, `/onboarding`. Guards: `authGuard`, `onboardingGuard`, `permissionGuard(perm)`. A signed-out user goes to `/auth/login`, an unfinished onboarding to `/onboarding`, a missing permission to `/`. `/onboarding` itself only uses `authGuard`.
- Screens: `/s/assignment`, `/s/search`, `/s/preferences`, `/s/topic`; `/v/quota`, `/v/applications`, `/v/students`; `/a/dashboard`, `/a/campaign`, `/a/verification`, `/a/structure`, `/a/audit`; `/profile`. They're children of the app shell (`src/app/layout`). `/` opens the first screen that the user's active role can access, or `/profile` if there is none. Opening a screen of another role the user has makes that role active.
- The sidebar only lists screens the user has the permission for. Its items and their permissions are in `core/navigation/navigation.ts`; the screens set the badges through `NavBadges`.

#### What the API returns and what the frontend stores

| Data | Source | Where it lives on the client |
|---|---|---|
| Current user, roles, permissions, onboarding state | `GET /api/me` | `AuthService.me` signal (memory). Set from the login response; refetched after email verification and onboarding |
| Current campaign + stages | `GET /api/campaigns/current` | `CampaignContextService` signal (memory) |
| Screen data (catalog, prefs, invites, applications, …) | the endpoints in API.md | per-feature services or resources (memory), refetched on navigation |
| Theme (light/dark) | – | `localStorage.theme` |
| Active role (the "Активний профіль" switcher) | – | `localStorage.activeRole`, validated against the active `me.roles` (falls back to the first one) |
| Selected campaign id | – | `localStorage.campaignId`, sent as `?campaignId=` to `campaigns/current` |
| Topic draft (the "Зберегти чернетку" button) | – | `localStorage.topicDraft:{assignmentId}`; the domain has no draft status |
| Sidebar collapsed (wide screens; on small ones it's a drawer) | – | `localStorage.sidebarCollapsed` |
| Command palette / notification panel open, search query, sort/filter tabs | – | component state (memory) |
| Auth token | httpOnly cookie | **never** readable or stored by the SPA |

Derived on the client, not sent by the API:
- initials (when absent)
- enum → Ukrainian label + badge variant maps, in one file: `core/i18n/labels.ts`
- the header label "Зараз: …" and its deadline note, from `stages`
- slot visualisations, from `SlotsInfo`
- the score bar width.

## 4. Agent workflow (mandatory)

1. Pick a Linear issue that has no open blockers. Move it to **In Progress** and assign it to yourself.
2. Create a dedicated worktree and branch from up-to-date `main`. Name it `<type>/<LINEAR-ID>-<what-changed>` (see `CLAUDE.md`), e.g. `feat/ALL-15-auth-endpoints`:
   ```bash
   git fetch origin
   git worktree add ../Allocatr.KNU-wt/<branch> -b <branch> origin/main
   cd ../Allocatr.KNU-wt/<branch>
   ```
   Never commit to `main` (a hook blocks it), and never work in another agent's worktree.
3. Implement **only** that issue's scope. Backend work follows the skills in `src/backend/.claude/skills/` (vertical slices, `Result` union, validators, endpoint per use case, tests). If you change the HTTP contract, update `docs/API.md` in the same PR.
4. Verify before pushing (a hook repeats this before `gh pr create`, and CI on every PR):
   - Backend: `cd src/backend && dotnet build Allocatr.slnx -warnaserror && dotnet test Allocatr.slnx`
   - Frontend: `cd src/frontend && npm ci && npm run lint && npm run build && npm test -- --watch=false` (the hook doesn't run the linter; CI does)
5. Commit in small logical commits (English, imperative). Push and open a PR against `main`:
   - Title: `[ALL-n] <issue title>`. Body: summary, a `Closes ALL-n` line, testing notes, screenshots for UI.
   - Use `gh pr create`. If the `gh` CLI is missing or unauthenticated, push the branch and give the user the compare URL `https://github.com/Miclasher/Allocatr.KNU/compare/<branch>?expand=1`.
6. Move the Linear issue to **In Review** and add the PR link. Once the PR is merged, remove the worktree (`git worktree remove`).
7. Migrations: only one open PR may add EF migrations at a time, because migration snapshots conflict. Rebase and regenerate if `main` moved.

## 5. Task backlog

Labels: each issue has exactly one of `Iteration 1` (core), `Iteration 2` (basic features for the demo) or `Iteration 3` (everything else), plus `Backend` or `Frontend`.
"Design" refers to an artboard section of the Design canvas.

### Iteration 1 — core + layout

| ID | Linear | Task | Depends on |
|---|---|---|---|
| BE-0 | [ALL-5](https://linear.app/allocatr-knu/issue/ALL-5) | .NET 11 upgrade + `Result` as union type | – |
| BE-1 | [ALL-7](https://linear.app/allocatr-knu/issue/ALL-7) | Domain model + EF configurations + initial migration | BE-0 |
| BE-1b | [ALL-10](https://linear.app/allocatr-knu/issue/ALL-10) | Transactional outbox + background processor | BE-1 |
| BE-2 | [ALL-11](https://linear.app/allocatr-knu/issue/ALL-11) | Seed data (faculty, departments, programs, groups, interests, bootstrap admin) | BE-1 |
| BE-3 | [ALL-8](https://linear.app/allocatr-knu/issue/ALL-8) | API conventions, OpenAPI, rate limiting, CI | BE-0 |
| BE-4 | [ALL-12](https://linear.app/allocatr-knu/issue/ALL-12) | Identity: `IIdentityProviderService`, credentials, email verification, Mailpit | BE-1 |
| BE-5 | [ALL-14](https://linear.app/allocatr-knu/issue/ALL-14) | Authentication (JWT cookie) + permission authorization (Evently port) | BE-4 |
| BE-6 | [ALL-15](https://linear.app/allocatr-knu/issue/ALL-15) | Auth endpoints + `GET /me` | BE-3, BE-5 |
| FE-1 | [ALL-6](https://linear.app/allocatr-knu/issue/ALL-6) | Frontend tooling: Tailwind, spartan/ui, tokens, fonts, proxy, lint | – |
| FE-2 | [ALL-9](https://linear.app/allocatr-knu/issue/ALL-9) | Frontend core: ApiClient, models, AuthService, SessionStore, labels, guards | FE-1 |
| FE-3 | [ALL-13](https://linear.app/allocatr-knu/issue/ALL-13) | App shell layout + routes with placeholder pages | FE-2 |
| FE-4 | [ALL-16](https://linear.app/allocatr-knu/issue/ALL-16) | Auth screens: login, register, verify email | FE-3, BE-6 |

**BE-0 — .NET 11 upgrade + Result union**
- Scope:
  - `Directory.Build.props` → `net11.0`; bump `Directory.Packages.props` to 11.x versions.
  - `Web.Api/Dockerfile` base images; `.github/workflows/build.yml` SDK.
  - Rewrite `SharedKernel/Result.cs` as union types (`Result`, `Result<T>`) and update `ValidationError`, `Application/Abstractions/Behaviors/*Decorator`, `Web.Api/Extensions/ResultExtensions.cs` and `Web.Api/Infrastructure/CustomResults.cs`.
  - Update the skill templates in `src/backend/.claude/skills/**`, so later agents generate union-style code.
- Acceptance: the solution builds with no warnings; architecture and integration tests pass; the `Ping` endpoint works; the skills reference the new API.

**BE-1 — Domain model**
- Scope:
  - Every entity, value and enum in `DomainClass.puml`, including `Notification`/`NotificationType`. Each has private setters, factory methods, invariant methods (`StudentGroup.AssignDepartment`, `Invitation.Accept/Decline/Revoke`, `PreferenceList.Submit`, `PreferenceItem.Accept/Reject/Withdraw`, `SupervisorRoleRequest.Approve/Reject`, `TopicProposal.*`, `AllocationCampaign.AdvanceStage`, …), domain events and `XxxErrors` catalogs.
  - EF configurations: TPH for `OrganizationalUnit` and `Profile`; `Vector` columns left as a nullable placeholder (pgvector comes in BE-21); schemas per area.
  - One initial migration.
- Acceptance: the migration applies on an empty Postgres; domain unit tests cover the invariants (preference cascade, invite limit, slot check, group-department invariant).

**BE-1b — Transactional outbox**
- Scope: `OutboxMessage` + `OutboxMessageConsumer` tables; `SaveChangesAsync` writes the events instead of dispatching them; `OutboxProcessor` BackgroundService (configurable interval and batch size, `SKIP LOCKED`, error capture); an idempotent handler decorator. Remove the synchronous `DomainEventsDispatcher` call from `ApplicationDbContext`.
- Acceptance: an integration test shows that an event raised in a handler is processed exactly once after commit and not at all on rollback.

**BE-2 — Seed data**
- Scope: an idempotent seeder (dev + first prod start). Contents:
  - the ФКНК faculty and the departments from the design (ІПС, ТТП, МРС, ОМ, ІС, МІ)
  - the programs F1/F2/F3/F6 + Магістр ШІ, with their supporting departments
  - groups (КН‑41..43, ПМ‑41, ІПЗ‑41, …)
  - a two-level research-interest tree
  - `DocumentTemplate` TOPIC_APPLICATION v1
  - a bootstrap admin from config (`Seed:Admin:Email` / `Password`), with all permissions.
- Acceptance: running it twice changes nothing; the admin can log in once BE-6 is done.

**BE-3 — API conventions**
- Scope:
  - Map every endpoint under a `/api` route group.
  - ProblemDetails gets the `code` extension; ErrorType → status mapping as in API.md.
  - `Tags` per area; OpenAPI/Swagger with cookie auth described.
  - Wire the `RateLimiting` policies (Global, Authentication); enum-as-string JSON.
  - ~~The CI workflow also builds the frontend.~~ Already done.
- Acceptance: Swagger lists `/api/ping`; an invalid request returns ProblemDetails with `code`; CI is green.

**BE-4 — Identity**
- Scope: see §3.2. `IIdentityProviderService` (`RegisterUserAsync`, `AuthenticateUserAsync`), `IEmailVerificationService`, `IEmailSender` (MailKit) + a Mailpit service in `docker-compose.yml`. Email templates are Ukrainian plain text.
- Acceptance: unit tests for hashing, lockout, code expiry and attempts; an integration test registers, a code shows up in a fake sender, and verification succeeds.

**BE-5 — Authentication + authorization**
- Scope: §3.3 and §3.4. `AddAuthenticationInternal` and `AddAuthorizationInternal` in `Infrastructure/DependencyInjection.cs`; `ITokenProvider`, `IUserContext`, `Permissions`, `PermissionService` (+ HybridCache and invalidation through outbox events); an architecture-test update.
- Acceptance: integration tests for a protected endpoint: 401 without a cookie, 403 without the permission, 200 with it.

**BE-6 — Auth endpoints + /me**
- Scope: API.md §1 (I1 rows) and `GET /me`.
- Acceptance: integration tests for the whole register → verify → me → logout → login flow, including lockout and an unverified-email login.

**FE-1 — Frontend tooling**
- Scope:
  - Tailwind (v4) and spartan/ui (`@spartan-ng/brain` + helm components: button, input, label, badge, card, dialog, dropdown, tabs, switch, table, tooltip, sonner/toast, command).
  - Copy the design tokens (light/dark) into `styles.scss`; Google Fonts Inter / Unbounded / JetBrains Mono.
  - `proxy.conf.json` (`/api` → `http://localhost:5000`); angular-eslint; prettier is already present.
- Acceptance: `npm run build` puts the output in `Web.Api/wwwroot`; a demo page (`/ui-kit`) shows the components in both themes.

**FE-2 — Frontend core**
- Scope:
  - `core/api/api-client.ts`, `core/api/models.ts` (TypeScript types for every DTO in API.md), `core/auth/auth.service.ts` (me signal, login, register, verify, logout)
  - `core/session/session.store.ts` (theme, activeRole, campaignId → localStorage), `core/campaign/campaign-context.service.ts`
  - `core/i18n/labels.ts` (every enum → UA label + badge variant)
  - guards (`authGuard`, `onboardingGuard`, `permissionGuard`); an HTTP interceptor that redirects to `/auth/login` on 401.
- Acceptance: unit tests for the guards, the labels and the ApiClient error mapping.

**FE-3 — App shell layout**
- Scope (Design: Main, the shell):
  - Sidebar with the role sections and nav items + badge slots (student: Мій розподіл, Пошук керівника, Пріоритети n/5, Тема та заява, Профіль; supervisor: Квота та інвайти, Заявки студентів, Студенти та теми, Профіль; admin: Дашборд, Кампанія та етапи, Верифікація, Кафедри та програми, Системний журнал).
  - User card with the "Активний профіль" segmented role switcher (only roles from `/me`).
  - Header: campaign title + breadcrumb, a "Перейти до… ⌘K" button (placeholder), theme toggle, notification bell (placeholder).
  - Stage strip with "Зараз: …".
  - Lazy routes with an empty placeholder page per screen; responsive (the sidebar collapses on mobile).
- Acceptance: navigation works for every role with mocked `/me` data; the layout matches the design in light and dark; it is keyboard accessible.

**FE-4 — Auth screens**
- Scope (Design: Onboarding, steps 1–2 adapted to password): a two-column layout (brand panel + form); Login (email, password); Register (names, corporate email with domain hint, password + confirm); Verify (6-digit code input, resend with a countdown); error messages from the API codes.
- Acceptance: the full flow works against the BE-6 API, and the user lands on `/onboarding` or the role home.

### Iteration 2 — basic features for the demo

| ID | Linear | Task | Depends on |
|---|---|---|---|
| BE-7 | [ALL-17](https://linear.app/allocatr-knu/issue/ALL-17) | Onboarding: student completion + supervisor role request | BE-6 |
| BE-8 | [ALL-18](https://linear.app/allocatr-knu/issue/ALL-18) | Profile & research interests | BE-6 |
| BE-9 | [ALL-19](https://linear.app/allocatr-knu/issue/ALL-19) | Reference data endpoints | BE-6 |
| BE-10 | [ALL-20](https://linear.app/allocatr-knu/issue/ALL-20) | Admin: departments, programs, groups management | BE-6 |
| BE-11 | [ALL-24](https://linear.app/allocatr-knu/issue/ALL-24) | Admin: supervisor verification | BE-7 |
| BE-12 | [ALL-21](https://linear.app/allocatr-knu/issue/ALL-21) | Campaigns & stages management + `campaigns/current` | BE-6 |
| BE-13 | [ALL-25](https://linear.app/allocatr-knu/issue/ALL-25) | Supervisor quotas (request + admin approve) | BE-12 |
| BE-14 | [ALL-33](https://linear.app/allocatr-knu/issue/ALL-33) | Supervisor catalog (non-semantic) | BE-13 |
| BE-15 | [ALL-34](https://linear.app/allocatr-knu/issue/ALL-34) | Invitations (send, revoke, accept, decline) | BE-13 |
| BE-16 | [ALL-39](https://linear.app/allocatr-knu/issue/ALL-39) | Preference lists (draft, autosave, submit, withdraw) | BE-14 |
| BE-17 | [ALL-44](https://linear.app/allocatr-knu/issue/ALL-44) | Applications review (accept/reject cascade) | BE-16 |
| BE-18 | [ALL-48](https://linear.app/allocatr-knu/issue/ALL-48) | Assignments read models + activity feed | BE-15, BE-17 |
| BE-19 | [ALL-22](https://linear.app/allocatr-knu/issue/ALL-22) | Audit log writer | BE-1b, BE-5 |
| BE-20 | [ALL-26](https://linear.app/allocatr-knu/issue/ALL-26) | Admin: set student GPA | BE-19 |
| FE-5 | [ALL-27](https://linear.app/allocatr-knu/issue/ALL-27) | Onboarding wizard | FE-4, BE-7, BE-9 |
| FE-6 | [ALL-28](https://linear.app/allocatr-knu/issue/ALL-28) | Profile & research interests page | FE-3, BE-8 |
| FE-7 | [ALL-50](https://linear.app/allocatr-knu/issue/ALL-50) | Student home "Мій розподіл" | FE-3, BE-15, BE-18 |
| FE-8 | [ALL-40](https://linear.app/allocatr-knu/issue/ALL-40) | Supervisor search — catalog tab | FE-3, BE-14 |
| FE-9 | [ALL-45](https://linear.app/allocatr-knu/issue/ALL-45) | Priorities page | FE-8, BE-16 |
| FE-10 | [ALL-41](https://linear.app/allocatr-knu/issue/ALL-41) | Supervisor "Квота та інвайти" + invite dialog | FE-3, BE-13, BE-15 |
| FE-11 | [ALL-49](https://linear.app/allocatr-knu/issue/ALL-49) | Supervisor "Заявки студентів" | FE-3, BE-17 |
| FE-12 | [ALL-51](https://linear.app/allocatr-knu/issue/ALL-51) | Supervisor "Студенти та теми" (list) | FE-3, BE-18 |
| FE-13 | [ALL-36](https://linear.app/allocatr-knu/issue/ALL-36) | Admin "Кампанія та етапи" | FE-3, BE-12, BE-13 |
| FE-14 | [ALL-37](https://linear.app/allocatr-knu/issue/ALL-37) | Admin "Верифікація" | FE-3, BE-11 |
| FE-15 | [ALL-29](https://linear.app/allocatr-knu/issue/ALL-29) | Admin "Кафедри та програми" | FE-3, BE-10 |

Every backend task: the API.md rows marked I2 for its area, with handler + validator + integration tests. Every frontend task: the matching screen from the design, wired to the real API, with loading, empty and error states, light/dark, and a component spec.

- **BE-7** API.md §2 onboarding rows. A student picks a group (program and department come from it), a student card number and 2–5 interests. A teacher submits a `SupervisorRoleRequest` (department, position, justification). Both set `onboardingCompletedAt` and status `ACTIVE`.
- **BE-8** `GET/PUT /me/profile`, `PUT /me/profile/interests`, `GET /me/supervisor-requests`. Raises `ProfileChangedDomainEvent` (consumed by BE-21 later).
- **BE-9** API.md §3.
- **BE-10** API.md §4, including the group-department invariant and the counts.
- **BE-11** API.md §5. Approval grants the VERIFIED supervisor profile, invalidates the permission cache and raises an event (notification later).
- **BE-12** API.md §7 (I2 rows): create/update, stages (overlapping allowed), activate, advance-stage (closes the current stage(s) and opens the next; closed stages are final), readiness, `campaigns/current` (with the faculty of the campaign's program).
- **BE-13** API.md §9 + the admin quota rows of §7. Auto-create quotas with `defaultSlotCapacity` on activation.
- **BE-14** API.md §8 (I2 rows): VERIFIED supervisors with a quota, slot counts, `onlyFree`, a department filter, and a text `q` over name and interests.
- **BE-15** API.md §10 (I2 rows). Rules: invite limit, free-slot check on accept, the accept cascade (lock the preference list, cancel items), expiry on read, stage `DIRECT_INVITES`.
- **BE-16** API.md §11. The rank-1 item becomes PENDING on submit, the rest QUEUED; stage `PRIORITY_SUBMISSION`.
- **BE-17** API.md §12. Accept needs a free slot and cancels the other items; reject promotes the next item; the rank is hidden; the `mutualInvitation` flag is set.
- **BE-18** API.md §13 (I2 rows) + §14 activity.
- **BE-19** §3.7. A SaveChanges interceptor + an explicit `IAuditLogger` for LOGIN, DENIED and exports. It is append-only: the DB user has no UPDATE/DELETE grants on the audit tables, or a trigger blocks them.
- **BE-20** API.md §6 (I2 rows); every change is audited with a field diff.
- **FE-5** (Design: Onboarding, steps 3–5) role choice (Студент / Викладач), the student form (group select → program and department shown, student card, 2–5 interest chips), the teacher request form (department, position, justification), the done screen ("Запит на розгляді" for teachers).
- **FE-6** (Design: Main › Профіль та інтереси) identity card, read-only student/supervisor facts, bio, research statement (hint text), interest chips with search/add, "Зберегти". In I2 the embedding status line is static text.
- **FE-7** (Design: Main › Мій розподіл) greeting with the program, group and department; the pending invitation card (accept, or decline with a reason; the lock warning); the assigned card; the "invite closed" banner; mini priorities list + "Редагувати список"; profile completeness; recent activity.
- **FE-8** (Design: Main › Пошук керівника, the "Каталог керівників" tab) a table with interests, slot pips and the "Лише з вільними місцями" switch. Add/remove to priorities from the row. The "Семантичний пошук" tab shows "незабаром".
- **FE-9** (Design: Main › Пріоритети) ordered list with up/down buttons (keyboard accessible), motivation per item, debounced autosave (PUT), empty slots, submit/withdraw, the deadline banner, the locked state when assigned via invitation.
- **FE-10** (Design: Main › Квота та інвайти) quota card with slot visuals, requested slots ± with the pending-request note, invitations-used counter, the sent-invitations table with revoke, the invite dialog (pick a student via search, message, expiry options). The "Студенти зі схожими інтересами" panel is hidden until FE-25.
- **FE-11** (Design: Main › Заявки студентів) sort tabs (GPA / interest match), applicant cards (GPA, score, motivation, tags, the mutual-invite badge), accept/reject, the slots side panel, the "Що видно в заявці" info card.
- **FE-12** (Design: Main › Студенти та теми) the assigned students table (source, topic status, document status). The topic-review panel comes in FE-18.
- **FE-13** (Design: Main › Кампанія та етапи) campaign header, stage table with dates and status badges, editable dates, parameters card, readiness card, "Перейти до наступного етапу" with a confirmation dialog, the other-campaigns list, a create-campaign dialog, a quota approval table.
- **FE-14** (Design: Main › Верифікація) Pending/Reviewed tabs, request cards, approve, reject with a reason inline, the empty state, the "Що змінює верифікація" info card.
- **FE-15** (Design: Main › Кафедри та програми) Departments tab (table + active switch + add/edit dialog); Programs tab (table with department chips, the unassigned-groups warning, add/edit); group-department assignment.

### Iteration 3 — everything else

| ID | Linear | Task | Depends on |
|---|---|---|---|
| BE-21 | [ALL-32](https://linear.app/allocatr-knu/issue/ALL-32) | pgvector + local ONNX embedding service + profile embeddings | BE-8, BE-1b |
| BE-22 | [ALL-43](https://linear.app/allocatr-knu/issue/ALL-43) | Semantic supervisor search + similar students + interest suggestions | BE-21, BE-14 |
| BE-23 | [ALL-52](https://linear.app/allocatr-knu/issue/ALL-52) | Topic proposal workflow | BE-18 |
| BE-24 | [ALL-56](https://linear.app/allocatr-knu/issue/ALL-56) | Document templates + PDF/DOCX generation + download | BE-23 |
| BE-25 | [ALL-61](https://linear.app/allocatr-knu/issue/ALL-61) | Document signing flow (KEP stub) | BE-24 |
| BE-26 | [ALL-53](https://linear.app/allocatr-knu/issue/ALL-53) | Manual allocation correction | BE-18, BE-19 |
| BE-27 | [ALL-54](https://linear.app/allocatr-knu/issue/ALL-54) | Campaign dashboard statistics | BE-18 |
| BE-28 | [ALL-38](https://linear.app/allocatr-knu/issue/ALL-38) | Audit log query + CSV export | BE-19 |
| BE-29 | [ALL-55](https://linear.app/allocatr-knu/issue/ALL-55) | Notifications: outbox handlers, endpoints, emails | BE-1b, BE-18 |
| BE-30 | [ALL-57](https://linear.app/allocatr-knu/issue/ALL-57) | Background jobs: invitation expiry, deadline reminders, remind-unsubmitted | BE-29 |
| BE-31 | [ALL-23](https://linear.app/allocatr-knu/issue/ALL-23) | Password reset | BE-6 |
| BE-32 | [ALL-35](https://linear.app/allocatr-knu/issue/ALL-35) | GPA CSV import | BE-20 |
| FE-16 | [ALL-46](https://linear.app/allocatr-knu/issue/ALL-46) | Semantic search tab | FE-8, BE-22 |
| FE-17 | [ALL-62](https://linear.app/allocatr-knu/issue/ALL-62) | Student "Тема та заява" page | FE-3, BE-23, BE-24, BE-25 |
| FE-18 | [ALL-63](https://linear.app/allocatr-knu/issue/ALL-63) | Supervisor topic review panel + signing | FE-12, BE-23, BE-25 |
| FE-19 | [ALL-58](https://linear.app/allocatr-knu/issue/ALL-58) | Admin dashboard | FE-3, BE-27 |
| FE-20 | [ALL-42](https://linear.app/allocatr-knu/issue/ALL-42) | Admin system journal (audit viewer) | FE-3, BE-28 |
| FE-21 | [ALL-59](https://linear.app/allocatr-knu/issue/ALL-59) | Notifications panel | FE-3, BE-29 |
| FE-22 | [ALL-30](https://linear.app/allocatr-knu/issue/ALL-30) | Command palette ⌘K | FE-3 |
| FE-23 | [ALL-60](https://linear.app/allocatr-knu/issue/ALL-60) | Admin manual correction UI | FE-13, BE-26 |
| FE-24 | [ALL-31](https://linear.app/allocatr-knu/issue/ALL-31) | Password reset screens | FE-4, BE-31 |
| FE-25 | [ALL-47](https://linear.app/allocatr-knu/issue/ALL-47) | "Студенти зі схожими інтересами" on the supervisor home | FE-10, BE-22 |

- **BE-21** §3.8. Use a `pgvector/pgvector:pg17` image in compose and Testcontainers; the model files live outside git (a download script plus a config path); an outbox handler recomputes embeddings on `ProfileChangedDomainEvent`; `embeddingUpdatedAt`.
- **BE-22** API.md §8 semantic row, §10 similar-students row, §2 interest-suggestions row; the highlight extraction.
- **BE-23** API.md §15. Versioned proposals, review actions, stage `TOPIC_APPROVAL`, events for notifications.
- **BE-24** API.md §16. Template rendering (DOCX via OpenXML; PDF via QuestPDF or a DOCX → PDF conversion); file storage on local disk behind `IFileStorage`; checksum; stage `DOCUMENTS`.
- **BE-25** Signature status transitions NOT_SIGNED → SIGNED_BY_STUDENT → FULLY_SIGNED; the real KEP integration stays behind `ISignatureVerifier`, stubbed for now.
- **BE-26** API.md §13 admin rows; `Assignment.Supersede`; audit `MANUAL_CORRECTION`.
- **BE-27** API.md §7 dashboard; efficient SQL aggregates; cached for 1 min.
- **BE-28** API.md §18; cursor paging; CSV streaming; the export itself is audited.
- **BE-29** API.md §17; a handler per relevant domain event (invitation received/accepted/declined/revoked, application accepted/rejected, verification decided, stage changed, topic decided, quota approved); an email for important types.
- **BE-30** A hosted job: persist EXPIRED invitations, send deadline reminders (3 days and 1 day before a stage ends), `remind-unsubmitted`.
- **BE-31** API.md §1 forgot/reset rows.
- **BE-32** API.md §6 import row.
- **FE-16** (Design: Main › Пошук керівника, "Семантичний пошук" tab) the idea textarea, example query chips, result cards with the highlight quote, score bar and slots, the "Ваш список" side panel.
- **FE-17** (Design: Main › Тема та заява) the locked state; the assigned card; the topic form (UA/EN titles, annotation with a counter, local draft); the version history timeline with supervisor comments; the document card (PDF/DOCX switch, generate, download, signature steps, "Підписати КЕП").
- **FE-18** (Design: Main › Студенти та теми, "Тема на розгляді") a diff against the previous version, a comment box, approve / request revision / reject, the supervisor's sign action in the students table.
- **FE-19** (Design: Main › Дашборд) KPI tiles, a status breakdown, daily submissions bars, demand by supervisor and by department (bar + free-slot tick), list-length distribution, the "Потребує уваги" list, an export button. Follow the dataviz conventions.
- **FE-20** (Design: Main › Системний журнал) outcome filter tabs, an action filter, a table with expandable rows (field changes, correlationId, requestId, IP, UA), CSV export.
- **FE-21** (Design: Main, the header bell) unread badge, dropdown list, "Позначити прочитаними", polling every 60 s.
- **FE-22** (Design: Main, the ⌘K overlay) role-aware navigation + theme toggle, fuzzy filter, full keyboard support.
- **FE-23** Admin assignments list + a "move student to supervisor" dialog with a reason (not drawn in the design; follow the design system).
- **FE-24** Forgot-password and reset screens in the auth layout.
- **FE-25** (Design: Main › Квота та інвайти, the side panel) similar students with scores, and "Запросити" opens the invite dialog prefilled.

## 6. Open questions

- How Application handlers query entities. The backend skills use an `IApplicationDbContext` with `DbSet`s, but `CLAUDE.md` says Application never references EF Core. BE-1 has no handlers, so it adds the `DbSet`s only to `ApplicationDbContext`; **decide this before the first handler** (BE-4/BE-6), which then adds the abstraction and the unit-test context.
- The design's "Повернути" button undoes a rejected application. That conflicts with the reject cascade, which already promotes the student's next choice. It is **not implemented** in I2; we need to decide whether undo is allowed (e.g. only while the next item hasn't been decided).

Resolved:
- no allocation algorithm (two-sided invites only);
- notifications are an outbox-driven domain entity;
- the embedding model is local;
- sign-in is email + password with email verification;
- the session is a JWT in an httpOnly cookie;
- the UI kit is Tailwind + spartan/ui.
