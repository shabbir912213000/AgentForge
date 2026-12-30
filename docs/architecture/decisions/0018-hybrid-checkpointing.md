# ADR 0018 — Hybrid checkpointing and recovery

**Status** — Accepted. [ADR 0099](0099-runtime-monitoring-and-recovery.md) defines checkpoint timing and recovery snapshot retention. The exact storage format remains open.

## Decision

Save progress at meaningful milestones and periodically during long-running work. Milestones give a replacement worker a coherent place to resume. Periodic snapshots limit the work lost between milestones, but can capture an incomplete edit.

Temporal coordinates recovery. AgentForge records the operation, attempt, workflow version, input references, repository baselines, decisions, completed steps and remaining work. Store recoverable workspace changes behind artifact storage, separate from [delivery commits](0007-evidence-and-rework.md). Exclude credentials and keep workspace contents out of workflow history. Apply the configured retention policy to recovery data.

## Recovery rules

Give a logical operation a stable identifier across retries. Check its recorded result before repeating work. A checkpoint cannot satisfy a workflow gate.

| State found after interruption | Next action |
| --- | --- |
| A result was saved before the worker reported completion | Reuse the result if accepted and current. If acceptance is pending, finish validation before advancing. Preserve stale results for audit. |
| Implementation is incomplete | Restore the latest usable checkpoint in a fresh isolated workspace. Fall back to an earlier checkpoint if validation fails. |
| A test run was interrupted | Rerun the affected tests against the restored revision. |
| A PR or comment may already exist | Check the [External Operation Ledger and provider evidence](0042-external-operation-ledger.md). Reuse confirmed results and hold any write that cannot safely be retried. |
| A run is waiting for clarification, approval or intervention | Resume the existing wait without consuming worker capacity or issuing a duplicate request. |

Recheck [current permissions and workflow restrictions](0006-workflow-versioning.md) before resuming. Reassess changed inputs and preserve superseded work. A late attempt cannot replace a newer accepted result. Retrying the same correction batch preserves its [rework count](0016-rework-limits.md).

## Example

1. The Implementer finishes an export query and saves a milestone checkpoint. A later periodic snapshot captures a partially edited formatter.
2. The host restarts. A replacement worker validates the stored inputs and restores the latest snapshot. If the formatter edit cannot be recovered safely, it restores the query milestone instead.
3. The Implementer completes the formatter, runs unit tests and returns the exact change. Recovery snapshots never appear as extra feature commits.

## Consequences

Recovery can avoid repeating model calls and completed work. Snapshot storage, validation and cleanup add overhead. The first read-only milestone can exercise saved analysis results and durable waits before workspace recovery is needed.
