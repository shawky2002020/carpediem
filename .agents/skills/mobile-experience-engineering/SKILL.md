---
name: mobile-experience-engineering
description: Improve Carpediem on narrow, coarse-pointer, short or safe-area-constrained viewports.
---

# Mobile Experience Engineering

## Activation criteria

Improve Carpediem on narrow, coarse-pointer, short or safe-area-constrained viewports.

## Design principles

Bring the main action within reach. Use native inputs and platform interaction. Keep zoom, focus and scroll natural.

## Implementation techniques

Use logical dimensions, `minmax(0, 1fr)`, mobile-first reflow and safe-area padding where a control is fixed. Keep controls at the shared 44 px floor.

## Reusable patterns

A disclosure supplements short role-specific navigation. A short viewport can put persistent controls in flow. A modal uses the same semantics in a bottom sheet.

## Anti-patterns

Drag-only dismissal, hover dependency, scroll traps, fixed heights that clip long text, and indiscriminate horizontal scrolling.

## Reference resources

Read the [Carpediem visual foundations](../../../docs/ux/craft/VISUAL-FOUNDATIONS.md) alongside this [technical reference](https://www.w3.org/WAI/WCAG22/Understanding/focus-not-obscured-minimum.html).

## Validation procedures

Test 320, 390 and tablet widths, a short viewport, 200% text and keyboard focus near sticky controls. Use mobile WebKit when available.

## Acceptance criteria

No page overflow or hidden focused control in the inspected states. Primary actions remain available with touch, keyboard and zoom.
