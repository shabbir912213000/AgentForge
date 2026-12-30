# ADR 0099 — Runtime monitoring, recovery and operator controls

**Status** — Accepted. Discussion decisions 154–159. Timing and retention values are configurable. Routine monitoring must consume zero model tokens.

**Later amendments**

- [0134 A05](0134-architecture-audit-resolutions.md#354--authority-and-intervention) · After revocation, keep capacity reserved until affected work has stopped or been isolated.
- [0134 A07](0134-architecture-audit-resolutions.md#353--durable-execution-and-module-ownership) · Only one worker may move a reservation generation from reserved to running. Never release an uncertain launch on a timeout alone.

## 154 — Worker health and progress

Use deterministic worker and supervisor code for all three checks. The monitoring path uses **zero model calls and zero model tokens**, including when a check flags a problem. Read recorded activity events, process state and deadlines. Never send a prompt to test liveness or infer progress.

| Signal | Configurable default | Response |
| --- | --- | --- |
| Worker heartbeat | Every 15 seconds | Renew the active [capacity reservation](0023-capacity-reservations.md). |
| Missing heartbeat | 60 seconds since the last heartbeat | Mark ownership suspect and check the execution environment. |
| No observed progress | Five active minutes | Inspect the current command or request, deadline and last progress. Surface a possible stall when unresolved. |

A quiet build can still be healthy. Silence cannot authorize duplicate execution or automatic force cancellation. These checks consume ordinary compute and storage. Work already running and separately admitted retries or comparisons can consume tokens independently of monitoring.

## 155 — Safe replacement

Require positive confirmation before replacement. Give each attempt a unique ownership generation. On lost contact, stop accepting new actions from the old generation and have the [sandbox supervisor](0139-sandbox-supervisor.md) verify termination or effective isolation of all processes. Read-only native work can instead be [fenced by its ownership generation](0139-sandbox-supervisor.md#372--lost-native-attempts-in-m1). Hold the reservation while ownership or isolation is uncertain. Reject late writes and results, reconcile external effects and report unresolved cases to the operator.

## 156 — Recovery checkpoints

Checkpoint at milestones, before planned pauses and every five active minutes when work changed. Store metadata in AgentForge and changed files, local commits and required artifacts by reference. Exclude secrets and rebuildable dependencies. Validate recoverability. Fall back to an earlier valid checkpoint if necessary. An interrupted attempt cannot automatically switch without a safe handoff.

## 157 — Retry policy

Classify failures before retrying. Allow up to two safe retries for transient infrastructure failures with initial delays of 30 seconds and two minutes, honoring provider recovery signals and existing tighter limits. Share one allowance across layers. Do not multiply retries inside Temporal, adapters and runners. Temporal retries by default, so set [an explicit policy on every activity](0141-activity-retries.md#374--one-attempt-per-agent-activity). For permissions, missing prerequisites, defects or uncertain effects follow the appropriate recovery path.

## 158 — Cleanup and retention

Dispose of workspaces after verified handoff, completion or cancellation. Preserve recovery material before cleanup. Keep superseded recovery snapshots for seven days after terminal completion by default. Protect active waits, the latest required recovery point, accepted artifacts and audit records under their own retention rules. Report cleanup failures and reconcile abandoned environments on startup.

## 159 — Operator timeline

Expose a live execution timeline in the console. Show runner and model, phase, workspace revisions, tool summaries, test outcomes, time, cost, progress, checkpoints and wait reasons. Offer scoped pause, resume, retry, approval, Cancel and Force cancel. Reuse existing authorization and cancellation rules. Explain disabled actions. Exclude raw prompts, unrestricted terminal access, secrets and private reasoning. Record interventions and outcomes.

## Verification

Exercise lost worker contact, quiet long-running commands, duplicate signals, late results, interrupted approval, corrupt snapshots, worker restart and failed cleanup. Assert that monitoring makes no model requests, a lost heartbeat cannot create a second delivery owner and recovery does not repeat completed external actions. Preserve the [cancellation rules](0024-run-cancellation.md) and [checkpoint validation](0018-hybrid-checkpointing.md).
