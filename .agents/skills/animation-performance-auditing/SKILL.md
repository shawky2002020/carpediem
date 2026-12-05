---
name: animation-performance-auditing
description: Investigate Carpediem animation jank, repeated paints, heavy compositing or interruption leaks.
---

# Animation Performance Auditing

## Activation criteria

Investigate Carpediem animation jank, repeated paints, heavy compositing or interruption leaks.

## Design principles

Measure representative interactions. Attribute a problem to the active property or task before changing it. Keep animated area and active effects small.

## Implementation techniques

Use Chromium traces or the browser performance panel. Compare normal and throttled CPU, record long tasks and layout work, and inspect queued animations with `getAnimations()`.

## Reusable patterns

Measure a rapid route series, a dialog reversal and a delayed request while typing or scrolling. Compare both motion preferences.

## Anti-patterns

Claiming performance from CSS alone, permanently applying `will-change`, or animating filters and layout across large work surfaces.

## Reference resources

Read the [Carpediem visual foundations](../../../docs/ux/craft/VISUAL-FOUNDATIONS.md) alongside this [technical reference](https://developer.chrome.com/docs/devtools/performance/).

## Validation procedures

Capture a baseline and a repeated trace after the change. Record device, viewport, throttle, and whether traces came from fixture or production data.

## Acceptance criteria

No sustained animation-induced layout, no orphaned animations, and documented trace limits. Repeated input remains responsive.
