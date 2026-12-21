# Allocatr.KNU — HTTP API contract

> This is the source of truth for backend and frontend agents. If your PR changes the contract, update this file in the same PR.
> Each endpoint is tagged **[I1]**, **[I2]** or **[I3]**: the iteration it ships in. Tasks are in [ImplementationPlan.md](ImplementationPlan.md).

## Conventions

- **Base path**: `/api`. The Angular SPA is served by `Web.Api` from `wwwroot`, so it shares one origin with the API. In dev, `ng serve` proxies `/api` to the API.
- **Auth**: our own JWT sits in an httpOnly cookie `allocatr_auth` (`Secure`, `SameSite=Strict`, `Path=/`). The SPA never reads it and only calls `GET /api/me`. A request without a valid cookie gets `401`. A request whose user lacks the permission gets `403`.
- **JSON**: camelCase. Enums are serialized as `UPPER_SNAKE` strings (`"PRIORITY_SUBMISSION"`), the same as in the domain diagram. Dates are ISO‑8601 UTC (`2026-11-25T21:59:00Z`). Ids are UUIDs.
- **Errors**: RFC 7807 `application/problem+json`. A `code` extension carries `SharedKernel.Error.Code` (e.g. `Invitations.LimitReached`). Validation errors have status `400` and carry `errors: [{code, description}]`.

  | ErrorType | Status |
  |---|---|
  | Validation | 400 |
  | Unauthorized | 401 |
  | Forbidden | 403 |
  | NotFound | 404 |
  | Conflict / business rule | 409 |
  | Locked (login lockout) | 423 |
  | Failure | 500 |

- **Paging** (lists that can grow): `?page=1&pageSize=20` → `{ items: [], page, pageSize, totalCount }`. The audit log uses a cursor instead: `?cursor=` → `{ items, nextCursor }`.
- **Stage windows**: every state-changing call that belongs to a campaign stage checks that the stage is `OPEN`. If it isn't, the call fails with `409 Campaigns.StageClosed`.
- **Rate limiting**: `auth/*` uses the `RateLimiting:Authentication` policy. Everything else uses `RateLimiting:Global`.

## Permissions

Permission strings live in `Application/Abstractions/Authorization/Permissions.cs`. `CustomClaimsTransformation` adds them as `permission` claims from the DB (cached in HybridCache). Endpoints use `.HasPermission(Permissions.X)`.

| Permission | Granted to |
|---|---|
| `profile:manage` | any user with `AccountStatus` ONBOARDING or ACTIVE |
| `catalog:read` | any ACTIVE user |
| `student:preferences` | active StudentProfile |
| `student:invitations` | active StudentProfile |
| `student:topics` | active StudentProfile |
| `supervisor:quota` | SupervisorProfile with `verificationStatus = VERIFIED` |
| `supervisor:invitations` | SupervisorProfile, VERIFIED |
| `supervisor:applications` | SupervisorProfile, VERIFIED |
| `supervisor:topics` | SupervisorProfile, VERIFIED |
| `campaigns:manage` | AdminProfile with `MANAGE_CAMPAIGNS` |
| `structure:manage` | AdminProfile with `MANAGE_STRUCTURE` |
| `supervisors:verify` | AdminProfile with `VERIFY_SUPERVISORS` |
| `allocation:correct` | AdminProfile with `CORRECT_ALLOCATION` |
| `gpa:manage` | AdminProfile with `MANAGE_GPA` |
| `audit:read` | AdminProfile with `VIEW_AUDIT_LOG` |

Resource ownership (e.g. "this invitation is addressed to me") is checked in handlers through `IUserContext.UserId`. A miss returns `404`, not `403`, so the API doesn't reveal what exists.

## Shared DTOs

```ts
PersonShort      { id, firstName, lastName, middleName?, initials }
SupervisorShort  { supervisorId, userId, fullName, initials, position, academicDegree?, academicTitle?, titleShort /* "доц., к.т.н." */, department: DepartmentShort }
StudentShort     { studentId, userId, fullName, initials, group: { id, code }, program: { id, code, name }, gpa?: number }
DepartmentShort  { id, code, shortName, nameUa }
FacultyShort     { id, code, shortName, nameUa }
InterestShort    { id, label, parentLabel? }
SlotsInfo        { approved, filled, free }
StageDto         { id, type: StageType, orderIndex, startsAt, endsAt, status: StageStatus }
```

---

## 1. Auth — anonymous [I1]

| Method | Path | Request | Response | Notes |
|---|---|---|---|---|
| POST | `/auth/register` | `{ email, password, firstName, lastName, middleName? }` | `201 { userId }` | The email must end in `@knu.ua` or `@student.knu.ua`. Password: at least 10 chars, contains a letter and a digit. Creates a `UserAccount` (status `PENDING_EMAIL_VERIFICATION`) and a credential through `IIdentityProviderService.RegisterUserAsync`, then sends a 6‑digit code. `409 Users.EmailTaken`. |
| POST | `/auth/verify-email` | `{ email, code }` | `204` + `Set-Cookie` | The code lives 10 min and allows 5 attempts. Status → `ONBOARDING`. The user is signed in. Errors: `400 Auth.InvalidCode`, `400 Auth.CodeExpired`. |
| POST | `/auth/resend-code` | `{ email }` | `204` | 60 s cooldown (`429 Auth.ResendCooldown`). Always 204 for unknown emails. |
| POST | `/auth/login` | `{ email, password }` | `200 MeResponse` + `Set-Cookie` | `IIdentityProviderService.AuthenticateUserAsync`. Errors: `401 Auth.InvalidCredentials`, `403 Auth.EmailNotVerified`, `403 Users.Blocked`. After 5 failed attempts the account is locked for 15 min: `423 Auth.LockedOut` (audit `LOGIN` FAILURE, CRITICAL). |
| POST | `/auth/logout` | – | `204` | Clears the cookie. |
| POST | `/auth/forgot-password` **[I3]** | `{ email }` | `204` | Sends a reset code. |
| POST | `/auth/reset-password` **[I3]** | `{ email, code, newPassword }` | `204` | |

## 2. Me — authenticated

| Method | Path | Permission | Request | Response | It. |
|---|---|---|---|---|---|
| GET | `/me` | (authenticated) | – | `MeResponse` | I1 |
| POST | `/me/onboarding/student` | `profile:manage` | `{ groupId, studentCardNumber, interestIds: uuid[2..5] }` | `204` | I2 |
| POST | `/me/onboarding/supervisor-request` | `profile:manage` | `{ departmentId, position, justification }` | `201 { requestId }` | I2 |
| GET | `/me/profile` | `profile:manage` | – | `ProfileResponse` | I2 |
| PUT | `/me/profile` | `profile:manage` | `{ bio?, researchStatement?, contactLinks: string[], position?, academicDegree?, academicTitle? }` (supervisor-only fields ignored for students) | `204` | I2 |
| PUT | `/me/profile/interests` | `profile:manage` | `{ interestIds: uuid[] }` (1..10) | `204` | I2 |
| GET | `/me/supervisor-requests` | `profile:manage` | – | `[{ id, status, department, position, submittedAt, reviewedAt?, reviewComment? }]` | I2 |
| GET | `/me/profile/interest-suggestions` | `profile:manage` | – | `InterestShort[]` (nearest by embedding) | I3 |

```ts
MeResponse {
  id, email, firstName, lastName, middleName?, initials,
  status: AccountStatus, onboardingCompleted: boolean,
  roles: [{ role: RoleType, profileId, isActive, verificationStatus?: VerificationStatus }],
  permissions: string[],
  student?: { studentId, group: { id, code }, program: { id, code, name }, department?: DepartmentShort, studentCardNumber, gpa? },
  supervisor?: { supervisorId, position, academicDegree?, academicTitle?, departments: DepartmentShort[], verificationStatus },
  admin?: { scope?: { id, kind: 'FACULTY'|'DEPARTMENT', name } }
}
ProfileResponse = MeResponse-like header + { bio?, researchStatement?, contactLinks[], interests: InterestShort[], embeddingUpdatedAt? }
```

Onboarding rules: completing it sets `onboardingCompletedAt` and status `ACTIVE`. A supervisor request also completes onboarding; the user stays without a supervisor role until an admin verifies them. The department of a student's group comes from the group and can't be edited.

## 3. Reference data — `catalog:read` or `profile:manage` [I2]

| Method | Path | Response |
|---|---|---|
| GET | `/structure/departments?active=true` | `DepartmentShort[]` |
| GET | `/structure/programs` | `[{ id, code, name, degreeLevel, durationYears, departments: DepartmentShort[] }]` |
| GET | `/structure/groups?programId=&studyYear=` | `[{ id, code, studyYear, program: {id,code,name}, department?: DepartmentShort }]` |
| GET | `/research-interests?query=` | `InterestShort[]` (flat list with parent label; tree is shallow) |

## 4. Admin — structure (`structure:manage`) [I2]

| Method | Path | Request | Response |
|---|---|---|---|
| GET | `/admin/departments` | – | `[{ id, code, shortName, nameUa, nameEn, headName, supervisorCount, groupCount, isActive }]` |
| POST | `/admin/departments` | `{ code, shortName, nameUa, nameEn, headName }` | `201 { id }` |
| PUT | `/admin/departments/{id}` | same as POST | `204` |
| PATCH | `/admin/departments/{id}/active` | `{ isActive }` | `204` |
| GET | `/admin/programs` | – | `[{ id, code, name, specialtyCode, degreeLevel, durationYears, departments: DepartmentShort[], groupCount, isActive }]` |
| POST | `/admin/programs` | `{ code, name, specialtyCode, degreeLevel, durationYears, departmentIds[] }` | `201 { id }` |
| PUT | `/admin/programs/{id}` | same as POST | `204` |
| GET | `/admin/groups?programId=&unassigned=true` | – | `[{ id, code, admissionYear, studyYear, program, department? }]` (the design shows "3 групи ще не закріплені") |
| POST | `/admin/groups` | `{ code, programId, admissionYear, studyYear }` | `201 { id }` |
| PUT | `/admin/groups/{id}/department` | `{ departmentId }` | `204`. Invariant: the department must support the group's program, else `409 Groups.DepartmentNotInProgram`. |

## 5. Admin — supervisor verification (`supervisors:verify`) [I2]

| Method | Path | Request | Response |
|---|---|---|---|
| GET | `/admin/supervisor-requests?status=PENDING\|REVIEWED` | – | `{ pendingCount, reviewedCount, items: [{ id, user: { id, fullName, initials, email }, department, position, justification, submittedAt, status, reviewedAt?, reviewComment? }] }` |
| POST | `/admin/supervisor-requests/{id}/approve` | – | `204`. Creates or activates the `SupervisorProfile` (VERIFIED), raises `SupervisorVerifiedDomainEvent` (→ notification, audit `ROLE_GRANTED`) and invalidates the permission cache. |
| POST | `/admin/supervisor-requests/{id}/reject` | `{ reason }` | `204` |

## 6. Admin — GPA (`gpa:manage`)

| Method | Path | Request | Response | It. |
|---|---|---|---|---|
| GET | `/admin/students?groupId=&q=` | – | paged `StudentShort[]` | I2 |
| PUT | `/admin/students/{studentId}/gpa` | `{ gpa: number \| null }` (0–100) | `204` (audited with field change) | I2 |
| POST | `/admin/students/gpa/import` | `multipart/form-data` CSV `studentCardNumber,gpa` | `{ updated, skipped: [{ row, reason }] }` | I3 |

## 7. Campaigns

### Read (any ACTIVE user, scoped to campaigns relevant to the user) [I2]

| Method | Path | Response |
|---|---|---|
| GET | `/campaigns` | `[{ id, title, workType, academicYear, targetStudyYear, status }]` |
| GET | `/campaigns/current` | `CampaignContext`, or `204` if there is none. This is the campaign the header shows. Picking order: the `?campaignId=` the SPA stored → the user's single active campaign. |
| GET | `/campaigns/{id}` | `CampaignContext` + `{ program: {id,code,name}, maxPreferences, inviteLimitPerSupervisor, createdAt, organizer }` |

```ts
CampaignContext { id, title, workType, academicYear, targetStudyYear, status, faculty: FacultyShort, stages: StageDto[], openStageTypes: StageType[] }
```

`faculty` is the faculty of the campaign's program. The sidebar shows its `shortName`.

The SPA derives the header's "Зараз: …" label and its deadline note from `stages` and `openStageTypes`.

### Admin (`campaigns:manage`)

| Method | Path | Request | Response | It. |
|---|---|---|---|---|
| POST | `/admin/campaigns` | `{ title, workType, academicYear, targetStudyYear, programId, maxPreferences, inviteLimitPerSupervisor }` | `201 { id }` (DRAFT) | I2 |
| PUT | `/admin/campaigns/{id}` | same (DRAFT only, or limited fields when ACTIVE) | `204` | I2 |
| PUT | `/admin/campaigns/{id}/stages` | `{ stages: [{ type, startsAt, endsAt }] }` (stages may overlap) | `204` | I2 |
| POST | `/admin/campaigns/{id}/activate` | – | `204` | I2 |
| POST | `/admin/campaigns/{id}/advance-stage` | – | `{ closed: StageType[], opened: StageType }`. A closed stage can't be reopened. Participants get notified. | I2 |
| POST | `/admin/campaigns/{id}/archive` | – | `204` | I3 |
| GET | `/admin/campaigns/{id}/readiness` | – | `{ totalStudents, assignedViaInvitation, assignedViaApplication, submittedPreferences, notSubmitted }` | I2 |
| GET | `/admin/campaigns/{id}/quotas` | – | `[{ quotaId, supervisor: SupervisorShort, requestedSlots, approvedSlots, filledSlots, hasPendingChange }]` | I2 |
| PUT | `/admin/campaigns/{id}/quotas/{quotaId}` | `{ approvedSlots }` | `204` | I2 |
| GET | `/admin/campaigns/{id}/dashboard` | – | `DashboardResponse` | I3 |
| POST | `/admin/campaigns/{id}/remind-unsubmitted` | – | `{ notified }` | I3 |

```ts
DashboardResponse {
  asOf,
  kpis: { students, viaInvitations, submitted, notSubmitted, freeSlots, totalSlots, verifiedSupervisors, stageClosesAt },
  dailySubmissions: [{ date, count }],
  demandBySupervisor: [{ supervisor: SupervisorShort, firstChoiceCount, freeSlots }],
  demandByDepartment: [{ department: DepartmentShort, firstChoiceCount, freeSlots }],
  listLengths: [{ length: 1..max, students }],
  attention: [{ level: 'INFO'|'WARNING'|'CRITICAL', title, subtitle, action: { kind, targetId? } }]
}
```

## 8. Supervisor catalog & search (`catalog:read`)

| Method | Path | Request | Response | It. |
|---|---|---|---|---|
| GET | `/campaigns/{id}/supervisors?onlyFree=&departmentId=&q=` | – | `[CatalogRow]` (VERIFIED supervisors with a quota in the campaign) | I2 |
| GET | `/supervisors/{supervisorId}` | – | `{ ...SupervisorShort, bio?, researchStatement?, interests: InterestShort[], contactLinks[] }` | I2 |
| POST | `/campaigns/{id}/supervisors/semantic-search` | `{ query, onlyFree? }` (≤ 1000 chars) | `[CatalogRow & { score: 0..1, highlight: { pre, hit, post } }]`, sorted by score | I3 |

```ts
CatalogRow { supervisor: SupervisorShort, interests: InterestShort[], slots: SlotsInfo, inMyPreferences?: { rank } }
```

## 9. Supervisor quota (`supervisor:quota`) [I2]

| Method | Path | Request | Response |
|---|---|---|---|
| GET | `/campaigns/{id}/my-quota` | – | `{ quotaId, requestedSlots, approvedSlots, filledSlots, freeSlots, filledBy: PersonShort[], pendingChange?: { requestedSlots, submittedAt } }` |
| PUT | `/campaigns/{id}/my-quota` | `{ requestedSlots }` (1..20) | `204`. While `QUOTA_SETUP` is open the request is applied directly. After it closes, the change becomes a pending request for an admin. |

## 10. Invitations (supervisor → student)

| Method | Path | Permission | Request | Response | It. |
|---|---|---|---|---|---|
| GET | `/campaigns/{id}/invitations/sent` | `supervisor:invitations` | – | `{ used, limit, items: [{ id, student: StudentShort, message, status, sentAt, expiresAt, respondedAt?, declineReason? }] }` | I2 |
| GET | `/campaigns/{id}/students?q=&unassignedOnly=true` | `supervisor:invitations` | – | paged `StudentShort[]` (picker for a new invite) | I2 |
| GET | `/campaigns/{id}/students/similar?take=5` | `supervisor:invitations` | – | `[{ student: StudentShort, interests: InterestShort[], score }]` | I3 |
| POST | `/campaigns/{id}/invitations` | `supervisor:invitations` | `{ studentId, message, expiresAt }` (expiresAt ≤ end of the `DIRECT_INVITES` stage) | `201 { id }` | I2 |
| POST | `/invitations/{id}/revoke` | `supervisor:invitations` | – | `204` (PENDING only; returns the slot to the limit) | I2 |
| GET | `/campaigns/{id}/invitations/received` | `student:invitations` | – | `[{ id, supervisor: SupervisorShort, interests: InterestShort[], message, status, sentAt, expiresAt }]` | I2 |
| POST | `/invitations/{id}/accept` | `student:invitations` | – | `{ assignmentId }`. Creates `Assignment(source=INVITATION)` and locks the student's preference list (`LOCKED`, items `CANCELLED`). Needs a free slot. | I2 |
| POST | `/invitations/{id}/decline` | `student:invitations` | `{ reason? }` (only the supervisor sees it) | `204` | I2 |

Rules:
- Count of non-REVOKED invitations ≤ `inviteLimitPerSupervisor` (`409 Invitations.LimitReached`).
- An invitation can't go to a student who is already assigned (`409 Invitations.StudentAlreadyAssigned`).
- Expiry is computed on read in I2: a PENDING invitation past `expiresAt` is returned as `EXPIRED`. A background job persists it in I3 (BE-30).

## 11. Preferences = student applications (`student:preferences`) [I2]

| Method | Path | Request | Response |
|---|---|---|---|
| GET | `/campaigns/{id}/preferences/me` | – | `PreferenceListResponse` (an empty DRAFT if there is none) |
| PUT | `/campaigns/{id}/preferences/me` | `{ items: [{ supervisorId, motivation? }] }`: ordered, index = rank, length ≤ `maxPreferences`, no duplicates | `PreferenceListResponse`. The SPA autosaves with a debounce. Allowed only in `DRAFT` or `SUBMITTED` while `PRIORITY_SUBMISSION` is open. Editing a SUBMITTED list keeps it SUBMITTED. Once a supervisor has accepted or rejected an item, the list can't be edited (`409 Preferences.AlreadyReviewed`); it can still be withdrawn unless an item is ACCEPTED. |
| POST | `/campaigns/{id}/preferences/me/submit` | – | `PreferenceListResponse`. The rank‑1 item becomes `PENDING`, the rest `QUEUED`. |
| POST | `/campaigns/{id}/preferences/me/withdraw` | – | `PreferenceListResponse`. Back to DRAFT; items return to the not-yet-sent state. Only while no item is ACCEPTED. |

```ts
PreferenceListResponse {
  id?, status: PreferenceListStatus, submittedAt?, updatedAt?, maxPreferences, closesAt,
  lockedReason?: 'ASSIGNED_VIA_INVITATION' | 'STAGE_CLOSED',
  items: [{ rank, supervisor: SupervisorShort, slots: SlotsInfo, motivation?, status?: PreferenceItemStatus, decisionComment?, semanticScore? }]
}
```

## 12. Applications review (`supervisor:applications`) [I2]

| Method | Path | Request | Response |
|---|---|---|---|
| GET | `/campaigns/{id}/applications?sort=gpa\|score&status=` | – | `{ slots: SlotsInfo, filledBy: PersonShort[], items: [ApplicationRow] }` |
| POST | `/applications/{preferenceItemId}/accept` | – | `{ assignmentId }`. Needs `freeSlots > 0` (`409 Quotas.NoFreeSlots`). The student's other items become `CANCELLED` and the list `LOCKED`. |
| POST | `/applications/{preferenceItemId}/reject` | `{ comment? }` | `204`. The student's next item by rank becomes `PENDING`. |

```ts
ApplicationRow { id /* preferenceItemId */, student: StudentShort, interests: InterestShort[], motivation?, submittedAt,
                 semanticScore?, status: PreferenceItemStatus, mutualInvitation: boolean }
```

The student's rank is **never** sent to supervisors. Only items in `PENDING`, `ACCEPTED` or `REJECTED` status are listed; QUEUED items stay hidden until the cascade reaches them. Undoing a rejection is out of scope (see Open questions in the plan).

## 13. Assignments

| Method | Path | Permission | Response | It. |
|---|---|---|---|---|
| GET | `/campaigns/{id}/assignments/me` | `student:preferences` | `{ id, supervisor: SupervisorShort, source: AssignmentSource, status, assignedAt, matchedPreferenceRank? }`, or `204` | I2 |
| GET | `/campaigns/{id}/my-students` | `supervisor:applications` | `[{ assignmentId, student: StudentShort, source, assignedAt, topicStatus?: TopicStatus, documentStatus?: SignatureStatus }]` | I2 |
| GET | `/admin/campaigns/{id}/assignments?status=&supervisorId=` | `allocation:correct` | paged `[{ id, student, supervisor, source, status, assignedAt }]` + `unassignedStudents: StudentShort[]` | I3 |
| POST | `/admin/campaigns/{id}/assignments/manual` | `allocation:correct` | `{ studentId, supervisorId, reason }` → `{ assignmentId }`. The previous assignment is `SUPERSEDED` (audit `MANUAL_CORRECTION`, WARNING). Allowed during `MANUAL_CORRECTION`. | I3 |

## 14. Activity [I2]

| Method | Path | Permission | Response |
|---|---|---|---|
| GET | `/campaigns/{id}/activity/me?take=10` | authenticated | `[{ occurredAt, text, kind }]`, built from the user's audit entries + notifications (student home "Остання активність") |

## 15. Topics [I3]

| Method | Path | Permission | Request | Response |
|---|---|---|---|---|
| GET | `/assignments/{id}/topics` | `student:topics` or `supervisor:topics` (party to the assignment) | – | `{ current?: TopicVersion, history: TopicVersion[] }` |
| POST | `/assignments/{id}/topics` | `student:topics` | `{ titleUa, titleEn, annotation }` (annotation ≤ 1500) | `201 TopicVersion`. Only when there is no topic yet or the last one is `REVISION_REQUESTED`/`REJECTED`. |
| POST | `/topics/{id}/approve` | `supervisor:topics` | `{ comment? }` | `204` |
| POST | `/topics/{id}/request-revision` | `supervisor:topics` | `{ comment }` | `204` |
| POST | `/topics/{id}/reject` | `supervisor:topics` | `{ comment }` | `204` |

`TopicVersion { id, version, titleUa, titleEn, annotation, status, proposedAt, reviewedAt?, reviewComment? }`. Drafts are stored only on the frontend (localStorage); the domain has no draft status.

## 16. Documents [I3]

| Method | Path | Permission | Request | Response |
|---|---|---|---|---|
| GET | `/assignments/{id}/documents` | party to the assignment | – | `[DocumentDto]` |
| POST | `/assignments/{id}/documents` | `student:topics` | `{ type: 'TOPIC_APPLICATION', format: 'PDF'\|'DOCX' }` | `201 DocumentDto`. Needs an APPROVED topic. |
| GET | `/documents/{id}/download` | party to the assignment | – | file stream (audit `DOCUMENT_EXPORT`) |
| POST | `/documents/{id}/sign` | party to the assignment | `{ signature?: base64 }` (KEP stub in I3) | `DocumentDto` |

`DocumentDto { id, type, format, fileName, sizeBytes, checksum, generatedAt, template: { name, version }, signatureStatus }`

## 17. Notifications [I3]

Created by domain-event handlers that the outbox processor runs.

| Method | Path | Response |
|---|---|---|
| GET | `/notifications?unreadOnly=&take=20` | `{ unreadCount, items: [{ id, type: NotificationType, title, body?, link?, createdAt, readAt? }] }` |
| POST | `/notifications/{id}/read` | `204` |
| POST | `/notifications/read-all` | `204` |

## 18. Audit log (`audit:read`) [I3]

| Method | Path | Response |
|---|---|---|
| GET | `/admin/audit?outcome=&action=&severity=&actorId=&entityType=&from=&to=&cursor=` | `{ items: [AuditRow], nextCursor? }` |
| GET | `/admin/audit/{id}` | `AuditRow & { changes: [{ fieldName, oldValue, newValue }], correlationId, requestId, ipAddress, userAgent, entityType, entityId }` |
| GET | `/admin/audit/export.csv?…same filters` | `text/csv` (audit `EXPORT_DATA`) |

`AuditRow { id, occurredAt, actor?: { id, fullName }, actorRole?, action: AuditAction, message, outcome: AuditOutcome, severity: AuditSeverity, entityType, entityId }`

---

## Endpoint → task index

| Area | Tasks |
|---|---|
| Auth, `GET /me` | BE-6 |
| Onboarding, profile | BE-7, BE-8 |
| Reference data | BE-9 |
| Admin structure | BE-10 |
| Verification | BE-11 |
| Campaigns + readiness + quotas (admin) | BE-12, BE-13 |
| Catalog | BE-14 (semantic: BE-22) |
| Quota (supervisor) | BE-13 |
| Invitations | BE-15 (similar students: BE-22) |
| Preferences | BE-16 |
| Applications | BE-17 |
| Assignments read, activity | BE-18 |
| GPA | BE-20 (import: BE-32) |
| Manual correction | BE-26 |
| Topics | BE-23 |
| Documents | BE-24, BE-25 |
| Dashboard, reminders | BE-27, BE-30 |
| Notifications | BE-29 |
| Audit | BE-19 (writer), BE-28 (query) |
| Password reset | BE-31 |
