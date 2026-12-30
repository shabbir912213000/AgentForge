# ADR 0121 — Backup coverage and recovery objectives

**Status** — Accepted. Discussion decisions 275–280.

A usable recovery point includes the [persistent stores](0120-storage-retention.md) needed to resume the same installation. A complete database backup can still reference missing artifacts. Report the latest complete off-host point and the age of the last successful restore drill.

## 275 — Recovery targets

Set separate targets for each environment. The recovery point objective (RPO) measures potential loss of recorded data. The recovery time objective (RTO) measures time from declaring recovery to validated operation.

| Environment | Target RPO after host failure | Target RTO |
| --- | --- | --- |
| Laptop | 24 hours of active work | 8 hours |
| Linux server | 1 hour | 4 hours |

These are configurable targets to verify in drills. Include delays for access or replacement capacity in measured times. Accept single-host downtime initially. [Planned transfers](0122-host-migration.md) target zero loss of recorded state.

## 276 — Laptop backups

Back up the laptop daily while used and before moves or upgrades. Prefer a short, coordinated pause and portable database exports with artifacts and configuration. Catch up an overdue backup on startup or wake.

Keep a local recovery copy and sync an encrypted copy to approved independent storage. Warn when offline or overdue. Local-only copies do not cover device loss. Report the actual age of the last protected point.

## 277 — Server backups

Back up the server online. Start with a daily PostgreSQL base backup, continuous off-host transaction log archiving and incremental copying of immutable artifacts. Validate a complete recovery point at least every 30 minutes.

Use a supported PostgreSQL backup tool. The [PostgreSQL recovery procedure](https://www.postgresql.org/docs/current/continuous-archiving.html) requires the base backup and its log chain. Detect missing logs, measure copy lag and monitor local log growth. Increase backup frequency or capacity if targets are missed.

A recent log archive alone does not establish coverage. Use the complete point in decision 278 to evaluate the [backup failure policy](0125-operational-readiness.md#303--loss-of-backup-coverage).

## 278 — Complete recovery sets

Certify a complete recovery set. Record the database recovery position, installation identity, service and schema versions, configuration, artifact inventory and checksums, encryption key references and required secrets to reconnect.

Pin artifacts during capture. Verify all referenced files at the selected database point are recoverable, including in-flight handoffs. Publish the manifest last. If a component is missing, retain the previous complete point and alert the operator.

## 279 — Off-host retention

Keep encrypted copies off the primary host. Start with seven days of fine-grained server recovery points, 14 daily, eight weekly and three monthly copies. Protect at least one independent copy from routine deletion.

Use retention-aware tooling so an older backup keeps its required logs, artifacts and keys. Use an approved destination with separate access. Keep a protected offline or immutable copy where supported, consistent with [CISA recovery guidance](https://www.cisa.gov/sites/default/files/2025-03/StopRansomware-Guide%20508.pdf).

## 280 — Verification and rehearsals

Verify every backup and rehearse actual restores. Check integrity on completion, perform a monthly isolated restore and rehearse a full host replacement quarterly and before relying on a new migration path.

Block real provider writes, schedules and billable calls during drills. Test artifact access, a waiting workflow, ledger reconciliation and recovery time. Report the last successful drill separately from the last backup.

Run verification and simulated recovery checks without model calls. Dispose of the isolated environment after recording the results.
