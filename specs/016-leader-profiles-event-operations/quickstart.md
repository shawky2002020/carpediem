# Verification guide

Run these checks during implementation with synthetic data. The combined release needs all four user stories.

## Local checks

- Install the repository's .NET and Node versions. Run the local stack from the repository root with `npm run dev` as described in the README, using a disposable migrated SQL database.
- Run `dotnet test Carpediem.slnx` where SQL integration prerequisites are available. Run `npm --prefix frontend test -- --watch=false` and `npm --prefix frontend run build`. Run the isolated Playwright project from `tests/e2e` using the repository configuration.
- Rehearse the upgrade from the previously released schema. Inventory Chief rating duplicates before installing stricter uniqueness. Exercise a second migration or backfill run and verify it performs no duplicate work.

## One combined scenario

1. On mobile, submit a signup without a photo and with an invalid image. Verify a pending account is absent. Submit complete details and a valid synthetic photo, repeat the submission, verify one pending account, and approve it as Admin.
2. Verify every demo role can sign in after backfill. With a separate legacy fixture missing a photo, verify photo setup can be reached and restricted operations fail until setup is complete.
3. Admin creates and submits an event, Chief A accepts, Admin publishes. Chief A reads eligible candidates including a nonresponder and a Leader marked Not Available. Chief B has no access. Send a personal invitation and retry it. The Leader sees one personal invitation and one announcement, and the notification opens availability.
4. Record availability and add roster placements. Admin changes a same-day pickup or time and checks the same roster and responses plus one notification per affected recipient. Separately, a Cairo date change rotates the staffing cycle. Cover an overnight edit whose UTC date differs from the Cairo date.
5. Admin nominates Chief B. Accept while Published and check a single active Chief, retained roster, one audit, and outgoing access removed. Verify manual and scheduled completion racing acceptance in both commit orders. Verify a candidate with a new roster placement cannot take over until the conflict is resolved.
6. Complete the event with Chief B active. Verify a Completed event refuses any new handoff or acceptance of a pending offer. Use a separate mixed-author history case with one rating from Chief A and one unrated Leader. Verify only the outstanding rating is allowed, the original author survives, and a duplicate Chief rating conflicts. Test independent Leader-to-event ratings too.
7. Use fixtures for eight attended placements, one no-show, and one withdrawal. Verify 89% attendance and 80% commitment. Verify an Admin cancellation or automatic reset does not become a Leader withdrawal. Check shareable comments and photo and incident authorization with unrelated roles.
8. Before a hosted rollout, validate a synthetic allowed upload through the Vercel rewrite, verify demo photo coverage and both frontend and backend revisions, and run role-specific sign-in and one full smoke walk. Keep account details and photo bytes out of logs and test artifacts.

## Release evidence

### Local release rehearsal · 2026-12-02

- Verified the working tree on `codex/leader-profiles-event-operations`, based on `fcd99bb`. The migration head is `20261202204543_LeaderProfilesEventOperations`. A disposable SQL Server database preserved three synthetic accounts and their role grants through the previous schema, upgrade, rollback, and second upgrade.
- The separate photo backfill rehearsal generated three distinct portraits for the Admin, Chief Leader, and Leader fixtures. A repeat added zero photos and preserved all three. Photo enforcement blocked a separate legacy Leader until setup completed.
- Passed 102 domain and 202 SQL-backed API tests. These include handoff and closeout races, authorization, reviewed incident disclosure, original rating authorship, and the successor's outstanding rating queue.
- Passed 112 Angular tests and the production build. Passed 35 targeted Playwright cases across desktop and 320, 360, 390, and 430 pixel viewports. Profile checks included keyboard navigation and scoped axe checks.
- A separate live browser and API walkthrough used a disposable local stack with real authentication and SQL. It passed mobile signup, rejection and retry, Admin approval, legacy photo recovery, event publication, Chief-only candidate access, invitation and direct assignment, same-day pickup, Chief handoff, the Completed cutoff, and Leader-visible feedback.

### Hosted rollout

Pending rollout authorization. Record the release commit, deployed API and frontend revisions, proxy upload check, all-role demo photo inventory, and sign-in and workflow smoke results against the hosted target. Keep account credentials, inventory IDs, and photo bytes out of the release evidence.
