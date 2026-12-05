# ADR-010: Use the existing draft form and write path for Copilot

- Status: Accepted for initial development
- Date: 2026-11-28

## Context and Problem Statement

How should we add a language-based proposal without giving a model application authority or duplicating the existing draft rules?

## Considered Options

- Request validated proposal data, then hand it to the existing draft form and explicit save.
- Add a dedicated proposal store and confirmation endpoint.
- Give a generic agent framework direct access to a create tool.

## Decision

Use the first option for create-only. Run inference behind a typed proposal boundary with current Admin policy and antiforgery. Use Ollama on loopback for initial development and retain the extractor interface for a future Groq adapter. Qwen3 0.6B is an experimental comparison baseline. Live enablement is feature-flagged and needs a separate model and rollout decision.

The host resolves dates using its trusted clock and the Cairo resolver. The user reviews the resolved values, supplies missing details and explicitly submits the existing form. Existing authorization, antiforgery, domain validation and idempotency apply at submission. A proposal trace reference is diagnostic metadata and carries no approval authority.

## Consequences

- Keeps security and replay semantics in the application and lets the user edit exact values before submission.
- Supports one action per review. Multi-action approval or storage-backed audit requirements may justify a later design.
- Provider replacement requires evidence that schema, timeouts and error contracts map correctly. Keep the 22 held-out cases out of prompt tuning. Defer additional agents until this slice has a reliable evaluation baseline.


### Production release with the feature disabled

The production API requires both the default-off draft assistance flag and a separate default-off production opt-in. The same server check governs availability and proposal execution. The UI follows the authorized availability response. This lets both production deployments ship ahead of a separate activation decision. The provider registration remains local-only and the deployment adds no database changes. [Deployment and verification](../deployment/VERCEL_MONSTERASP_SQL.md#event-copilot-release-with-assistance-disabled)
