# ADR 0091 — Execution method selection and fallback

**Status** — Accepted. Discussion decision 132 supports three policies per agent. The initial default is **Ordered fallback**.

## Decision

The operator configures the approved [execution methods](0089-hybrid-agent-execution.md) for each agent. Entries can include native execution and specific external coding runners. The Orchestrator supplies the assignment and constraints. The runtime selects an eligible method and records the policy, candidates, exclusions, choice and reason.

| Policy | Selection and recovery |
| --- | --- |
| Fixed | Use only the specified method. If it cannot run, wait for recovery or operator intervention. |
| Ordered fallback | Choose the first eligible entry in the configured order. If it becomes unavailable or ineligible, consider approved alternatives in order. |
| Dynamic | Compare eligible methods for the assignment using task complexity, required capabilities, supported models and effort, quotas, expected cost, comparable performance, reliability and speed. Allow the operator to restrict candidates or override the selection with an eligible method. |

All methods must satisfy the same permissions, [workspace restrictions](0090-workspace-tools.md), isolation, data policy, quality, [billing](0085-model-entitlements.md), spending, cancellation and audit requirements. An alternative must be explicitly configured. Native execution is eligible only when allowed. The ordered list applies to execution methods. [Model selection](0077-intelligent-model-selection.md) remains dynamic within the run's approved configurations.

## Handoff and recovery

1. Before execution begins, the runtime can select an authorized alternative automatically under the configured policy. If none qualifies, report the limiting condition and wait without occupying a worker.
2. During execution, require a [validated checkpoint](0018-hybrid-checkpointing.md) and confirmation that the prior execution stopped or was [safely isolated](0023-capacity-reservations.md) before starting a replacement. A missed heartbeat alone is insufficient. If either check fails, hold the handoff and surface the obstacle.
3. Reconcile uncertain effects, recheck eligibility and capacity, then resume the same assignment from permitted evidence and verified work. Preserve completed operations, artifacts, spending, retry counts and evidence. Never repeat a completed external action or reset an allowance by switching.
4. Preserve the previous attempt and record the handoff. The replacement returns the same required structured result for validation and acceptance.

## Example and rationale

An Implementer prefers an external runner, followed by native execution. The runner exhausts its quota after editing two files. AgentForge confirms it has stopped, validates the checkpoint and saved diff, then rechecks native eligibility. If authorized, native execution resumes with the edits and remaining budget. Otherwise the assignment waits and the operator can inspect why.

Ordered fallback gives the operator predictable behavior while AgentForge gathers comparable runner performance data. Dynamic selection can use that evidence where available. The [runner and model selection rules](0092-runner-model-precedence.md) define how the policy narrows eligible candidates. The [order of adapter development](0094-initial-coding-runners.md) leaves the operator free to choose a different preference order. [Comparison trials](0095-engine-comparisons.md) keep each selected engine fixed so a fallback cannot distort the results.
