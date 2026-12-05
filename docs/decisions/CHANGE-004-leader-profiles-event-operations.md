# CHANGE-004 · Leader profiles and published event operations

**Approved:** 2026-12-02 by the product stakeholder in the planning conversation.
**Scope:** [Leader profiles and event operations](../../specs/016-leader-profiles-event-operations/spec.md).

| Existing policy | Approved change |
| --- | --- |
| The event edit flow uses rescheduling after publication. | Admin may edit same-day logistics, including pickup, location, and times. Compare both start and end on the Cairo calendar. A same-day edit preserves the current cycle, availability, and roster and notifies affected people. A date change retains the existing staffing rotation. |
| Chief appointment is a draft operation and post-publication delegation is deferred. | Admin may nominate a replacement while Published. The successor takes over on acceptance. Exactly one Chief is active throughout. Handoff preserves existing event data and audit. Completed ends handoffs. Completion expires a pending successor offer and leaves the current Chief in charge of ratings. |
| A Chief rating is unique per rater and Leader. | One Chief rating exists per event and Leader. A replacement Chief completes the outstanding ratings and existing ratings retain original authorship. |
| Registration captures account credentials and waits for approval. | Require all applicable personal details and a photo at signup. Preserve Admin approval. Existing Leader sessions require a photo setup path. Backfill synthetic photos for demo accounts of every role. |
| Published announcements and assignment use established notification and staffing rules. | Personal invitations add a separate notification and count. Recipients use the existing availability response. Direct assignment may still place an eligible Leader who marked Not Available. |
| Candidate history provides factual participation records. | Assigned Chiefs may see contact and profile data for staffing-eligible candidates and full Admin-reviewed incident narratives explicitly linked to them. Leaders see their own stars and marked comments. Track attendance and commitment from documented outcomes, with all Leader withdrawals after assignment counted against commitment. |

This record supersedes the affected behavior in the [lifecycle specification](../requirements/LIFECYCLE_SPECIFICATION.md), [scheduling feature](../../specs/011-event-reschedule-cycle-rotation/spec.md), and [CHANGE-003](CHANGE-003-v1-remaining-slice-policy.md). Admin still publishes after a Chief accepts, and existing schedule cancellation and manual completion authority applies.
