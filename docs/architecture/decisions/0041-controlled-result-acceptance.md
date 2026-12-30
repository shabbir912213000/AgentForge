# ADR 0041 — Versioned results and controlled acceptance

**Status** — Accepted. Option C preserves result history and allows at most one accepted result per logical operation.

**Later amendments**

- [0134 A31](0134-architecture-audit-resolutions.md#360--recovery-and-artifact-integrity) · Protect a pending artifact from cleanup before accepting it. Reject any artifact already claimed for deletion.
- [0134 A36](0134-architecture-audit-resolutions.md#355--discovery-evidence-and-clarification) · Accept each validated ticket or page as a complete unit, with its records, cursor and handoffs together.

## Decision

Agent completion, acceptance of a result and authorization to advance are separate events. The Orchestrator identifies each logical operation in a workflow run. A retry keeps the operation identifier and receives a new attempt identifier. Resubmitting the same result after losing an acknowledgement keeps both identifiers. A new assessment after a material input change gets a new operation linked to the previous one.

Each submission identifies the run, operation, attempt, agent configuration version, input and evidence revisions, and output artifact references. Keep distinct submissions and their dispositions for audit. A stored artifact alone cannot satisfy a gate.

| Submission | AgentForge response |
| --- | --- |
| Identical submission from the same attempt | Return the recorded outcome without applying it again. If validation is pending, continue the existing validation. |
| Different results claiming the same attempt | Preserve the discrepancy and flag it for investigation. Never overwrite the earlier result. |
| Superseded attempt or cancelled run | Record the reason and prevent advancement. |
| Materially stale evidence | Preserve the result as stale and [reassess affected work](0007-evidence-and-rework.md). |
| Current, authorized attempt with valid inputs and output | Accept once and record the progression decision, which can be a wait or stop. |

## Atomic handoff

AgentForge validates the submission and checks that its referenced artifacts are available. In one PostgreSQL transaction, recheck the current run, attempt, authorization and relevant input versions, enforce uniqueness of acceptance per operation, and record the accepted result references and progression decision together. Concurrent submissions cannot create two accepted results.

Record the next step as part of that decision. After commit, the activity returns the decision and the Orchestrator coordinates any authorized follow-up through Temporal. Repeating the activity returns the same decision. Use the [outbox](0141-activity-retries.md#375--what-the-outbox-carries) only when the decision starts outside a workflow. Give each follow-up a stable identifier so [recovery](0018-hybrid-checkpointing.md) can resume a pending dispatch without starting duplicate work. Recheck current gates before acting. Returning a historical acceptance cannot revive an obsolete authorization.

## Example — a late readiness result

1. The Analyzer starts assessing ticket revision 1. A material change supersedes that assessment and the Orchestrator requests a new one for revision 2.
2. AgentForge accepts `NeedsClarification` for revision 2 and records a wait. The worker loses the acknowledgement and submits the result again. It receives the recorded outcome. No second wait is created.
3. The first assessment reports `ReadyForImplementation` for revision 1. AgentForge retains it as stale. The ticket stays in its existing clarification wait.

## Consequences

Atomic acceptance prevents duplicate advancement and preserves evidence for troubleshooting. It adds validation, storage and coordination work. The transaction covers AgentForge's records only. Use the [External Operation Ledger](0042-external-operation-ledger.md) to reconcile uncertain external writes.
