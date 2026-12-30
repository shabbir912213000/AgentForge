# ADR 0125 — Host capacity, maintenance and operational readiness

**Status** — Accepted. Discussion decisions 299–304.

Protect ongoing work and recovery capacity on the [single host](0118-installation-lifecycle.md). Apply the [existing capacity checks](0023-capacity-reservations.md) and [zero-token monitoring](0099-runtime-monitoring-and-recovery.md) across all workloads. Thresholds are configurable starting values.

## 299 — Host headroom

Apply host limits alongside existing stage limits. Measure actual capacity and reserve resources for PostgreSQL, Temporal, the API, backup and recovery. Start with 20% CPU and memory headroom beyond measured platform needs.

Use the [accepted sandbox allowances](0098-tools-and-resources.md). Reduce evaluation concurrency first. Queue new work if it cannot fit. Avoid fixed laptop or server hardware requirements until tested.

## 300 — Disk pressure

Monitor each persistent volume. Warn at 75% use, restrict optional writes and trials at 85%, pause new space-intensive work at 90%. Apply earlier limits when projected growth threatens reserved free space.

Include log archives, staging, temporary build files and required restore space. Preserve enough room for shutdown and recording outcomes. Never remove database logs, active checkpoints or required evidence to make room.

When safe progress is impossible, preserve essential state and initiate a controlled shutdown. A build needing 30 GB cannot start if only 20 GB is free, even when the volume is below the percentage thresholds.

## 301 — Maintenance scheduling

Run bounded maintenance in quiet periods. Stagger backups, verification, retention cleanup, database maintenance and upgrades. Lock incompatible jobs and record last success, duration and next due time.

Catch up missed housekeeping once. Defer optional work under load. Escalate a threatened recovery target even during quiet periods. A cleanup job must respect backup pins.

## 302 — Independent monitoring

Make failure visible outside the failing host. Use deterministic health checks and the existing inbox. For unattended servers, support an independent heartbeat monitor with an authorized alert channel.

The same host cannot reliably report its own disappearance. Send minimal status metadata. Alert on missed backups, loss of recovery coverage, full disks, failed drills and certificate expiry. No monitoring model calls.

## 303 — Loss of backup coverage

Escalate when recovery coverage degrades. Warn as soon as the latest complete off-host point exceeds the chosen target. For unattended servers pause new external writes after two missed recovery windows by default.

Continue safe reads, backup repair, monitoring and reconciliation. Show the reason and allow a time-limited, audited operator exception. Automatically clear only this hold once protection is verified. Keep manual pauses intact.

For the [default server target](0121-backup-objectives.md#275--recovery-targets), warn after one hour without a complete off-host point and pause new external writes after two hours. Retry failed backups and report the failure even before these thresholds are reached.

## 304 — Readiness checks

Qualify deployment through recovery scenarios. Require a reproducible installation, successful portable move, restore rehearsal, restart under load, denied access test and interrupted upgrade exercise before declaring a server ready for unattended use.

Start with fictional data and simulated adapters. Qualify real connections separately. Publish the measured recovery times, protected interval, failures and remaining gaps in the local health report.

## Delivery order

1. **Read-only milestone** — Repeatable install, durable volumes, local-only access, startup checks, portable backup, restore of a waiting analysis and visible storage health.
2. **Before server use** — Private authenticated access, protected off-host backups, tested recovery keys, independent alerts, one-host cutover and measured restore times.
3. **Before enabling external writes** — Exercise loss of a ledger entry, provider reconciliation, permission expiry during outages and protection against duplicate activation.
4. **Before upgrades or broader scale** — Rehearse failed migrations and compatible rollback. Revisit redundancy or multi-host failover only if measured outages exceed the agreed targets.

Settle exact tool selection, installation commands and host sizing in implementation trials. Measure and report results before claiming operational readiness.
