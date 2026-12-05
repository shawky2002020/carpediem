# Carpediem route and interaction audit

The existing [architecture lock](../../architecture/ARCHITECTURE_LOCK.md), [V1 slice status](../../roadmap/V1_IMPLEMENTATION_STATUS.md), [page inventory](../transformation/CORE-PAGES.md), and [design excellence review](../excellence/PAGE-REVIEW.md) establish the baseline. This pass preserves the orchard artwork, the existing hierarchy of brand and work surfaces, role-specific navigation and server-owned operational state.

The table uses High, Medium and Low for **user value / visual impact / implementation effort / performance risk**. P0 covers immediate workflow and accessibility, P1 covers the current craftsmanship pass, and P2 covers opportunities that need more evidence or a separate product decision.

| Route or screen | Controls and states reviewed | Opportunity | Value / impact / effort / risk | Priority |
| --- | --- | --- | --- | --- |
| Guest home | Session check, sign-in and registration | Preserve the orchard print and direct entry. Keep the existing responsive asset. | M / M / L / M | P2 |
| Workspace home, all roles | Destination rows and active links | Unify row chevrons and retain each role’s first destination. | M / M / L / L | P1 |
| Sign in | Native inputs, password reveal, pending, error and recovery | Preserve visible labels and the existing mobile composition. Apply shared control feedback. | H / M / L / L | P1 |
| Register | Validation, pending approval, sign-in return | Keep the confirmation legible and apply shared control feedback. | H / M / L / L | P1 |
| Access restricted | Explanation and return | Put the reason and recovery ahead of branding. Keep the current layout. | H / L / L / L | P2 |
| Dashboard, Admin and Chief | Date filters, manual refresh, expanded actions, empty and failure | Use queue-shaped initial loading. Keep filtered-empty guidance close to the filter. | H / H / L / L | P0 |
| Draft list | Create, move through pages, row links, initial loading, first-use, failure | Add list placeholders, a field ledger vignette for first use, and shared row glyphs. | H / H / L / L | P0 |
| Create draft | Field selection, validation summary, save, retry and departure guard | Keep the form narrow and preserve error focus. Use the shared press and focus system. | H / M / L / L | P0 |
| Edit draft | Editing, appointment summary, publish confirmation, conflicts | Use shared wayfinding. Keep native confirmation and preserve stale-version recovery. | H / M / L / L | P1 |
| Appoint Chief Leader | Candidate selection, declines, external acceptance and retry | Use shared Back glyph. Keep candidate-selection and confirmation behavior. | H / M / L / L | P1 |
| My appointments | Loading, empty queue and record links | Use invitation artwork for the empty queue and match the list silhouette during loading. | H / H / L / L | P1 |
| Appointment detail | Accept, decline, pending state, receipt and conflict | Reserve record context while loading and leave confirmed outcomes in place. | H / M / L / L | P0 |
| Team selection | Search, candidate history, direct assignment, current team and capacity | Avoid artwork in filtered queues. Preserve compact candidate comparison and immediate search. | H / M / M / M | P2 |
| Replacement | Candidate selection, cancellation linkage, note and refresh | Preserve selection and context priority. Carry current roster layout into loading in a targeted follow-up. | H / M / M / L | P2 |
| Attendance | Outcome controls, bulk mark, finalize, reload and correction | Match the initial placeholder to roster rows. Keep row feedback immediate. | H / H / L / L | P0 |
| Availability | Itinerary, closed state, both choices, pending write and refresh | Use shared location and response glyphs. Reserve the record silhouette on an initial load. | H / H / L / L | P0 |
| My event assignment | Itinerary, cancellation dialog, reason, pending and result | Reserve record context on initial loading. Verify repeated dialog open and Escape. | H / H / L / L | P0 |
| Notifications | Reading, row actions, unread count, refresh and recover | Use a clear inbox vignette only when the inbox is empty. Keep unread feedback as a separate status. | H / H / L / L | P1 |
| My profile | Participation counts, history and authorized links | Preserve the nameplate and tabular history. Keep the empty history quiet within the record. | M / M / L / L | P2 |
| Event-scoped Leader history | Event identity, history and return | Keep the factual view and existing return behavior. | M / L / L / L | P2 |
| Reschedule | Date/time inputs, consequences, stale data and confirmation | Preserve native date controls and focus. Use shared button feedback. | H / M / L / L | P1 |
| Complete event | Completion context, attendance prerequisites and confirmation | Preserve explicit conditions and existing recovery. Use shared button feedback. | H / M / L / L | P1 |
| Cancel event | Confirmation reason, save and stale context | Prioritize the reason field and retain the destructive action hierarchy. | H / M / L / L | P1 |
| Accounts | Search, filters, sort, mobile rows, desktop table, retry and pagination | Verify the dense and empty variants with current fixture data. Keep refresh in place. | H / M / M / L | P1 |
| Account detail | Role edits, version conflicts, history, access confirmation and Back | Capture this route explicitly and preserve list restoration and native focus. | H / M / L / L | P1 |
| Submit event feedback | Choice of recipient, rating, comment and submitted feedback | Keep labeled ratings and action-first layout. Apply shared press behavior. | H / M / L / L | P1 |
| Feedback review | Review rows, empty, retry and paging | Preserve scan order. Keep illustrations for empty destinations where they aid recognition. | M / L / L / L | P2 |
| Report event incident | Required fields, optional time, submitted incident history | Keep the optional field disclosure and the existing incident scope. | H / M / L / L | P1 |
| Incident review | Report, note submission, retry, outcome and pagination | Preserve the association between each report and its review controls. | H / M / L / L | P1 |
| Design Lab and wildcard | Shared component specimens and fallback redirect | Add specimens for the new foundations. Verify fallback resolves to Home. | M / M / L / L | P1 |

Shared component families reviewed include the shell and role rail, quick navigation, mobile disclosure, unread counter, links, buttons, text/search/password/date fields, choice controls, alerts and badges, account access composition, operational spine, queue and record layouts, filters, pagination, forms and native dialogs. The route animation’s horizontal transform affected the containing block of fixed descendants. An opacity-only entrance retains continuity while keeping that geometry stable. The audit prioritizes state feedback and hierarchy over new decorative motion.
