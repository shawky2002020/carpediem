# HTTP and interface contracts

**Status:** Proposed for review. Keep existing API prefixes, cookie and antiforgery conventions, and RFC 7807 errors. Finalize named routes and OpenAPI definitions with implementation.

| Operation | Contract and authorization |
| --- | --- |
| Signup | Extend existing POST `/api/accounts/register` for multipart personal details plus a required valid image. A valid or valid duplicate request uses the existing generic 202 response. Field and photo errors use the existing problem format. Keep registration rate limiting. |
| Own profile and photo | Extend the existing self-profile reads and add owner write and photo endpoints. Incomplete existing Leaders have a limited session for photo setup and sign-out. Protect profile writes with antiforgery and a version. Serve normalized photos through an authorized same-origin endpoint with private caching rules. |
| Candidate profile | Extend the event-scoped Leader history request or the staffing detail contract after checking module ownership. Derive the candidate during the request. The assigned Chief receives role-approved profile fields, contact, factual history, and reviewed full incident narratives under the agreed rules. A foreign Chief, inactive outsider, or unauthorized ID cannot use a direct link to read a profile or photo. |
| Personal event invitation | Add the Chief-scoped POST under the event's staffing routes. Validate event status, active Chief, and recipient eligibility. Persist once and send a distinct in-app notification pointing to current availability. Return no contact payload from the send action. |
| Incident subject and review | Extend the existing event incident action to associate an eligible subject. The Admin review still governs disclosure to candidate history. Legacy unlinked reports stay event-scoped. Keep reporter identity and internal review notes outside the candidate view under the proposed default. |
| Chief rating | Extend the existing Leader rating submission with an explicit share-comment flag and the feedback context with completion state for each Leader. Return conflict for an existing Chief rating from any Chief. Own-profile reads project only the subject's stars and marked comments. |
| Same-day logistics | Add an Admin, versioned published-event edit action for logistics and same-Cairo-date time changes. Recognize date changes and route to the existing rotation command. Return updated schedule and version. Notify affected recipients once for the committed edit. |
| Chief replacement | Extend Admin appointment to Published. Use the existing Chief response interface for the eligible successor. Nomination, acceptance and completion reject invalid status or stale versions with safe conflict responses. Replays cannot promote a second Chief, send another notification, or reopen a Completed event. |

## Required interface states

- Signup has field-level errors, permitted Not applicable choices, an image preview or clear selection label, pending approval confirmation, and safe retries.
- Admin sees published logistics and successor status on the event. Staff can distinguish a pending successor from the active Chief.
- The candidate detail can show phone and email within staffing, alongside the existing assignment decision. Photo loading and failures have accessible alternatives.
- The feedback queue distinguishes rated and unrated Leaders. Existing rating author data stays in the appropriate audited or Admin view.
- Profile metrics show raw totals beside rates. Missing history and zero denominators receive honest labels.
