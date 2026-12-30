# ADR 0081 — Budget-aware handling of unknown model costs

**Status** — Accepted. Discussion decision 100 selects Option C.

## Decision

When the runtime cannot produce a usable estimate after [resolving pricing](0080-model-pricing-and-reconciliation.md), check the [hard spending limits](0079-model-spending-limits.md) that apply to this request. A limit on an unrelated project has no effect.

| Applicable limits | Model Router behavior |
| --- | --- |
| None enabled | Keep otherwise eligible models available. Record usage and show the cost as unknown. Missing pricing confers no advantage in cost-efficiency scoring. |
| Any hard limit enabled | Exclude candidates whose cost cannot be estimated. Rank the remaining eligible candidates and check the selected request against every applicable budget before dispatch. |

Apply the same eligibility rules to [manual model overrides](0078-model-ranking.md). An operator can supply a rate but cannot treat a missing price as zero.

## Handoff and recovery

1. If no eligible alternative remains because pricing is missing, the Orchestrator pauses the affected work, preserves progress and releases worker capacity. Show the operator which price is missing and which limit requires it. Independent work can continue.
2. When a manual override or pricing refresh supplies the missing rate, automatically reevaluate eligibility, permissions, available budget and capacity. Resume eligible work without requiring a manual restart. A known price that exceeds the remaining budget still blocks dispatch.
3. For previously unpriced calls, use retained usage and rates effective at execution time to calculate historical costs when possible. Reconcile only the outstanding difference and preserve the earlier unknown status in the audit. If historical evidence is insufficient, leave the amount unknown.

## Example and trade-off

A ticket has no individual limit, but its project has a monthly cap. Model A lacks an output rate. The router can choose approved Model B if its estimated cost fits. If B is unavailable, the ticket waits for an eligible model. With all applicable limits disabled, A could run and its usage would still be recorded.

This preserves availability when operators only track spending. Enabling a hard limit can delay work or exclude an otherwise suitable model.
