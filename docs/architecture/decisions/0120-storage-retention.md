# ADR 0120 — Persistent storage, retention and deletion

**Status** — Accepted. Discussion decisions 269–274.

**Later amendments**

- [0134 A31](0134-architecture-audit-resolutions.md#360--recovery-and-artifact-integrity) · Protect a pending artifact from cleanup before accepting it. Reject any artifact already claimed for deletion.

Keep durable business records, execution state and recovery artifacts outside disposable workspaces. Separate payload lifetimes from the history needed to explain a decision. Apply [current access restrictions](0066-knowledge-access-and-retention.md) at retrieval time.

## 269 — Database topology

Start with one PostgreSQL cluster per installation. Keep AgentForge business data and Temporal persistence and visibility in separate databases with separate service credentials.

This simplifies backups and operation on one host. The databases share a failure domain. Only the appropriate services own their schemas. Keep the option to separate clusters later.

## 270 — Storage layout

Use persistent storage by purpose. Separate database storage, durable artifacts, host configuration, caches, disposable workspaces and backup staging.

Use portable artifact identifiers. Recreate checkouts and caches on demand. A Windows drive path or runner session is never required to identify accepted evidence.

## 271 — Artifact integrity

Publish immutable artifacts before accepting their references. Stage, verify size and checksum, finalize, then record the reference transactionally.

Failed publication leaves the result pending. Clean unreferenced objects only after a grace period and reference checks. Mark missing or corrupt evidence unavailable and hold dependent actions until repaired or reverified.

## 272 — Retention periods

Set configurable retention by data class. Use the starting periods below with project overrides within installation restrictions. Start clocks at the stated event.

Keep usage predictable. Display retention and estimated storage effects before applying shorter policies. Treat payload expiry separately from retaining permitted provenance.

| Data class | Starting retention |
| --- | --- |
| Active runs and essential recovery state | Until the last dependency ends or a stricter data policy applies |
| Disposable workspaces | Remove after verified handoff, completion or cancellation |
| Superseded checkpoints | Seven days after terminal completion under [ADR 0099](0099-runtime-monitoring-and-recovery.md) |
| Redacted diagnostics and temporary extracts | 14 days after capture |
| Closed Temporal execution histories | 30 days after closure, subject to supported configuration. Keep business records independently. |
| Inactive chat content and attachments | 90 days after last activity, with an explicit keep option where permitted |
| Large test outputs, comparison payloads and evidence snapshots | 90 days after completion. Preserve required evidence under [decision 273](#273--protected-dependencies). |
| Run summaries, decisions, accepted structured results and costs | One year after closure or final reconciliation, whichever is later |
| Access audits, approval records and external operation history | Two years after resolution. Retain minimal duplicate-prevention identifiers longer where still needed. |
| Configuration, agent and workflow versions | While referenced or active, then one year after retirement or last use, whichever is later |

These are operational choices. Apply the installation's actual data policy and [source restrictions](0066-knowledge-access-and-retention.md) before enabling retention or off-host copies. Archiving a thread does not erase a decision or approval.

## 273 — Protected dependencies

Protect live dependencies. Pin required checkpoints, unresolved approvals, active waits, pending financial holds, unreconciled writes, referenced versions and evidence required by open work.

Recheck permissions on every read. If a mandatory deletion overrides a hold, remove the restricted material, record the gap and reassess or block affected work. Never treat expired evidence as a successful check.

## 274 — Cleanup and deletion

Run daily cleanup with preview and audit. Support scoped export and purge, including derived copies, caches, search records and chat attachments.

List affected work and storage first. Keep an independently recoverable record of deletion and revocation decisions. Reapply it before restored data becomes accessible. Expire protected backup copies on their own declared schedule and disclose the delay.
