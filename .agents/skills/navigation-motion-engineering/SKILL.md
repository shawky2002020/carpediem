---
name: navigation-motion-engineering
description: Refine Carpediem route entrance, rail or mobile navigation, disclosure or return behavior.
---

# Navigation Motion Engineering

## Activation criteria

Refine Carpediem route entrance, rail or mobile navigation, disclosure or return behavior.

## Design principles

The shell is the stable reference. Focus, history and scroll follow the router. Motion serves route continuity and stays brief.

## Implementation techniques

Animate only the incoming view after a committed path change. Cancel obsolete frames and animations. Respect live changes to the reduced-motion preference.

## Reusable patterns

Keep query-only filters motionless. Use a quiet opacity transition for routed content and native Escape and focus return for the mobile menu.

## Anti-patterns

Animating the persistent rail, changing fixed-element containing blocks, delaying focus, and inferring a fake swipe gesture.

## Reference resources

Read the [Carpediem visual foundations](../../../docs/ux/craft/VISUAL-FOUNDATIONS.md) alongside this [technical reference](https://developer.mozilla.org/en-US/docs/Web/API/Animation/cancel).

## Validation procedures

Test fast destination changes and browser Back. Inspect focus immediately and after settle. Toggle reduced motion during an animation.

## Acceptance criteria

The latest route stays readable and active. No queued animation survives teardown or a reduced-motion switch.
