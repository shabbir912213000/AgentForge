# ADR 0094 — Codex first, Claude Code second

**Status** — Accepted. Discussion decision 135 selects Option C. Support both external coding runners and integrate them sequentially.

## Decision and sequence

1. Complete the first read-only milestone with the native runtime and Implementation Analyzer. Keep implementation disabled. The [hosted model catalog](0086-model-catalog.md) can support OpenAI and Anthropic independently of coding runner availability.
2. Before planning M2, complete the [feasibility check](0138-external-runner-feasibility.md#370--feasibility-check-before-planning-m2) for both runners. If neither qualifies, plan a native coding Implementer.
3. Define the [common runner contract](0093-runner-communication.md) and a shared qualification suite. Keep product-specific behavior in adapters.
4. Integrate Codex first. Verify the complete assignment lifecycle through the adapter.
5. Integrate Claude Code second. Exercise the same contract and qualification suite. Generalize any assumptions specific to the first runner inside the adapter boundary.
6. Verify [safe fallback and recovery](0091-execution-method-selection.md) across runners, then compare performance on equivalent assignments to inform [dynamic selection](0092-runner-model-precedence.md). Defer additional runners until both integrations work reliably.

## Eligibility and failure behavior

Integration order determines engineering work. The operator chooses the permitted methods and order for each agent. Before dispatch the runtime must verify that the selected adapter can enforce the assignment's access, workspace isolation, cancellation, data, billing and spending policies. Test structured result validation, checkpoint recovery, denied operations, lost sessions, interrupted calls and late results for each adapter.

Record limitations and exclude a runner for work whose controls it cannot satisfy. Apply the configured fallback or wait policy. If a runner fails during execution, confirm it has stopped or is safely isolated, reconcile uncertain effects and validate the checkpoint before replacement. Never infer permission, subscription coverage or operational readiness from the existence of an adapter.

## Rationale

The first integration exercises a complete execution path while keeping the initial scope manageable. A second implementation tests whether the contract is portable. Sequential delivery delays cross-runner testing until the second adapter is available, so include provider-independent failure cases in the shared suite from the start.
