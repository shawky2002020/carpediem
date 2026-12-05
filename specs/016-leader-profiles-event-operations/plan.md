# Implementation Plan: Leader Profiles and Event Operations

**Branch**: `codex/leader-profiles-event-operations`
**Date**: 2026-12-02
**Status**: Approved 2026-12-02
**Baseline**: `origin/main` at `fcd99bb`
**Spec**: [Feature specification](spec.md)

## Summary

Deliver all approved profile and event operations changes in one release. Build them in dependency order, then verify the combined path across Leader, Chief Leader, and Admin roles before deploying to the hosted demo.

## Technical context

- ASP.NET Core 10 and EF Core 10 modular monolith, SQL Server, and Angular 22. Keep the same-origin Vercel API rewrite and the existing hosted .NET API.
- Extend Identity-owned profile data, Events-owned lifecycle, Staffing-owned eligibility, and existing Engagement and Notifications services. Reuse role checks and SQL projections.
- Use xUnit domain and SQL integration tests, Angular tests, and Playwright. Use synthetic accounts and files. Project sizing from discovery is 100–150 Leaders, 10–15 Chiefs, and one or two Admins for this operating model.
- Keep candidate list queries paged and omit photo bytes and sensitive detail text from list payloads. Serve private photo content through authorized detail requests.

## Constitution check

| Gate | Design |
| --- | --- |
| Spec-driven and locked business rules | Review this draft and approve a formal lifecycle change record before changing the locked Chief appointment and scheduling rules. |
| Modular ownership and integrity | Keep existing modules. Use additive EF migrations, transactional invariants, and database constraints for verified uniqueness. |
| Authorization and privacy | Enforce profile completeness and event access on the API. Use explicit field allowlists, scoped photo delivery, and negative RBAC tests. |
| Audit and historic records | Preserve event cycles, prior Chief authorship and assignment history. Record actor, transition, and affected event for privileged changes. |
| Mobile, accessibility, and testing | Keep the existing Angular design system. Verify mobile upload, keyboard use, error focus, role-specific text, and visible next actions. Run targeted domain, SQL/API, Angular, and browser tests. |
| Rollout | Rehearse an additive migration and private demo backfill. Coordinate API and frontend activation. Preserve data during application rollback. |

Design review found no need for a new service or architecture exception. Product approval is recorded in the planning conversation and CHANGE-004.

## Project structure

| Area | Paths |
| --- | --- |
| Web contracts and security | `src/Carpediem.Web/Endpoints/`, `src/Carpediem.Web/Workers/` |
| Domain, policies, and storage | `src/Modules/`, `src/Infrastructure/Persistence/`, `src/Infrastructure/Notifications/` |
| Angular flows | `frontend/src/app/features/`, `frontend/src/app/core/auth/` |
| Verification and deployment | `tests/Carpediem.Domain.Tests/`, `tests/Carpediem.Api.IntegrationTests/`, `tests/e2e/`, `deploy/` |

## Build sequence

1. Approve the specification, review proposed defaults, and approve the locked lifecycle change record. Pin the integration commit and verify the target SQL migration head.
2. Build signup, self-profile editing, authorized photo delivery, and an idempotent demo photo backfill. Keep the new requirement inactive on the hosted demo until coverage and deployment compatibility are verified.
3. Add the event-scoped candidate read model and contact details. Extend event notifications with personal invitations linked to the existing availability screen.
4. Extend factual history and aggregate counts, approved incident reports, and incoming ratings. Keep missing historic evidence visible. Prepare cross-author rating uniqueness and prove legacy data can be migrated.
5. Add Admin same-day logistics and Chief handoff. Coordinate changes to event status authority, rating task ownership, audit, and notification behavior.
6. Rehearse upgrade and rollback locally. Run the combined walkthrough. After rollout authorization, apply the hosted migration, backfill and verify the complete demo directory, deploy a compatible API and frontend pair, then enable enforcement and smoke-test all roles.

Execution dependencies and named targets are in [tasks](tasks.md). The [data model](data-model.md), [contracts](contracts/api.md), and [verification guide](quickstart.md) cover implementation boundaries.

## Decisions at review

The Completed cutoff, all-role demo photo backfill, and single release are settled. Review pending-offer expiry, applicable-field fallback, join date, metric counting and display, incident metadata disclosure, and editable profile fields together using the recommended defaults in [research](research.md). Keep separate changes to cancellation or completion authority, historic Chief ratings access, and a ratings deadline outside implementation until approved. The discovery report remains the backlog for other gaps.

## Rollout and rollback

Apply nullable additive schema before compatibility changes and inventory duplicate ratings before installing stricter uniqueness. Backfill synthetic photos in batches with repeatable account matching and counts. Prove signup and sign-in across the hosted proxy before requiring the new contract. Keep database additions and audit history if a binary rollback is needed. Before rollback, verify the old build can safely read any newly written lifecycle states, or use a forward fix when it cannot.
