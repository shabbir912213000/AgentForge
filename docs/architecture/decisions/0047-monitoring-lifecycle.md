# ADR 0047 — Monitoring lifecycle per workflow

**Status** — Accepted. Option C lets each workflow choose when monitoring ends.

**Later amendments**

- [0134 A08](0134-architecture-audit-resolutions.md#353--durable-execution-and-module-ownership) · Start a fresh history for a long-running workflow at a tested size, carrying references, deadlines and duplicate protection. Record unchanged observations outside it.
- [0134 A10](0134-architecture-audit-resolutions.md#356--delivery-and-ownership) · On takeover, the successor inherits the owned PRs for monitoring and cancellation. PRs used only as evidence are excluded.

## Decision

By default, a delivery run that publishes PRs keeps [monitoring relevant sources](0046-relevance-based-monitoring.md) until **all PRs published by that run have merged or closed**. Drafts count from creation. If the run publishes no PRs, monitoring ends at **workflow completion**. This covers local work, branch-only delivery and workflows that skip publication.

Apply the default across repositories. While publication is pending or its outcome is uncertain, keep monitoring and [reconcile uncertain operations](0042-external-operation-ledger.md) before deciding that the set of PRs is complete. A PR referenced only as evidence does not extend the run's lifetime.

The operator can override the default per workflow.

| Policy | Monitoring ends when |
| --- | --- |
| Workflow completion | All configured delivery stages have finished. |
| PR publication | All intended PRs have been created, including drafts. |
| PR resolution | Every PR published for this delivery has merged or closed. |
| Ticket resolution | The tracker confirms a configured terminal ticket status. |
| Fixed duration | The configured monitoring period expires. |
| Manual | The operator stops monitoring. |

## Responsibilities and failure behavior

1. The Orchestrator records the effective policy and the outstanding conditions. When delivery work is complete and observation continues, the console shows **Monitoring**. Temporal preserves the wait without reserving a worker.
2. Authorized adapters report changes. If a provider cannot confirm a required state, show the evidence gap and retain the last known state. A failed read cannot establish resolution.
3. The Orchestrator delegates [impact assessment](0007-evidence-and-rework.md) as needed. A workflow may notify the operator without authorizing corrections. Any further work remains subject to permissions, approvals and the ticket's [existing rework limits](0016-rework-limits.md). Monitoring grants no authority to modify or revert merged code.
4. Record the reason monitoring ended and each known PR outcome. [Closing without merge](0054-unmerged-pr-closure.md) counts as resolution for monitoring. It does not establish successful delivery or [satisfy a merge dependency](0020-wait-for-merge.md).

The operator can stop monitoring a run at any time. This leaves active work, required checks and other runs' monitoring intact. [Cancellation](0024-run-cancellation.md) ends the run and its monitoring, with the usual reconciliation and **Wait for author** handling for open PRs. Late events cannot restart a cancelled run.

## Example — two repositories

1. The PR Agent opens an API PR and a dashboard draft. After the configured stages finish, the Orchestrator waits for both PRs under the default policy.
2. The API PR merges. The dashboard draft remains open, so the run continues monitoring relevant sources.
3. A maintainer closes the dashboard PR without merging. The adapter confirms the closure. The Orchestrator ends monitoring and shows the API change as merged and the dashboard change as closed without merge. The delivery remains [Partially merged](0053-cross-repository-merges.md).

## Consequences

The default keeps feedback visible while reviewers can still affect delivery. Long-lived drafts incur ongoing provider reads. Operators can select an earlier endpoint for workflows where humans take over after publication.
