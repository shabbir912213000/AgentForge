# ADR 0017 — Operator intervention at a rework limit

**Status** — Accepted

## Decision

When another correction would exceed a [rework limit](0016-rework-limits.md), the Orchestrator pauses the affected ticket, releases worker capacity and sends the operator a console inbox item. Show the current revision, findings, previous attempts, evidence, accumulated cost and the limits reached. Independent tickets can continue.

| Operator action | Effect |
| --- | --- |
| Authorize additional cycles | Grant a specified number of extra cycles for this ticket. Show which source and total limits the grant extends. Preserve consumed counts and workflow defaults. |
| Provide guidance | Attach instructions to the next attempt. If another correction needs an extra cycle, it still requires an explicit grant. |
| Take over manually | Stop automated work on the ticket and hand the operator the saved change, baseline, evidence and outstanding findings. |
| Dismiss a finding | Record the justification against the finding and reviewed revision under [human arbitration](0014-human-arbitration.md). Preserve the original report. |
| Cancel | End the run for the ticket and retain existing artifacts and history. |

Record the operator, action, affected ticket and revision, time and outcome. A repeated delivery of the same intervention must not grant extra cycles twice. Before resuming, recheck the current revision, permissions, required verification, approvals and remaining limits. An intervention cannot waive mandatory checks or authorize publication.

## Example

1. A ticket has used two review corrections, one QA correction and one CI correction. QA identifies another defect. The total allowance is exhausted, so the Orchestrator waits.
2. The operator supplies reproduction steps and grants one additional total cycle. The QA allowance already has one cycle left.
3. The Orchestrator rechecks eligibility and dispatches the correction when capacity is available. This ticket can now use a fifth cycle. Other tickets retain the default of four. The changed revision needs [fresh verification](0015-sequential-verification.md).

## Consequences

The operator can recover an individual ticket without changing automation for other work. A ticket can remain paused until the operator acts, including across restarts.
