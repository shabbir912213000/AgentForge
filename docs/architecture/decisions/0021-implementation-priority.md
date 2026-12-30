# ADR 0021 — Implementation queue priority

**Status** — Accepted. Option D uses configurable hierarchical rules and manual priority overrides. [ADR 0022](0022-emergency-interruption.md) governs emergency interruption of active work.

## Decision

When an implementation slot becomes available, the Orchestrator considers only eligible tickets. Check [workflow gates and limits](0005-orchestration-policy.md), [repository concurrency](0019-repository-concurrency.md) and [required merges](0020-wait-for-merge.md). A blocked or paused ticket leaves the slot available to others.

Apply the configured rules in order. Each rule breaks ties left by earlier rules. The default order is as follows.

| Order | Rule | Preference |
| --- | --- | --- |
| 1 | Emergency | Explicitly designated critical incidents |
| 2 | Business priority | Higher issue tracker priority, subject to local overrides and aging |
| 3 | Existing work | Outstanding rework before new implementation |
| 4 | Dependency impact | Work that unblocks more tickets |
| 5 | Waiting time | Longest wait among remaining candidates |

Use a stable ticket identifier to resolve exact ties. Support configurable aging so long waits can raise a ticket's effective business priority. Aging alone cannot designate an emergency. The aging thresholds and promotion intervals remain open.

## Operator controls

The operator can promote a ticket to the front of the eligible queue, override its business priority in AgentForge, pause or resume its participation in the queue and restore automatic prioritization. These actions leave the source tracker unchanged. Recheck eligibility before dispatch, including after a manual promotion.

Record the effective rules, any operator action and the reason for each selection. Show the deciding rule in the console so the operator can see why one ticket advanced and another waited.

## Example — one slot becomes available

1. A is an eligible high-priority feature. B is eligible medium-priority QA rework. C is an emergency waiting for a prerequisite to merge. The Orchestrator selects A on business priority and shows C's missing prerequisite.
2. While A runs, the operator promotes B to the front of the queue. B still needs an available slot and a current authorization to proceed.
3. A releases its slot. C is still blocked. The Orchestrator rechecks B, dispatches it to the Implementer and records the manual promotion as the reason.

## Consequences

An ordered rule makes the deciding factor visible. Frequent higher-priority arrivals can delay other tickets, so operators need visibility into waiting time and the effect of aging. Queue ordering alone grants no authority to interrupt a running Implementer.
