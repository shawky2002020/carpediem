---
name: loading-experience-design
description: Design initial loading, refresh, retry or pending-write presentation for a Carpediem workflow.
---

# Loading Experience Design

## Activation criteria

Design initial loading, refresh, retry or pending-write presentation for a Carpediem workflow.

## Design principles

Show real operation state. Keep confirmed content visible when the existing flow supports it. Reserve only the space the next content reasonably needs.

## Implementation techniques

Use one polite route status with an atomic message. Mark placeholders decorative. Use route-owned loading flags and choose list or record geometry from the expected layout.

## Reusable patterns

Use the shared loading placeholder under a persistent live message. Keep a pending write on its initiating action and a retry beside the failure.

## Anti-patterns

Fake progress, fixed minimum waits, replacing a working form during save, and hiding unresolved failures behind a spinner.

## Reference resources

Read the [Carpediem visual foundations](../../../docs/ux/craft/VISUAL-FOUNDATIONS.md) alongside this [technical reference](https://www.w3.org/WAI/WCAG22/Understanding/status-messages.html).

## Validation procedures

Hold a fixture response, then fulfill and reject it. Check retry, reduced motion, placeholder removal, focus, and duplicate live regions.

## Acceptance criteria

The correct state remains visible on a slow response. Successful and failed responses clear placeholders immediately and preserve any existing recovery path.
