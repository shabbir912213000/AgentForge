# ADR 0079 — Model spending limits

**Status** — Accepted. Discussion decision 98 selects Option C. Track model spending from the first milestone. All hard spending limits are disabled by default.

**Later amendments**

- [0134 A26](0134-architecture-audit-resolutions.md#359--spending-controls) · Keep one balance per canonical ticket and apply the strictest enabled limit. Raising a limit is an audited change.

## Decision

Operators can enable each limit independently. Every applicable enabled limit must allow the request. Disabling a spending limit leaves usage tracking, [execution limits](0062-analyzer-execution.md), permissions and quality requirements intact.

| Scope | Spending included |
| --- | --- |
| System per month | Model requests across the installation |
| Project per month | Model requests for that project across workflows |
| Ticket | All agents, repositories and rework for the ticket, against the limit configured by its workflow |
| Agent execution | Model requests within that agent execution |

Record each provider request once and attribute it to every applicable scope. These totals overlap. Never add them together to calculate overall spend. Preserve incurred costs across retries, restarts, [model switches](0077-intelligent-model-selection.md) and [workflow takeovers](0027-workflow-takeover.md). A new billable call counts even when it retries the same task. Replaying the same usage report adds no cost.

## Enforcement and recovery

1. The runtime supplies the request's [bounded maximum charge](0082-model-call-reservations.md) and applicable scopes. Before dispatch, AgentForge checks recorded spend and outstanding reservations together. Reserve that maximum atomically across enabled limits so concurrent workers cannot spend the same remaining allowance.
2. Record usage even when every limit is disabled. Apply [versioned pricing and cost reconciliation](0080-model-pricing-and-reconciliation.md) as usage and billing data arrive. Release unused capacity and keep uncertain charges visible.
3. Warn the operator when spending reaches a configurable threshold, initially **80%** of each enabled limit. A warning alone does not interrupt work.
4. If a limit is reached or a request would exceed the available allowance, pause the affected work before sending another call. Show the limiting scope, amount spent, reserved amount and limit. Preserve progress and release worker capacity. Unaffected work can continue.
5. Follow the [budget lifecycle and intervention rules](0083-budget-lifecycle.md). Before resuming, recheck all applicable limits, current evidence, permissions and capacity. Increasing a ticket limit cannot bypass an exhausted project limit.

## Example and trade-off

1. An operator sets a ticket limit of 20 cost units. At 16 units the console warns the operator.
2. Two eligible workers each need at least 3 units for a useful call. The first reserves 3, leaving 1 available. The second waits.
3. The first call costs 1 unit. After reconciliation, 3 units remain. The second request can proceed if all other checks pass.

Reservations can temporarily delay work when estimates are conservative. Spending controls govern dispatch based on the information AgentForge has. A provider's final charge can differ from an estimate.
