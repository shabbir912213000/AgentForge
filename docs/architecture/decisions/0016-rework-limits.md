# ADR 0016 — Rework limits per ticket

**Status** — Accepted. [ADR 0038](0038-ci-rework.md) adds a separate CI allowance and increases the shared default.

## Decision

The Orchestrator applies configurable limits to automatic correction cycles for each ticket. Both opt-in [Review Agent modes](0012-delegated-review.md) and [human PR feedback](0048-human-pr-feedback.md) share the Review allowance. The allowance applies even when the Review Agent is disabled.

| Counter | Default maximum |
| --- | ---: |
| Corrections triggered by automated review or human PR feedback | 2 |
| Corrections triggered by QA | 2 |
| Corrections triggered by CI | 2 |
| Total corrections across Review, QA and CI | 4 |

Count one [batch of corrections](0007-evidence-and-rework.md) as one cycle, regardless of the number of findings. For a [mixed-source batch](0104-reliable-handoffs.md), count one shared cycle and one cycle for each source that triggers a correction. Check all applicable limits before starting. Preserve counts across revisions and restarts. A retry of the same batch cannot consume another cycle.

The initial implementation, newly confirmed requirements, infrastructure failures, execution retries and discussions without code changes consume no correction cycles. [Integrating external commits](0050-external-pr-branch-commits.md) and [testing or integrating target branch updates](0051-target-branch-updates.md) alone consume no cycles. The Implementer still [assesses each finding](0013-finding-assessment.md). A disagreement can go to [human arbitration](0014-human-arbitration.md) without consuming a cycle.

After the final permitted correction, run the configured verification on the new revision. If another correction would exceed either limit, follow the [operator intervention process](0017-operator-intervention.md).

## Example

1. Review identifies three defects. The Implementer fixes them together. Review has used one cycle and the ticket has used one.
2. The revised change passes review. QA finds a defect and the Implementer corrects it. QA has used one cycle and the ticket has used two.
3. CI finds two related defects in the draft PR. The Implementer fixes both in one batch. CI has used one cycle and the ticket has used three.
4. PR review identifies another defect. A second review correction brings the ticket to four cycles. Verification can run again, but a fifth correction requires operator intervention even though QA and CI each have one cycle left.

## Consequences

The individual limits bound repeated corrections from one source. The shared limit bounds the cost of alternating between sources. The operator may need to intervene while an individual source still has capacity.
