# ADR 0089 — Hybrid agent execution

**Status** — Accepted. Discussion decision 130 was revised from Option A to Option C. The operator configures the execution method per agent.

**Later amendments**

- [0138](0138-external-runner-feasibility.md) · External runners need a model proxy and a feasibility check before M2.

## Decision

The Orchestrator owns workflow progression. AgentForge uses one assignment and result contract for two ways of running an agent. The same Implementer can use either method without changing its role or gaining permissions.

| Method | Who controls the loop inside the assignment? |
| --- | --- |
| Native | The lightweight .NET AgentForge runtime assembles context, invokes hosted models through Microsoft.Extensions.AI and provider adapters, handles tool requests and decides when to stop. Deterministic work can finish without a model call. |
| External coding runner | An adapter delegates the internal model and tool loop to a compatible coding runner through the [common communication contract](0093-runner-communication.md). AgentForge controls the assignment boundary and enforces mandatory policies throughout execution. |

An isolated workspace is the environment where authorized operations, builds and tests run. Either method can use one. Neither method can dispatch another agent or advance the workflow.

## Handoff and recovery

1. The Orchestrator supplies the objective, [authorized inputs](0011-agent-context.md), constraints and expected [structured result](0044-structured-agent-outputs.md). The runtime resolves the configured method and records the execution details. Temporal coordinates activities and durable waits.
2. Before dispatch, verify that AgentForge can enforce the assignment's permissions, workspace isolation, [model routing](0088-model-execution.md), [data restrictions](0076-model-provider-data-permissions.md), time and [spending limits](0082-model-call-reservations.md), cancellation and audit requirements through the chosen method. An incompatible runner is ineligible. If no configured method qualifies, preserve progress and report the unmet requirement to the operator.
3. Keep model calls, tool execution and file access in activities. Enforce permissions before operations and route external requests through the Access Gateway. Record evidence, usage and outcomes under the same contract for both methods.
4. For approval waits, [checkpoint progress](0018-hybrid-checkpointing.md), release capacity once safely paused and revalidate before resuming. Reconcile uncertain effects before retrying. An interrupted or unfinished attempt cannot authorize advancement.
5. AgentForge validates the submitted result and checks [acceptance and freshness](0041-controlled-result-acceptance.md) before the Orchestrator chooses what happens next.

## Example and trade-off

The Analyzer runs natively in the first read-only milestone. Implementation remains disabled. Later, an operator could configure the Implementer to use an external runner. If a ticket has a hard spending limit and the adapter can only report charges after execution, AgentForge must exclude that runner for this assignment. The console explains the missing control.

Hybrid execution allows specialized coding tools while retaining common workflow policies. Each adapter adds integration and verification work. Both methods follow the [workspace tools and shell access policy](0090-workspace-tools.md). The [execution method policy](0091-execution-method-selection.md) defaults to Ordered fallback. Integrate [Codex first and Claude Code second](0094-initial-coding-runners.md). See [per-agent starting preferences and comparison modes](0095-engine-comparisons.md) for the editable defaults and how to evaluate engines independently of delivery.
