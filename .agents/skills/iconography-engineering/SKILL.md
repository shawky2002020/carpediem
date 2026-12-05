---
name: iconography-engineering
description: Add or review Carpediem UI glyphs, icon-bearing controls, or icon sizing and alignment.
---

# Iconography Engineering

## Activation criteria

Add or review Carpediem UI glyphs, icon-bearing controls, or icon sizing and alignment.

## Design principles

Start with the labeled action and its meaning. Reuse one glyph for each concept. Match the 24-unit grid, rounded joins and stroke weight of the shared set.

## Implementation techniques

Add typed geometry to the shared Angular icon registry. Set visual size using `--cd-icon-size-*` and keep `currentColor`. Give an icon-only button its own accessible name.

## Reusable patterns

Use the same chevron for equivalent row affordances. Use the directional helper for Back and Forward. Put status words next to check or warning marks.

## Anti-patterns

Emoji controls, unlabeled icon buttons, SVGs with literal UI colors, and a smaller hit target for a smaller glyph.

## Reference resources

Read the [Carpediem visual foundations](../../../docs/ux/craft/VISUAL-FOUNDATIONS.md) alongside this [technical reference](https://www.w3.org/WAI/tutorials/images/functional/).

## Validation procedures

Compare rendered glyphs at 16, 20 and 24 px. Inspect disabled and forced-colors states. Tab to each icon-only control and inspect its accessible name.

## Acceptance criteria

Geometry reads cleanly at each active size. Text or the control name supplies meaning. Touch targets meet the system minimum.
