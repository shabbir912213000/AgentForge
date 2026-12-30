# ADR 0071 — Action permission states and operator requests

**Status** — Accepted. Discussion decision 89 selects Option C with the responses from Option B. [ADR 0072](0072-batched-permission-requests.md) adds batching and a fourth response for reads.

**Later amendments**

- [0134 A04](0134-architecture-audit-resolutions.md#354--authority-and-intervention) · An Allow once approval is claimed once for one unchanged operation and expires 30 minutes after approval by default. Every provider retry is rechecked.

## Decision

Configure each [action](0069-action-based-permissions.md) directly on the [registered agent](0068-individual-agent-permissions.md). The Access Gateway applies the setting to manual and scheduled work alike.

| Agent setting | Gateway behavior |
| --- | --- |
| Allow | Proceed when all other checks pass. |
| Ask | Hold the operation and request an operator decision if the action is otherwise permitted. |
| Deny | Refuse without requesting permission. This also applies to an unconfigured action. |

An [applicable prohibition](0005-orchestration-policy.md#effective-authority) always wins. Neither Allow nor an operator response waives another required approval, expands provider access or enables an unavailable capability. The first milestone remains read-only.

## Operator handoff

1. For **Ask**, the Gateway identifies the agent, action, connection, resource, applicable revision, run and ticket when available. The Orchestrator sends the operator inbox the proposed operation, why it is needed and what denial would prevent.
2. Record the pending request durably. Temporal preserves the wait across restarts without holding the agent's execution slot. A repeated notification for the same operation reuses the pending request.
3. Record the operator, decision, scope and time in the access audit. Apply the response only to a current request.

| Operator response | Effect |
| --- | --- |
| Allow once | Authorize each selected operation for one use. The approval expires 30 minutes after it is given by default, even if the operation is still queued. Keep the agent setting at Ask. |
| Allow for this run | For reads only, authorize the action for this agent in the [current run](0072-batched-permission-requests.md). Keep the agent setting at Ask. |
| Always allow | Authorize this request and change the agent's action setting to Allow for future runs across [all resources of that type in each run's project](0070-connected-resource-scope.md). Unavailable for a request that crosses into [another project](0136-project-scoped-access.md#365--crossing-into-another-project). Other active runs retain their [existing authority](0006-workflow-versioning.md). |
| Deny | Refuse this request and leave the setting at Ask. Return the denial to the agent for reassessment. Continue independent work or report a missing prerequisite if the operation is essential. |

After authorization the Orchestrator automatically resumes eligible work when capacity is available. Recheck permissions, scope, current evidence and other approvals before execution. A changed operation requires fresh evaluation. A late response cannot restart a cancelled run. Reconcile uncertain writes through the [External Operation Ledger](0042-external-operation-ledger.md) before retrying.

## Example and trade-off

The Analyzer needs a specification to interpret a ticket. **Read documents** is set to Ask. The operator selects **Allow once** for the requested document revision. The Analyzer resumes, reads the document and cites it. Reading another document still requires a decision.

Ask lets the operator handle occasional exceptions. Frequent requests can interrupt both the operator and the workflow. The console should make the full scope of Always allow visible before the operator selects it.
