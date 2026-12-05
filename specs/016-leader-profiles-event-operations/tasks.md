# Tasks: Leader Profiles and Event Operations

**Inputs**: [spec](spec.md), [plan](plan.md), [research](research.md), [data model](data-model.md), [contracts](contracts/api.md), [verification](quickstart.md)

Each story can be tested in isolation. The first release includes all approved stories.

## Phase 1 · Setup

- [X] T001 Review and approve the requirements and proposed defaults in `specs/016-leader-profiles-event-operations/spec.md` and `specs/016-leader-profiles-event-operations/research.md`.
- [X] T002 Draft and approve a locked lifecycle amendment under `docs/decisions/` for same-day edits, Chief handoff, closeout cutoff, and original rating authorship. Trace it to `docs/requirements/LIFECYCLE_SPECIFICATION.md` and `specs/011-event-reschedule-cycle-rotation/spec.md`.
- [X] T003 Confirm the integration commit, target migration head, disposable SQL test setup, and upload limits in `docs/deployment/VERCEL_MONSTERASP_SQL.md` and `specs/016-leader-profiles-event-operations/quickstart.md`.

## Phase 2 · Foundation

- [X] T004 Define additive profiles, photos, invitations, incident subjects, logistics, and handoff states in `src/Infrastructure/Persistence/CarpediemDbContext.cs` and `src/Infrastructure/Persistence/Migrations/`. Keep legacy nullable fields and current lifecycle rows readable.
- [X] T005 Preflight existing Chief ratings, enforce the filtered event-and-subject uniqueness after duplicate resolution, and keep current Leader-to-event uniqueness in `src/Infrastructure/Persistence/EngagementConfiguration.cs` and `src/Infrastructure/Persistence/Migrations/`.
- [X] T006 Identify and reuse event and candidate eligibility checks for new reads and writes. Design a common transaction guard for handoff, closeout, cancellation, and competing placements in `src/Infrastructure/Persistence/`.

## Phase 3 · US1 Signup and demo access

Independent check: complete and incomplete signups, pending approval, and existing sign-in work with synthetic data.

- [X] T007 [US1] Add missing and invalid photo, incomplete profile, retry, atomic persistence, and pending approval tests in `tests/Carpediem.Api.IntegrationTests/Identity/AccountManagementTests.cs`.
- [X] T008 [US1] Implement upload validation, atomic profile registration, and duplicate handling in `src/Carpediem.Web/Endpoints/AccountEndpoints.cs` and Identity services under `src/Modules/Identity/`.
- [X] T009 [US1] Add self-profile editing, role-protected photo reads, and missing-photo recovery with an API completeness guard in `src/Carpediem.Web/Endpoints/LeaderHistoryEndpoints.cs` and `src/Carpediem.Web/Endpoints/SessionEndpoints.cs`.
- [X] T010 [US1] Build the accessible signup and photo recovery screens in `frontend/src/app/features/accounts/register.component.ts`, `frontend/src/app/features/leader-history/`, and `frontend/src/app/core/auth/`.
- [X] T011 [US1] Prepare an audited, repeatable demo photo backfill under `deploy/`. Verify coverage across roles, existing valid photos, retries, and legacy sign-in in a synthetic rehearsal.

## Phase 4 · US2 Candidate review and invitations

Independent check: an assigned Chief reads and invites eligible candidates. An unrelated Chief is denied, and an invitation does not change availability or placement.

- [X] T012 [US2] Add role and eligibility checks to `tests/Carpediem.Api.IntegrationTests/Identity/LeaderHistoryTests.cs` and invitation retries and assignment preservation to `tests/Carpediem.Api.IntegrationTests/Staffing/`.
- [X] T013 [US2] Extend the staffing-context profile and photo access in `src/Infrastructure/Persistence/EfLeaderHistoryStore.cs` and `src/Carpediem.Web/Endpoints/LeaderHistoryEndpoints.cs`, reusing the same eligibility rules as staffing.
- [X] T014 [P] [US2] Add the distinct authorized invitation command, notification, and deduplication in `src/Carpediem.Web/Endpoints/` and `src/Infrastructure/Notifications/`. Link to the existing availability route.
- [X] T015 [US2] Add candidate details and invitation actions in `frontend/src/app/features/team-selection/`. Verify the existing direct assignment of a Not Available Leader with `tests/Carpediem.Api.IntegrationTests/Staffing/EventDirectAssignmentTests.cs`.

## Phase 5 · US3 History, feedback, and incidents

Independent check: a Leader sees their own approved feedback and measures, and an assigned Chief sees reviewed incident narratives for eligible candidates only.

- [X] T016 [US3] Add fixtures for corrected attendance, no-show, withdrawal, event resets, rejoining, missing evidence, and zero denominator in `tests/Carpediem.Api.IntegrationTests/Identity/LeaderHistoryTests.cs`.
- [X] T017 [US3] Implement period and aggregate projections, distinct announcement and invitation counts, and raw totals alongside rates in `src/Infrastructure/Persistence/EfLeaderHistoryStore.cs`.
- [X] T018 [P] [US3] Add explicitly shared incoming comments, rating queue state, and Admin-reviewed subject reports in `src/Carpediem.Web/Endpoints/FeedbackEndpoints.cs` and `src/Carpediem.Web/Endpoints/IncidentEndpoints.cs`. Extend `tests/Carpediem.Api.IntegrationTests/Engagement/EngagementApiTests.cs` for role visibility and cross-author duplicates.
- [X] T019 [US3] Show the new profile totals, received ratings, shared comments, and role-specific incident information in `frontend/src/app/features/leader-history/` and `frontend/src/app/features/engagement/`.

## Phase 6 · US4 Published logistics and Chief handoff

Independent check: Admin updates same-day logistics without roster loss. Completion and acceptance races preserve one active Chief and the rating rules.

- [X] T020 [US4] Add Cairo date-pair boundary and preserved-roster cases to `tests/Carpediem.Api.IntegrationTests/` and `tests/Carpediem.Domain.Tests/Events/`. Cover an overnight event and a UTC-midnight crossing.
- [X] T021 [P] [US4] Add manual and scheduled completion race, conflicting successor placement, acceptance replay, and authority transfer tests in `tests/Carpediem.Api.IntegrationTests/Events/EventCompletionTests.cs` and `tests/Carpediem.Api.IntegrationTests/ChiefLeaderResponses/ChiefLeaderResponseTests.cs`.
- [X] T022 [US4] Implement same-day logistics edits, private change auditing, and retained-cycle notifications in `src/Carpediem.Web/Endpoints/EventRescheduleEndpoints.cs` and `src/Infrastructure/Persistence/EfEventRescheduleStore.cs`.
- [X] T023 [US4] Implement Admin nomination, successor response, expired offers, and one active Chief in `src/Infrastructure/Persistence/EfChiefLeaderAppointmentStore.cs`, `src/Infrastructure/Persistence/EfChiefLeaderResponseStore.cs`, and `src/Infrastructure/Persistence/EfEventCompletionStore.cs`. Use the shared guard for cancellation and conflicting staffing.
- [X] T024 [US4] Add Admin and Chief controls to `frontend/src/app/features/chief-leader-appointment/`, `frontend/src/app/features/operational-dashboard/`, and the existing event logistics workspace. Verify cutoff and notification text.

## Phase 7 · Combined release verification

- [X] T025 Run the synthetic cross-role flow and negative authorization checks in `tests/e2e/` using `specs/016-leader-profiles-event-operations/quickstart.md`.
- [X] T026 Regenerate the migration script under `deploy/migrations/`, rehearse upgrade and rollback on a copy, run convergence, and review findings against the approved specification.
- [ ] T027 After hosted rollout is authorized, verify actual API and frontend revisions, migrate and backfill the demo, enable enforcement, and record hosted smoke evidence in `specs/016-leader-profiles-event-operations/quickstart.md`.

## Dependencies

Setup and data foundation precede story work. US2 consumes the US1 profile read model. US3 consumes invitation records and the rating uniqueness guarantee. US4 can develop its lifecycle and scheduling tests alongside profile work, but rating ownership must pass US3 and US4 together. Parallel tasks require separate files or explicit coordination where they share a contract. Merge all four stories before the combined release check.
