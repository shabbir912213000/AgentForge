# ADR 0007 — Evidence changes, interruption and batched rework

**Status** — Impact-based re-evaluation, adaptive interruption and separate commits for successive sets of requirements are accepted. The [implementation batch cutoff](#implementation-batch-cutoff) is also accepted.

**Later amendments**

- [0134 A24](0134-architecture-audit-resolutions.md#356--delivery-and-ownership) · The implementation batch cutoff is accepted. Reject a required Analyzer gate that has no producer. Only the PR Agent publishes.

## Decision

At dispatch, record the requirements, evidence and repository revisions the Implementer receives. Keep those inputs stable for the attempt. Track later changes separately so the operator can tell which requirements each commit implements. A change to evidence does not migrate the [workflow version](0006-workflow-versioning.md).

### Assess the evidence

Use source events where available, periodic checks to catch missed updates and fresh checks before consequential actions. Compare the latest source state with the inputs used by affected work. Follow recorded dependencies to find affected analyses, changes, tests and approvals. Reuse unaffected results.

Assess comments under [ADR 0008 — When a comment establishes a requirement](0008-requirement-comments.md). Record the evidence and rationale. A code change can require adaptation or retesting even when the product requirement stays the same.

For commits pushed by another contributor to the same PR branch, apply the repository's [external commit policy](0050-external-pr-branch-commits.md) before publishing further work.

The Implementation Analyzer can assess meaning when configured. A [direct workflow](0003-core-delivery-agents.md) can use the same assessment within the Implementer's work. The Orchestrator applies the outcome and enforces gates in either case.

| Assessment | Action |
| --- | --- |
| Unrelated edit, duplicate event or discussion with no settled change | Keep working against the accepted requirements. Revisit the discussion when evidence changes. Create no rework. |
| Consequential uncertainty about whether current work is still valid | Investigate or request clarification. Pause affected work if continuing would be unsafe or wasteful. Hold advancement until resolved. |
| Confirmed compatible change | Finish the original scope, test it and commit it locally. Group the pending changes for follow-up. |
| Change invalidates part of the approach | Interrupt affected work as needed, preserve reusable work and reassess the affected stages. |
| Confirmed change invalidates the whole solution | Halt implementation promptly, supersede pending work based on the old solution and replan from current inputs. Preserve history without forcing an obsolete commit. |

### Preserve the history of each change

For each ticket and implementation effort, keep one pending request for compatible changes that accumulate while the Implementer is busy. Include confirmed changes from comments, acceptance criteria, descriptions and relevant code together. Reconcile superseded or reverted edits against the latest evidence. A net change of zero needs no rework. Duplicate delivery, retry or restart must not produce duplicate requests or commits.

The Implementer creates a local feature-branch commit for the original scope and a distinct follow-up commit for each subsequent batch, per affected repository. Link every commit to its input snapshot, source changes, producing attempt and test evidence in AgentForge. Preserve the original commit when applying follow-ups. Keep private ticket content out of public history.

The first commit can be a useful baseline while still being ineligible for publication. Recheck affected gates before dispatching follow-up work and before publication. A changed revision needs fresh verification and any required revision-specific approvals. A late result from halted work cannot advance. Only an authorized PR Agent may push or open a PR.

### Example — changes during an export implementation

| Time | Evidence or action | Result |
| --- | --- | --- |
| 09:00 | The Implementer starts a CSV export. | The original input snapshot covers CSV only. |
| 09:05 | Two people debate adding a timezone column. | No decision yet. No rework. |
| 09:12 | A decision confirms the timezone column. The acceptance criteria and description are updated separately. | One pending request covers the agreed behavior. |
| 09:16 | A relevant API change renames the timezone field. | Add the required adaptation to the same request. |
| 09:20 | The Implementer finishes and tests the original export. | Commit A records the original CSV implementation. |
| 09:22 | The Orchestrator dispatches the combined follow-up with commit A and the updated evidence. | Commit B adds the column using the renamed field. |
| 09:40 | After B is complete, a separate decision adds a date format option. | A new request produces commit C. |

If the team instead cancels file exports entirely at 09:12, halt the CSV implementation then. Do not wait for commit A.

## Implementation batch cutoff

This rule covers dispatch of implementation work. Analyzer reassessment has [its own cutoff](0061-clarification-and-confirmation.md#69--resume-automatically).

Freeze a batch when the Orchestrator dispatches its first attempt. Include changes confirmed while waiting for capacity. Later compatible changes collect for the next batch. A retry keeps its batch identity. A radical change can interrupt any batch.

## Consequences

Operators can trace a changed requirement to a specific commit. Grouping pending updates avoids repeated work for the same decision. Finishing an earlier scope can cost extra time. When deciding whether to continue requires an independent assessment, the Orchestrator [requests a specialist review](0012-delegated-review.md) and routes the outcome.
