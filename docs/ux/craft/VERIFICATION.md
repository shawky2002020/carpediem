# Carpediem visual verification

## Rendered route coverage

Playwright ran the Angular app with deterministic local HTTP fixtures. The inventory contains 32 cases across all production destinations and the development-only Design Lab. It includes guest home, all three signed-in home compositions, account detail, and the restricted screen reached through an existing guard. The wildcard was exercised in the route motion check.

| Evidence | Coverage |
| --- | --- |
| Before and after | 96 matched route screenshots per stage, captured at 390, 768 and 1440 px. |
| State sequences | 15 focused captures per stage for draft loading, draft network failure, first draft, empty appointments and empty notifications at the same widths. |
| Responsive and runtime | 128 post-change case and viewport combinations at 320, 390, 768 and 1440 px. The sweep reported zero horizontal overflows, uncaught page errors, missing fixtures or failed static responses. |
| Automated accessibility | 96 route scans and 15 focused state scans found zero axe violations with the configured WCAG tags. |
| Stress reflow | 11 dense routes at 320, 390 and 768 px with unbroken fixture content and 200% root text. All 33 checks reported zero overflow. |
| Cross-browser smoke | Eight routes at 320, 390 and 768 px in Firefox and WebKit. All 48 checks reported zero overflow, uncaught page errors or missing fixtures. |
| Build and Angular tests | Production build passed at 404.86 kB raw and 106.16 kB estimated transfer for the initial bundle. All 106 Angular tests passed. |
| Playwright regression suite | All 430 existing cases passed. The ten new cases passed across the five viewport projects after the new test’s ambiguous heading match was corrected. The targeted rerun of the single failed case also passed. |

The first pass exposed the need to let the empty message lead at 390 px and to distinguish the artwork from its surface. The second moved illustrations after their copy, allowed the layout to wrap at larger text sizes, warmed the illustration background, and treated appointment loading text separately from successful feedback. The desktop review capped illustrated states at the shared reading width so copy and artwork stay together. The draft failure path now sends focus to the persistent page heading before its Retry button is removed. The empty inbox uses consistent empty-list and unread-count fixtures in both comparison stages.

[Mobile before](../../../artifacts/craft/before-390-contact.png) · [Mobile after](../../../artifacts/craft/after-390-contact.png) · [Tablet before](../../../artifacts/craft/before-768-contact.png) · [Tablet after](../../../artifacts/craft/after-768-contact.png) · [Desktop before](../../../artifacts/craft/before-1440-contact.png) · [Desktop after](../../../artifacts/craft/after-1440-contact.png) · [Mobile state comparison](../../../artifacts/craft/mobile-state-comparison.png)

## Interaction and motion

- A held draft request kept the status and placeholder visible. A network failure removed the placeholder, displayed recovery, and let Retry reach the first-use state. Create Event remained reachable. [Draft loading and recovery recording](../../../artifacts/craft/recordings/draft-loading-and-retry.webm)
- At 390 × 560 px with Chromium CPU throttled 4×, the mobile menu opened by keyboard and returned focus on Escape. The quick navigation handled successive taps and browser Back. Main content received focus after the committed route. [Navigation recording](../../../artifacts/craft/recordings/rapid-navigation.webm) · [Trace capture script](../../../frontend/scripts/capture-visual-states.mjs)
- Browser assertions paused an incoming route animation, navigated again, and toggled reduced motion mid-transition. The previous animation was cancelled and navigation focus was maintained.
- Measured route effects changed from 180 ms with opacity and transform to 120 ms with opacity. The warm three-navigation sequence reported 12 layout operations before and after at both 1× and 4× CPU. These local samples include router, page rendering and fixture work. [Before metrics](../../../artifacts/craft/route-motion-before.json) · [After metrics](../../../artifacts/craft/route-motion-after.json)

## Reproduction

Use the Node version in the repository and an Angular dev server for this checkout. Set `CARPEDIEM_BASE_URL` for a dedicated port. Use `CARPEDIEM_WIDTHS=390,768,1440` and `CARPEDIEM_SCREENSHOT_WIDTHS=390,768,1440` to regenerate the paired image set. The baseline capture accepts `CARPEDIEM_ALL_ROUTES=1`, and both captures accept `CARPEDIEM_INCLUDE_LAB=1`. See the [route capture script](../../../frontend/scripts/capture-transformation.mjs), [interaction recording script](../../../frontend/scripts/capture-visual-states.mjs), and [motion sampler](../../../frontend/scripts/measure-route-motion.mjs).

To rebuild the walkthrough, use the 1440 px captures in `artifacts/app-walkthrough/screens` and [record the dashboard states](../../../frontend/scripts/record-dashboard-states.mjs). Place GSAP 3.14.2's `dist/gsap.min.js` in the walkthrough directory, then run the [composition generator](../../../frontend/scripts/compose-app-walkthrough.mjs) from the repository root. It uses `ffprobe` to time the recording. From the walkthrough directory, run `npx hyperframes@0.10.10 render --quality high --workers 2 --fps 24 --video-frame-format png --output carpediem-walkthrough.mp4`.

## Evidence boundaries

The work used browser emulation and API fixtures. Physical devices, assistive-technology users, production field performance and live backend end-to-end rehearsal remain outside this pass. At 320 px with doubled text, long headings and some masthead and navigation labels still break within words. The [route audit](ROUTE-AUDIT.md) records lower-priority opportunities that remain open.
