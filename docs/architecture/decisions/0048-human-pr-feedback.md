# ADR 0048 — Human feedback on open PRs

**Status** — Accepted. Option C is the default per workflow. Corrections from human feedback share the Review allowance.

**Later amendments**

- [0134 A20](0134-architecture-audit-resolutions.md#357--publication-safety) · Match incoming comments against AgentForge's own writes before treating them as human. Assess later human edits separately.

## Decision

For a delivery run [monitoring an open PR](0047-monitoring-lifecycle.md), the workflow controls which human feedback reaches the Implementer. The optional [Review Agent](0012-delegated-review.md) can be disabled in all three modes.

| Mode | Behavior |
| --- | --- |
| A — Notify only | Surface feedback to the operator. The operator decides whether to initiate work. |
| B — Formal change requests only | Automatically investigate formal requests for changes. Show other comments to the operator. |
| C — Context-aware feedback handling (default) | Assess relevant feedback by its meaning in the discussion, including ordinary comments and questions. A formal review verdict is optional. |

## Responsibilities and handoff

1. The authorized adapter reports the thread, comment, reviewed revision and current PR state. The Orchestrator applies the workflow mode and supplies the Implementer with the discussion, requirements and current revision. Repeated notifications for the same evidence cannot start duplicate work.
2. The Implementer [assesses each finding](0013-finding-assessment.md) against the current code and returns a response with evidence. If the PR has advanced, check whether the finding still applies. If the current revision is unavailable, report the gap and hold the affected correction.
3. The Orchestrator routes the assessment according to the table below. It checks the current revision, permissions, capacity and remaining limits before dispatching corrections. Independent work can continue while a disputed point waits.

| Implementer's assessment | Next action |
| --- | --- |
| Agrees with an in-scope defect or improvement | Group compatible authorized fixes into one [rework batch](0007-evidence-and-rework.md). Verify the resulting revision afresh. |
| Disagrees or finds the issue already addressed | Prepare a reasoned response citing the relevant code, revision or test. Escalate persistent disagreement to the [operator](0014-human-arbitration.md). |
| Question | Prepare an explanation. A question alone starts no correction. |
| Proposed requirement change | Apply the [requirement confirmation rules](0008-requirement-comments.md) before changing scope. |
| Conflicting instructions | Hold the disputed point until resolved. Preserve the discussion and evidence for human arbitration if needed. |

AgentForge records each response internally. Pushing a revision, posting a reply and resolving a thread each require separate permission. The [PR Agent](0040-unified-pr-agent.md) can publish a verified revision only under the configured publication policy. It applies the [review thread resolution policy](0049-review-thread-resolution.md) to each discussion. An assessment grants no external permissions.

## Shared allowance

Human PR feedback and both Review Agent modes use the same [Review and total counters](0016-rework-limits.md). One correction batch consumes one Review cycle and one total cycle, even when it combines human and automated findings. Assessment, discussion and newly confirmed requirements consume no correction cycles. If either limit would be exceeded, request [operator intervention](0017-operator-intervention.md).

## Example — an ordinary comment after automated review

1. An automated implementation review already led to one correction. A human reviewer comments on the published PR that the export omits the last page and asks why the results are sorted by date.
2. The Implementer reproduces the defect on the current revision and explains the ordering. The Orchestrator checks the limits and dispatches one correction. The question costs no extra cycle.
3. With the default limits, the fix consumes the second Review cycle. After fresh verification, the PR Agent can publish the update if authorized. A further review correction needs operator intervention even if the ticket has unused total cycles.

## Consequences

Workflows can catch defects reported informally without requiring a second reviewer. Assessing ordinary comments adds agent calls. A shared allowance bounds repeated corrections across reviewers.
