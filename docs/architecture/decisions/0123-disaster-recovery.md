# ADR 0123 — Restart and disaster recovery

**Status** — Accepted. Discussion decisions 287–292.

**Later amendments**

- [0134 A29](0134-architecture-audit-resolutions.md#360--recovery-and-artifact-integrity) · Recover cancellations, exclusions and dispatch pauses with revocations. If continuity is uncertain, hold affected work before any dispatch.
- [0134 A30](0134-architecture-audit-resolutions.md#360--recovery-and-artifact-integrity) · Prove the original host is isolated before the final reconciliation, then repeat provider scans. Otherwise stay in inspection mode.
- [0140](0140-console-session.md) · Sessions from before a restore are invalid.

An ordinary restart preserves durable storage. Restoring an older [recovery set](0121-backup-objectives.md) can lose local records of actions that already reached external systems. Reconcile both known uncertainties and the missing interval before re-enabling writes.

## 287 — Recovery path

Distinguish ordinary restart from disaster restore. Automatically recover a healthy existing installation after restart. Restore backups only through an explicit recovery procedure into an isolated target.

A database outage, missing volume or corrupt store must never trigger an automatic reset, rollback to yesterday or creation of a new installation. Preserve evidence for diagnosis.

## 288 — Isolated recovery mode

Start a restored system in recovery mode. Block scheduling, mutations, dispatch, real model calls and external writes outside the controlled recovery procedure. Validate identity, database compatibility, artifacts and current security policy.

Recover current deletions, grant revocations, spending restrictions and credential state before exposing data. If policy changes since the backup cannot be established, require operator revalidation. Allow authorized provider reads for reconciliation.

## 289 — Missing external history

Treat the gap after the backup as unknown. Reconcile both unresolved [External Operation Ledger](0042-external-operation-ledger.md) entries and actions that may be entirely absent from the restored ledger. Review provider events, branch revisions, PRs, comments, ticket transitions and attributable charges since the recovery point.

A write can succeed after the last backup. Rebuild confirmed receipts and deduplication records. Hold ambiguous writes and uncertain costs for investigation. An empty search alone never authorizes a retry. If the affected scope cannot be bounded, keep that connection's writes paused.

## 290 — Workflow resumption

Resume from durable state. Reuse current accepted results, restore validated checkpoints, rerun interrupted verification and recheck permissions, revisions, ownership, capacity and budgets before dispatch.

Preserve valid waits and existing version pins. Expire overdue approvals using their [original clocks](0073-permission-request-timeout.md). Never revive a consumed approval after data loss. If prior use is uncertain, require fresh authorization after reconciliation.

## 291 — Missed schedules

Coalesce missed discovery intervals. Run one catch-up scan per enabled schedule with an overlapping cursor, deduplicate and then return to normal cadence. Honor deliberate pauses.

Reconcile missed notifications and webhook events. Use a wider rescan when cursors are unreliable. Keep elapsed permission deadlines and local working-hour calculations distinct. Do not replay every missed timer as a fresh ticket assignment.

## 292 — Partial corruption

Recover damaged components conservatively. Repair individual missing artifacts by verified identity. For incompatible business and Temporal state restore the most recent complete matching set in isolation.

If no matching set exists, expose permitted history read-only and show which runs need reconstruction. Never manufacture successful results. Require reconciled external effects and operator approval before starting replacement runs.

## Example — the backup predates a successful PR

1. The last complete recovery point is 10:00. At 10:12 a provider creates a PR. The host fails at 10:15. The 10:00 database contains neither the PR nor its write intent.
2. Recovery identifies the missing interval, checks authorized provider history and finds a PR for the exact repository, branch and change. The adapter verifies the association before recording the recovered receipt.
3. If the match is ambiguous, hold publication and give the operator the evidence. Independent verified work can resume after activation. An old ledger alone cannot guarantee exactly-once delivery.
