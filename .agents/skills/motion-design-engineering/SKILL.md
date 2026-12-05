---
name: motion-design-engineering
description: Design or implement a Carpediem transition that communicates feedback, hierarchy or continuity.
---

# Motion Design Engineering

## Activation criteria

Design or implement a Carpediem transition that communicates feedback, hierarchy or continuity.

## Design principles

Name the state change and its frequency. Keep frequent workflows immediate. A state must be legible without motion.

## Implementation techniques

Use tokenized CSS transitions for reversible changes, CSS entry styles for appearance, and Web Animations only when cancellation is required. Prefer opacity and transforms.

## Reusable patterns

Use fast press, short feedback reveal and native dialog transitions. Start subsequent actions without waiting for animation completion.

## Anti-patterns

Looping decoration, blanket `transition: all`, animation-driven saves, and long staggers on working lists.

## Reference resources

Read the [Carpediem visual foundations](../../../docs/ux/craft/VISUAL-FOUNDATIONS.md) alongside this [technical reference](https://angular.dev/guide/animations).

## Validation procedures

Record the trigger, property and duration. Check rapid repeats, reversal, reduced motion and CPU throttling.

## Acceptance criteria

The state changes immediately, settles cleanly after interruption, and keeps an equivalent static cue in reduced motion.
