# Data model

All changes use additive SQL migrations. Reuse existing identifiers, role grants, attendance facts, staffing cycles, event notifications, and auditing.

| Record | Proposed fields and constraints |
| --- | --- |
| Leader profile | One per Identity user. Full name, phone, location, school and university with explicit applicability, skills or tags, languages, first approved join date, and a concurrency version. Keep account email and role in Identity. Legacy fields can remain unknown until completed. |
| Profile photo | One current photo per account of any role. Store normalized bytes, safe media type and dimensions, upload timestamp, and version. Accept decoded supported raster images within the approved size and pixel limits. Strip private image metadata. Keep private delivery separate from list reads. |
| Personal event invitation | Event, current staffing cycle, recipient, assigned Chief's user ID, timestamp, and notification linkage. Proposed unique key is cycle and recipient. A retry reads the existing invitation. Announcement counts come from recipient-scoped publication notifications where available. |
| Event logistics | Add nullable pickup or meeting details. Record actor, previous/new values or protected references, and timestamp for changes. Store the applicable schedule and version on the existing event. Keep existing cycle start/end reads consistent when the cycle is retained. |
| Chief appointment | Use separate Active and Pending protections. A Published event may have one incumbent and one pending successor. Within the transition, retire the incumbent and activate the successor. Proposed Superseded and Expired states keep role history and close a pending offer at completion. Update status checks and indexes together. |
| Chief rating | Preserve event, Leader subject, original rater, rating, and authored timestamp. Save explicit comment sharing, defaulting prior text to private. Use a filtered unique key for Chief ratings on event and Leader. Existing Leader-to-event ratings keep their author-based uniqueness. |
| Incident subject | Link the incident to the Leader it is about. Validate subject eligibility under the reporting policy. Existing unlinked reports remain event records. Review timestamp and reviewer come from the existing review record. |
| History projection | Compute on read. Return raw counts alongside rates and evidence coverage. Distinguish latest corrected attendance, verified Leader withdrawal, organization cancellation, and superseded placement. Never infer no-show from missing attendance. |

## State and count invariants

- A signup transaction creates the account, Leader grant, completed registration profile, photo, and audit together. Pending approval remains separate from photo completeness. An existing Leader can authenticate and access photo setup and sign-out while the photo is missing.
- Chief candidate profile, photo, and contact reads use the active Chief assignment and current staffing eligibility. Historical incident visibility requires a subject link to that candidate and a recorded Admin review. It never derives from the identity of the reporter.
- Handoff is only possible while Published. Both completion paths and handoff use the same event transaction guard. Guard competing staffing writes so successor acceptance cannot overlap with a placement for the same person. If completion wins, expire the pending offer atomically and retain the incumbent. If acceptance wins, the successor is the only active Chief and retains outstanding rating ownership on completion.
- Proposed history counting: final Available response per observed cycle, targeted invitation per cycle, announcements by historical event and recipient, distinct activated placements as confirmed, and selection based on recorded assignment source. Treat superseded placements and organization cancellation separately and preserve genuine Leader withdrawals from older cycles.
- Proposed rates: attendance is Attended divided by Attended plus No-show. Commitment adds all Leader withdrawals after assignment to that denominator. Use latest corrected outcomes. Count each placement outcome once. For a zero denominator, display No recorded outcomes. Document which historical counts have complete evidence before exposing totals.
