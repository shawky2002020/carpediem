---
name: microinteraction-design
description: Refine press, focus, hover, selection or pending feedback for a Carpediem control.
---

# Microinteraction Design

## Activation criteria

Refine press, focus, hover, selection or pending feedback for a Carpediem control.

## Design principles

Feedback begins on input. Preserve semantics and task momentum. Keep meaningful text available throughout.

## Implementation techniques

Use native controls and state attributes. Match pointer hover to hover-capable devices. Give busy controls stable sizing and focus an independent visible treatment.

## Reusable patterns

Show a selection with `aria-pressed` and a visible mark. Keep save pending and server-confirmed success distinct. Use safe default focus in destructive dialogs.

## Anti-patterns

Hover-only affordances, repeated live announcements, wiggle validation, and identical styling for primary and destructive decisions.

## Reference resources

Read the [Carpediem visual foundations](../../../docs/ux/craft/VISUAL-FOUNDATIONS.md) alongside this [technical reference](https://www.w3.org/TR/WCAG22/).

## Validation procedures

Check touch, mouse and keyboard. Test quick repeats, disabled and aria-disabled states, unsuccessful requests and Escape.

## Acceptance criteria

A tap produces immediate feedback and one intended action. Focus and selection remain visible without animation.
