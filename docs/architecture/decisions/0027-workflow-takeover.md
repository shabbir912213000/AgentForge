# ADR 0027 — Impact-based workflow takeover

**Status** — Accepted. Option C uses configurable takeover policies. **Safe automatic** is the default.

**Later amendments**

- [0134 A10](0134-architecture-audit-resolutions.md#356--delivery-and-ownership) · On takeover, the successor inherits the owned PRs for monitoring and cancellation. PRs used only as evidence are excluded.
- [0134 A11](0134-architecture-audit-resolutions.md#353--durable-execution-and-module-ownership) · Switch workflow versions only at a quiet boundary, after dispatch stops, earlier messages are rejected and effects settle.

## Decision

When a higher-priority workflow matches [work another workflow owns](0026-workflow-exclusivity.md), the Orchestrator compares the scope, completed work, remaining gates and effective permissions. Operators can configure the policy for each direction of transfer. A takeover creates a linked successor run. [Migrating a run to a newer version of its own workflow](0006-workflow-versioning.md) remains a separate operation.

| Policy | When ownership can change |
| --- | --- |
| Never | The current workflow retains ownership. |
| Manual | The operator approves the specific transfer after reviewing its impact. |
| Safe automatic | Transfer automatically when the scope is compatible, existing safeguards are preserved and authority does not expand. Otherwise request operator approval. |
| Policy-authorized | Allow the specific transition and differences explicitly authorized in advance. Any change beyond that authorization requires reassessment and approval. |

Every policy respects [mandatory restrictions](0005-orchestration-policy.md#effective-authority). Approval to transfer ownership grants no permission to publish, merge or perform another restricted action.

## Safe automatic assessment

The same safeguards apply before implementation starts and during active work. An equivalent workflow can take over directly. If the successor adds verification, schedule the additional checks. If it removes required verification, relaxes approval requirements or expands permissions, show the difference to the operator and wait for a decision. Reassess material scope changes before transferring affected work. Keep the current owner while the decision is pending.

## Handoff

1. Record both workflow versions, affected scope, policy, evidence, decision and any authorization. Recheck eligibility and current restrictions before transfer.
2. Stop new dispatches for the affected work. Save a [checkpoint](0018-hybrid-checkpointing.md) where needed, confirm the previous execution has stopped or been safely isolated and reconcile uncertain external operations. Preserve any published PR and reassess its remaining gates.
3. Atomically transfer the ticket's delivery responsibility across all affected repositories to one successor, link the runs and mark the original run **Superseded**. Independent assessments keep their owners. A failed handoff or repeated request cannot create two owners. Late results from the previous owner cannot advance the successor.
4. Preserve completed work, evidence, checkpoints, costs, [consumed rework cycles](0016-rework-limits.md) and audit history. Validate artifacts against current inputs before reuse. Preserve the approval history and obtain any approvals required for the successor's own run and revision. Acquire [capacity](0023-capacity-reservations.md) before resuming execution.

Superseding a run does not trigger cancellation actions such as setting a PR to **Wait for author** or excluding the ticket from discovery.

## Example — a bug becomes a critical incident

1. Standard delivery has implemented a fix and used one QA correction. Emergency delivery now matches with higher priority.
2. Emergency delivery skips a required review and would publish automatically. Under Safe automatic, the console shows both differences and requests approval. The original run still owns the work.
3. If the operator approves and mandatory policies allow the transfer, AgentForge hands over the exact revision and evidence. The successor still has one QA correction recorded. If the operator declines, Standard delivery retains ownership.

## Consequences

Compatible workflows can take over without duplicating implementation. Comparing safeguards and reconciling in-flight operations can delay a transfer, especially when a published change needs verification.
