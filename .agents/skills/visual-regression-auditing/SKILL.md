---
name: visual-regression-auditing
description: Audit rendered Carpediem screens or capture and review intentional visual changes with Playwright.
---

# Visual Regression Auditing

## Activation criteria

Audit rendered Carpediem screens or capture and review intentional visual changes with Playwright.

## Design principles

Compare the same fixture, viewport, browser, fonts and state. Review the changed region and its interaction context. Preserve stable fixture inputs.

## Implementation techniques

Reuse `frontend/scripts/visual-fixtures.mjs` and the capture scripts. Await meaningful UI and font readiness. Separate stable screenshots from motion recordings.

## Reusable patterns

Compare 390, 768 and 1440 px, include 320 px and long-content checks, and capture intermediate loading and recovery states when the feature changes.

## Anti-patterns

Silently replacing goldens, masking the changed behavior, relying solely on pixel counts, and comparing different fixtures or browser versions.

## Reference resources

Read the [Carpediem visual foundations](../../../docs/ux/craft/VISUAL-FOUNDATIONS.md) alongside this [technical reference](https://playwright.dev/docs/test-snapshots).

## Validation procedures

Inspect diffs and the paired screenshots. Record contrast, overflow, focus, runtime errors, and explicitly list states excluded by a fixture.

## Acceptance criteria

Every intended change has reviewed evidence. Unexpected differences are resolved or documented and captures are reproducible.
