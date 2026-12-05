---
name: svg-illustration-design
description: Create or review original Carpediem SVG artwork, including empty-state vignettes and decorative motifs.
---

# SVG Illustration Design

## Activation criteria

Create or review original Carpediem SVG artwork, including empty-state vignettes and decorative motifs.

## Design principles

Use the orchard vocabulary sparingly. Put state copy and recovery first. Give related illustrations a consistent scale and line cadence.

## Implementation techniques

Work on a fixed viewBox. Use semantic paper, fern and mango tones. Use locally bundled assets or an Angular illustration component with finite variants. Hide decorative art from assistive technology.

## Reusable patterns

Distinguish a blank field ledger, an invitation and a cleared inbox through their silhouette. Anchor and reserve the same aspect ratio across variants.

## Anti-patterns

Generic mascots, essential words baked into paths, animated decoration in queues, repeated filters, and unscoped definition IDs.

## Reference resources

Read the [Carpediem visual foundations](../../../docs/ux/craft/VISUAL-FOUNDATIONS.md) alongside this [technical reference](https://www.w3.org/WAI/tutorials/images/decorative/).

## Validation procedures

Render the SVG in its production component at small size and compare all variants side by side. Check cropping, repeated instances, contrast and forced colors.

## Acceptance criteria

Each subject remains legible at mobile size. The illustration stays subordinate, loads locally and leaves all state meaning in HTML.
