# ADR 0072 — Batched permission requests and run-scoped reads

**Status** — Accepted. Discussion decision 90 combines Options B and C. It extends [the operator responses to Ask](0071-action-permission-states.md).

**Later amendments**

- [0134 A04](0134-architecture-audit-resolutions.md#354--authority-and-intervention) · An Allow once approval is claimed once for one unchanged operation and expires 30 minutes after approval by default. Every provider retry is rechecked.

## Decision

Group known pending requests from the same registered agent working on the same ticket in the same workflow run into one inbox item. Show each operation, action, resource, applicable revision, rationale and impact of denial. The operator can select individual operations or all displayed operations. A batch introduces no approval delay to collect future requests.

| Response | Scope |
| --- | --- |
| Allow once | Approve only the selected operations. Each approval expires 30 minutes after it is given by default. Later arrivals need their own authorization. |
| Allow for this run | Approve the selected read action for this agent through the end of this run, including subsequent reads of that type in the run's project. For a request into another project, cover only the named resources. Leave the saved setting at Ask. |
| Always allow | Approve the selected requests and save Allow for the corresponding agent actions under ADR 0071. |
| Deny | Refuse the selected requests. Leave the saved setting unchanged. |

Show **Allow for this run** only for [read actions](0069-action-based-permissions.md), which include listing and searching. Identify the action and its [connected resource scope](0070-connected-resource-scope.md) before confirmation. It covers more than the individual resources displayed. A mixed batch cannot extend this grant to writes. Writes set to Ask still need explicit authorization for the selected operations.

## Handoff and failure behavior

1. The Access Gateway checks each operation. The Orchestrator groups eligible Ask requests and preserves their individual identifiers. Temporal releases worker capacity during the wait. Repeated notifications reuse the original request.
2. Record the selected operations, operator, agent, action, scope and run in the access audit. Unselected requests remain pending until answered, covered by an applicable action grant, [denied on timeout](0073-permission-request-timeout.md) or cancelled. Never apply an earlier selection of all displayed items to newly arrived writes.
3. Resume eligible work automatically after checking capacity, current restrictions, resource access, revision and any separate approvals. A run-scoped grant satisfies only the agent's Ask setting. An independent denial or revocation still takes effect immediately.
4. The grant survives worker restarts and pauses in the same run. It expires when the run ends, including [cancellation](0024-run-cancellation.md). A new run or [takeover successor](0027-workflow-takeover.md) cannot inherit it, even for the same ticket.

## Example and trade-off

The Analyzer requests five specifications. The operator can approve three with **Allow once** and leave two pending. Alternatively, **Allow for this run** for Read documents covers all five and a sixth document discovered later. The Analyzer still needs separate permission to read repository contents. A different agent on the same ticket receives no additional access.

Batching reduces interruptions while preserving individual choices. A run-scoped read grant also covers resources the operator has not yet seen, so the console must make its scope visible.
