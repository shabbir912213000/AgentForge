# ADR 0093 — External runner communication and recovery

**Status** — Accepted. Discussion decision 134 selects Option C. Prefer interactive communication and keep durable recovery state in AgentForge.

**Later amendments**

- [0138](0138-external-runner-feasibility.md) · The runner and its bridge run inside the sandbox.

## One contract, two communication modes

Each [external runner adapter](0089-hybrid-agent-execution.md) declares its supported capabilities. The runtime compares them with the assignment's requirements before dispatch. Prefer an interactive session when available for the selected runner. A basic integration can handle a self-contained assignment if all mandatory controls can be enforced. The preference for interaction preserves the operator's [execution method policy](0091-execution-method-selection.md).

| Capability | Basic | Interactive |
| --- | --- | --- |
| Receive an assignment and return a [structured result](0044-structured-agent-outputs.md) | Required | Required |
| Cancellation | Required | Required |
| Progress events and incremental usage | Optional | Required |
| Request additional context or intermediate approval | Unavailable | Required |
| Receive updated requirements during execution | Unavailable | Required |
| Pause and resume | Optional | Required |

A read-only review with complete inputs could run in basic mode. Work requiring approval during execution needs an interactive adapter. Reporting usage alone cannot enforce a [hard spending limit](0082-model-call-reservations.md). Exclude incompatible runners and apply the configured fallback or wait policy. A progress event cannot satisfy a workflow gate.

## Ownership and recovery

AgentForge stores assignment and attempt identity, input revisions, accepted evidence, checkpoints, pending approvals, completed actions, usage and remaining work. Store workspace changes by artifact reference under the [checkpoint policy](0018-hybrid-checkpointing.md). Temporal coordinates activities, durable waits and retries. Keep sensitive payloads out of workflow history. A runner session can preserve context, but losing it must leave AgentForge able to recover from its own records.

1. The runtime sends the assignment and authorized context through the adapter. It records progress and usage against the attempt. Route extra evidence requests through the Access Gateway. Deliver requirement updates only after [impact assessment](0007-evidence-and-rework.md).
2. When an operation needs [operator approval](0071-action-permission-states.md), hold it before execution. Save the pending request and checkpoint, confirm a safe pause, release worker capacity and let Temporal preserve the wait.
3. On approval, revalidate the operation, inputs, permissions, budget and capacity. Continue a valid session or restore the latest usable checkpoint. Before starting a replacement, confirm the prior execution has stopped or is [safely isolated](0023-capacity-reservations.md). Reconcile uncertain effects before retrying. A disconnected channel alone proves neither cancellation nor completion.
4. Apply the usual [acceptance checks](0041-controlled-result-acceptance.md) to the final result. Preserve superseded attempts and reject stale submissions.

## Example and trade-off

An Implementer needs approval to install a dependency. The operator approves after a worker restart, by which time the runner session is gone. AgentForge retrieves the original request, verifies the checkpoint and workspace revision, and resumes eligible work without requesting the same approval twice. If the proposed operation has changed, the Gateway evaluates the new request separately.

Interactive adapters require more lifecycle handling. Basic adapters remain useful for bounded work, and durable checkpoints allow recovery even when a provider session expires.
