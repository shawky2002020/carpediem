---
name: design-system-governance
description: Add or change a shared Carpediem token, component contract, or documented interaction pattern.
---

# Design System Governance

## Activation criteria

Add or change a shared Carpediem token, component contract, or documented interaction pattern.

## Design principles

Maintain decision lineage and one runtime source of truth. Preserve existing callers and locked application behavior. Add a shared contract for repeated behavior.

## Implementation techniques

Define primitives in Sass and expose semantic CSS properties. Extend an existing standalone component where its semantics match. Document consumption in the field guide.

## Reusable patterns

Describe token purpose and an existing consumer. Publish a migration note when a contract changes. Pair visual state examples with a validation step.

## Anti-patterns

Parallel color scales, feature-specific token aliases masquerading as shared contracts, and copying a reference screenshot into runtime.

## Reference resources

Read the [Carpediem visual foundations](../../../docs/ux/craft/VISUAL-FOUNDATIONS.md) alongside this [technical reference](https://angular.dev/guide/components).

## Validation procedures

Search consumers and aliases, build Angular, render the field guide, and review one production route per affected family.

## Acceptance criteria

Every addition has a justified contract, usage in the product and evidence covering relevant states and breakpoints.
