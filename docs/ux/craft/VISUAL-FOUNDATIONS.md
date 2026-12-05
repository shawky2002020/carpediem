# Carpediem visual foundations

The field desk uses warm paper, evergreen and restrained orchard details. Bricolage Grotesque names the event, person or decision. Hanken Grotesk carries instructions, controls and records. The supplied brand mark and orchard print remain the public identity. Original SVG line art distinguishes three first-use states.

## Shared contracts

| Contract | Runtime source | Use |
| --- | --- | --- |
| Color and type | [Semantic tokens](../../../design-system/styles/_semantic-tokens.scss) | Use canvas and surface for hierarchy, primary ink for decisions, secondary ink for metadata and semantic status pairs with explicit text. |
| Spacing | `--cd-space-*`, `--cd-page-gutter`, `--cd-reading-max` | Use 16, 24 and 32 px page gutters across breakpoints. Reserve the 44 px target minimum independently of icon size. |
| Control states | [Shared components](../../../design-system/styles/_components.scss) | Pair the main action with solid evergreen, secondary actions with a bordered pale fill, and destinations in prose or rows with an underlined link. Reserve the red outline for destructive decisions. Keep visible labels alongside icons. |
| Iconography | [Angular icon registry](../../../frontend/src/app/shared/components/icon/icon.component.ts) | Use `<app-icon name="chevron" />` and the 16, 20 and 24 px size tokens. Glyphs use a 24-unit viewBox and current color. Directional navigation glyphs mirror. Name the control or leave visible text beside the icon. |
| Illustration | [State illustration](../../../frontend/src/app/shared/components/state-illustration/state-illustration.component.html) | Use the ledger for a first draft, invitation for an empty appointment queue, and inbox for a cleared notification list. Pair the decorative art with text. The 4:3 aspect ratio and responsive size are defined before content renders. |
| Loading | [Loading placeholder](../../../frontend/src/app/shared/components/loading-placeholder/loading-placeholder.component.ts) | Pair a list or record silhouette with the route's visible live status. The decorative geometry softens twice and then settles if the request is still pending. Reduced motion uses the steady silhouette. |
| Motion | [Motion stylesheet](../../../design-system/styles/_motion.scss) and [route motion](../../../frontend/src/app/layout/route-motion.ts) | Use the existing 120, 180 and 240 ms scale and standard, enter and exit curves. The route uses a 120 ms opacity change. Native sheets retain their small translation. Reduced motion removes both. |

## Interaction catalog

| Pattern | Feedback and continuity | Validation |
| --- | --- | --- |
| Link, press and toggle | Press uses independent scaling so positioned controls retain their translation. Capable pointers add a small glyph lift or directional nudge. A semantic pressed state and visible selection persist after the press. | Check touch, keyboard and pointer. Disabled controls keep their disabled treatment during hover and press. |
| Route and history | The shell stays fixed. Focus and scroll update at the committed path change. A newer path cancels the old effect. | Navigate quickly, use Back, and change the reduced-motion preference while an effect is active. |
| Disclosure and confirmation | Native disclosure or modal mechanics supply open state, Escape, keyboard navigation and focus return. Capable browsers interpolate the disclosure's intrinsic height. The existing entry fade is the fallback. | Open, reverse and reopen. Check safe default focus and reflow on a short phone viewport. |
| Initial read and refresh | Use a quiet list or record placeholder for initial reads. Preserve previously loaded data wherever the existing route already keeps it. | Hold and abort a request, retry, and verify that the status and loading geometry resolve. |
| Form feedback | Keep labels and errors beside fields. The existing form-level summary directs attention before another submission. | Check invalid and server-rejected submissions, error focus, typing with zoom and keyboard-only recovery. |
| Pending write | Keep the action and its pending text available. Preserve the last server-confirmed value until the response arrives. | Exercise rapid clicks. Verify success, failed and uncertain outcomes against the route’s approved behavior. |
| Empty, error and success | Give each state meaningful text. Put recovery next to the failure. Use the orchard illustration only for selected stable empty destinations. | Read with imagery hidden. Verify that filters, errors and initial reads never display a first-use message by mistake. |
| Filters and results | Keep the event filters visible during the first request and leave counts unreported until they are known. Use one live result summary, an explicit pressed state, and a nearby clear action. Account filtering uses draft choices with separate Apply and Reset actions. | Select a zero-result filter by keyboard. Confirm that the active state and count agree, that clearing restores focus, and that resetting an open sheet waits for Apply. |

## Visual quality checklist

- [ ] The title and main action are scannable at 320, 390, 768 and 1440 px.
- [ ] Long labels, unbroken content, empty data, and 200% text preserve actions and avoid page overflow.
- [ ] All controls retain an accessible name, visible focus, a usable touch target, and distinct resting, pending and selected states.
- [ ] Status, warnings and errors remain understandable with color, decoration or motion removed.
- [ ] The primary action works with touch and keyboard. Native dialogs return focus to a meaningful control.
- [ ] Loading and retry preserve authoritative state, and the user can continue as soon as the request finishes.
- [ ] Motion reinforces the state change, settles after interruption, and introduces no repeated layout work.
- [ ] A production build and paired Playwright captures cover the actual routes that use the change.
- [ ] Approved role rules, API contracts, time and concurrency behavior remain at their existing ownership boundaries.

Use the [route audit](ROUTE-AUDIT.md) to prioritize work and the development-only [Design Lab](../../../frontend/src/app/design-lab/design-lab.component.html) to inspect shared components. The approved Angular, frontend design, motion and visual audit skills are installed in the repository and recorded in [skills-lock.json](../../../skills-lock.json). The eleven Carpediem skills live alongside them in [the project skills directory](../../../.agents/skills).

### Action and motion previews

The Design Lab lays out each action weight with its label. The preview follows the dashboard disclosure, draft validation, loading feedback and native confirmation. The expandable controls use intrinsic-size transitions where supported and a short entry fade elsewhere. [Mobile action examples](../../../artifacts/action-motion/action-showcase-390.png) · [Desktop action examples](../../../artifacts/action-motion/action-showcase-1440.png) · [Interaction recording](../../../artifacts/action-motion/interaction-preview.webm) · [Native disclosure guidance](https://developer.chrome.com/docs/modern-web-guidance/guides/ui-components/accordion)

The app walkthrough covers the guest, Administrator, Chief Leader, and Leader workflows using browser captures and fixture data. Its mobile sequence plays the loading, empty, populated, and filtered states in the dashboard itself. [Chapter player](../../../artifacts/app-walkthrough/watch.html) · [Event filters](../../../artifacts/app-walkthrough/event-filters-mobile.png) · [Account filter sheet](../../../artifacts/app-walkthrough/account-filters-mobile.png) · [W3C guidance on announcing result updates](https://www.w3.org/WAI/WCAG22/Techniques/aria/ARIA22.html)
