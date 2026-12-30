# ADR 0115 — Live operations and intervention

**Status** — Accepted. Discussion decisions 236–242.

**Later amendments**

- [0134 A03](0134-architecture-audit-resolutions.md#354--authority-and-intervention) · Render retrieved evidence inert.
- [0134 A33](0134-architecture-audit-resolutions.md#354--authority-and-intervention) · Provide a persistent emergency hold that blocks new external actions, including reads. It is separate from pausing dispatch.
- [0140](0140-console-session.md) · Every command needs an authenticated console session.

Use Operations to explain what happened, what is waiting and what the operator can safely change. The [Orchestrator](0004-workflow-orchestration.md) owns workflow progress. The console submits commands and displays confirmed outcomes.

## 236 — Ticket and run views

Make the ticket the main work view. Show the current goal, workflow, owner, status, blocker, next expected action and cost. Expand into runs, stages, attempts, repositories and PRs.

Keep separate histories for reassignment, takeover and retry. Link discovery and pre-assignment readiness even before a delivery workflow exists. Provide a run-centric view for operations spanning several tickets.

## 237 — Progress

Show planned and actual progress together. Use a compact stage timeline, an optional dependency view and an expandable event log.

Show configured mode separately from outcome. Distinguish skipped, intentionally stopped, waiting, blocked, failed, cancelled and completed work. Show completed milestones and elapsed time. Avoid invented percentages and speculative completion times.

## 238 — Queues and capacity

Explain queueing and capacity. Show available and reserved slots, waiting tickets, priority reasons, dependencies, resource conflicts and the next eligibility check.

Preview which tickets a priority change could delay. Reflect independent work continuing during waits. A priority change cannot create capacity or override a prerequisite.

## 239 — Evidence

Give every important result an evidence view. Show the verdict, cited inputs, changes, assumptions, unresolved questions, verification, cost and what changed since the previous result.

Open exact permitted revisions and show stale or superseded results clearly. Distinguish observed evidence from an agent's assessment. Keep secrets, private reasoning and unrestricted terminals out of the console.

## 240 — Intervention

Offer scoped, state-aware controls. Show the valid actions and explain unavailable ones. Distinguish pausing dispatch, pausing at a safe point, resuming, retrying a failed step, starting a new run and taking over.

Reuse [intervention](0017-operator-intervention.md) and [cancellation](0024-run-cancellation.md) rules. Separate Cancel from Force cancel. Show preserved work, surviving PRs, rediscovery behavior and unresolved effects.

## 241 — Pause dispatch

Add a prominent Pause dispatch control. Support installation, project and workflow scope. Prevent new agent assignments, including retries and evaluation work in scope. Show active work that may still finish.

Keep monitoring, deadlines, reconciliation and recovery controls running. Provide a separate option to request safe pauses of active work. Persist until explicitly resumed. Preview queued work before reopening dispatch and recheck eligibility.

Pausing dispatch alone allows active assignments to finish. A safe pause also requests that running work stop at a checkpoint. [Cancel and Force cancel](0024-run-cancellation.md) end selected runs and retain the existing rules for preserving published PRs and reconciling external effects.

## 242 — Bulk actions

Make bulk operations explicit. Start with common actions such as pause, resume and retry eligible failures. Distinguish selected rows from all matches and freeze the reviewed target list.

Display affected count, exclusions and impact. Recheck each item, report partial results and allow retry of unresolved items. Exclude blanket approvals, mass force cancellation and silent future matches.
