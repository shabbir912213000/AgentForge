# ADR 0024 — Context-aware run cancellation

**Status** — Accepted. Option C provides separate **Cancel** and **Force cancel** commands.

**Later amendments**

- [0134 A10](0134-architecture-audit-resolutions.md#356--delivery-and-ownership) · On takeover, the successor inherits the owned PRs for monitoring and cancellation. PRs used only as evidence are excluded.
- [0134 A29](0134-architecture-audit-resolutions.md#360--recovery-and-artifact-integrity) · Recover cancellations, exclusions and dispatch pauses with revocations. If continuity is uncertain, hold affected work before any dispatch.

## Decision

Both commands end the selected workflow run. The Orchestrator records the operator, command, time and reason if supplied. It stops new dispatches and retries for that run, cancels outstanding waits and signals every active attempt in the run. Late results cannot advance it. Other runs continue under their own policies.

| Command | Effect |
| --- | --- |
| Cancel | Stop at the earliest safe point using the handling below. Preserve recoverable work. |
| Force cancel | Request immediate termination without waiting for a new checkpoint. Preserve existing artifacts. Unsaved work may be lost. |

A pause allows the same run to resume. Cancellation is terminal. Restart creates a new run that can [reuse validated work](0018-hybrid-checkpointing.md) after checking current inputs and permissions.

With either cancellation command, the operator chooses [when Issue Finder may reconsider the ticket](0025-rediscovery-after-cancellation.md).

## Handling work in progress

| State | Action |
| --- | --- |
| Queued or waiting for clarification or approval | Remove the pending work immediately. A later answer or approval cannot resume the cancelled run. |
| Analyzing requirements | Stop analysis and preserve available evidence. |
| Editing code | On Cancel, save a recovery snapshot before stopping. Preserve existing local commits under either command. |
| Running tests | Stop the tests and mark interrupted verification incomplete. |
| Creating a PR | Reconcile the provider's outcome before finalizing cancellation. If the PR exists, apply the published PR rule. Never retry creation as part of cancellation. |
| PR already published | Preserve the PR, set its status to **Wait for author** and report its existence in the console. |

For both commands, release each [capacity reservation](0023-capacity-reservations.md) only after confirming its execution stopped or was safely isolated. Show cancellation in progress while shutdown or reconciliation is unresolved. Preserve the run history, completed work, costs and external effects. Neither command deletes branches, closes PRs, reverts changes or removes tracker comments.

## Published PRs

Apply **Wait for author** to each open PR published by the cancelled run. A PR that was only an input to a [standalone review](0012-delegated-review.md) is outside that scope. Report each affected PR's link and the actual outcome. Preserve merged or closed PRs in their existing state.

The Git adapter maps the requested status to the host's supported operation through the Access Gateway. Check current permissions and required approvals. If the host cannot represent the status or access is denied, preserve the PR and flag the unapplied change for the operator. Never report success without confirmation.

## Example — cancellation during publication

1. The PR Agent sends a create request. The operator selects **Force cancel** before the response arrives.
2. AgentForge stops the PR Agent attempt and checks the original request with the Git host. The host confirms an open PR exists.
3. The authorized adapter sets **Wait for author**. The console shows the PR link, confirmed status and cancelled run. A repeated cancellation creates no duplicate PR or status update.

## Consequences

The operator can stop further delivery while preserving useful work and an accurate record of external effects. Force cancellation can lose recent edits. Resolving an uncertain external operation can take longer than stopping the worker.
