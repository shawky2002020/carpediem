# Feature Specification: Leader Profiles and Event Operations

**Feature branch**: `codex/leader-profiles-event-operations`
**Created**: 2026-12-02
**Status**: Approved 2026-12-02
**Inputs**: [Discovery gap report](https://chatgpt.com/space/page_216ae5e918888191a5826d313202b701), [planning brief](https://chatgpt.com/space/page_e36fe4daa1288191b459b92ffdc4bb65), role workflow review, and subsequent decisions in chat.

## User scenarios and testing

| Story | Need | Independent acceptance scenario |
| --- | --- | --- |
| US1 · Signup and demo access (P1) | A Leader supplies their full profile at signup, and demo users can continue to sign in after the release. | Reject an incomplete signup without leaving a pending account. Accept a complete signup with a valid photo, hold it for Admin approval, and verify the backfill covers Admin, Chief Leader, and Leader accounts. |
| US2 · Candidate review and personal invitations (P1) | A Chief can review and contact eligible candidates and personally invite someone to respond. | The assigned Chief can see an eligible candidate's profile, contact details, and history, including for a candidate who said Not Available or did not respond. An unrelated Chief is denied. The invitation opens the existing availability screen. |
| US3 · Profile history and feedback (P1) | Leaders can see their record and shareable feedback. Assigned Chiefs can read relevant candidate records. | Verify counts and rates against known outcomes. The Leader sees their own stars and marked comments. The assigned Chief sees the full report for a past Admin-reviewed incident about the candidate. |
| US4 · Published event operations (P1) | Admin can update logistics and appoint a replacement Chief when the event is published. | A same-day pickup or time change retains the roster and notifies affected people. A replacement accepts while Published and takes over in one step. A replacement cannot be appointed or accepted once Completed. Prior ratings keep their authors and the replacement can finish outstanding ones after the event closes. |

## Requirements

- **FR-001** Require the account credentials and all applicable personal details at Leader signup. Collect full name, photo, phone, email, location, skills or tags, school, university, and languages. Assign the role and record join date in the app.
- **FR-002** Invalid or incomplete signup creates no pending account. A valid signup creates a single pending account that requires Admin approval. Retries preserve the original submission and the existing generic duplicate response.
- **FR-003** Require a photo from existing Leaders. A signed-in Leader missing a photo can complete photo setup before continuing. Assign a valid synthetic photo to every hosted demo account missing one before enforcement. Count all roles and preserve valid photos already present.
- **FR-004** During staffing, allow the event's assigned Chief to see profile, factual history, phone, and email for eligible candidates, including everyone eligible for direct assignment. Check event authority and candidate eligibility at every read, including photo reads.
- **FR-005** Preserve direct assignment for an eligible Leader who marked Not Available. Placement is immediate, the Leader is notified, and the original response remains in the audit. The existing withdrawal path remains available.
- **FR-006** Count event announcements and personal invitations separately per recipient. An assigned Chief sends a personal invitation to an eligible Leader. The invitation opens the existing Available or Not Available response and creates neither a response nor a placement.
- **FR-007** Show availability, selection, confirmation, attendance, no-show, withdrawal, and invitation counts, the last event date, event history, and attendance and commitment rates. Every Leader withdrawal after assignment counts against commitment regardless of timing. Separate organization cancellation and staffing resets from Leader withdrawals. Identify missing historical evidence.
- **FR-008** A Leader sees their own star ratings and explicitly marked comments. Keep each submitted rating's original author. A Chief taking over an event finishes ratings for eligible Leaders who are still unrated, with one Chief rating per Leader and event.
- **FR-009** An assigned Chief can read the full past incident report about an eligible candidate after an Admin reviews it. Store explicit incident subjects separately from reporters. Preserve existing event and Admin incident access rules.
- **FR-010** Preserve Admin event submission, Chief acceptance, and explicit Admin publication in that order. One or two Admins is a planning assumption for the operating model.
- **FR-011** Admin updates same-day logistics such as the pickup point, location, or time. This preserves the active staffing cycle, availability, and roster and notifies affected people. A change of Cairo calendar dates follows the existing date-reschedule path.
- **FR-012** Admin can nominate a replacement Chief while an event is Published. Transfer event authority on the successor's acceptance and retain the event, staffing cycle, roster, and history. Completed ends handoffs, including activation of a pending successor. Existing acceptance, role, and roster eligibility rules still apply.

## Edge cases

- Invalid or oversized photo, repeated registration, older account without a photo, and a staff member whose event authority changes.
- A candidate reported an incident about another person. The report belongs to the subject's candidate history.
- Duplicate invite, rescheduled event, no observed outcomes, and a withdrawal followed by a later placement.
- Manual or scheduled completion races successor acceptance. Exactly one order is recorded. A Chief who accepted before completion may rate after closeout.
- A same-day change spans UTC midnight or changes an overnight event's Cairo end date.

## Key entities

Account profile and photo, placement and staffing cycle, announcement and invitation, Leader participation history, Chief appointment and handoff, event logistics, event feedback, and incident subject.

## Success criteria

- A synthetic mobile signup with every applicable detail reaches Pending and requires Admin approval. Every hosted demo account with a missing photo receives one before enforcement.
- An assigned Chief can view and contact eligible staffing candidates. An unrelated Chief cannot open the same profile or photo through the event.
- A Leader who received an announcement and a personal invitation sees both counts. Retrying delivery does not increase either count.
- Eight attendances, one no-show, and one Leader withdrawal produce 89% attendance and 80% commitment under the proposed rate definitions.
- A logistics update leaves the roster and availability intact. A Chief handoff changes event authority once and preserves rating authorship. A Completed event rejects further handoffs.

## Scope and review

Deliver the approved stories together. The gap report retains discovery items with unresolved policy or scope, including Maybe, separate final confirmation, broad dashboard expansion, new Admin powers, and general reports. The [research notes](research.md) mark proposed details for review. The product stakeholder approved this package and the proposed defaults on 2026-12-02.
