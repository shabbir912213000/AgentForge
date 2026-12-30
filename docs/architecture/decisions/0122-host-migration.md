# ADR 0122 — Moving an installation between hosts

**Status** — Accepted. Discussion decisions 281–286.

**Later amendments**

- [0134 A30](0134-architecture-audit-resolutions.md#360--recovery-and-artifact-integrity) · Prove the original host is isolated before the final reconciliation, then repeat provider scans. Otherwise stay in inspection mode.

A planned transfer moves one logical installation with its [workflow state and pending operations](0018-hybrid-checkpointing.md). Accept a maintenance window to preserve recorded work and prevent simultaneous operation. Use [disaster recovery](0123-disaster-recovery.md) when the source state is unavailable.

## 281 — Transfer modes

Support three paths. Fresh install, import selected configuration as inactive drafts, or transfer the complete installation. Default to full transfer when the operator chooses Move installation.

Explain which path carries tickets, histories, pending work, budgets and approvals. Configuration import follows [portable definitions](0111-agent-version-lifecycle.md) and creates no live bindings or grants.

## 282 — Destination rehearsal

Rehearse on the destination first. Check compatibility, available space, transfer time, data policy, connector availability, runner capabilities and host mappings. Restore a recent set in isolation.

Match software versions for the actual move. Avoid combining a migration with an upgrade. Explicitly flag Windows-only tasks that would need a compatible worker.

## 283 — Maintenance window

Schedule a short maintenance window. Pause discovery, admission, automated promotions, outbound actions and configuration edits. Drain or checkpoint active assignments and record outstanding effects.

A [dispatch pause](0115-live-operations.md#241--pause-dispatch) alone leaves active work running. Stop remaining writers, including Temporal services, before a portable export. Capture cursors and buffer incoming events outside the frozen stores or recover them by rescanning.

## 284 — Final transfer

Transfer a final coordinated package. Export all required databases while writes are stopped, copy the matching artifact set and include the non-secret installation configuration and manifest.

Pre-copy large immutable files to shorten downtime. Use [portable PostgreSQL dumps](https://www.postgresql.org/docs/current/backup-dump.html) with roles and ownership recreated separately. Independently timed live database dumps can describe different moments. Do not copy running database volumes between hosts.

## 285 — Single active host

Enforce one active host. Disable source autostart, schedules and outbound access. Independently verify the old host cannot resume writes, using host or network isolation or revoked source credentials. Then authorize a new activation generation.

A copied database cannot arbitrate between two independent hosts. Require positive isolation before live activation. If isolation is uncertain, keep the destination in inspection mode. Backups and rehearsal copies always start inert.

## 286 — Cutover and rollback

Use a reversible cutover with a clear boundary. Compare run counts, pending waits, versions, schedules, financial holds, artifacts and ledger entries. Rebind secrets and paths. Require explicit activation after validation.

Before the destination accepts new work or makes changes, isolate it and reactivate the unchanged source if needed. After new effects or changes, transfer the latest state back or repair forward. Never restart the old snapshot blindly.

## Example — transfer a live installation

```mermaid
sequenceDiagram
    participant O as Operator
    participant L as Laptop
    participant B as Protected storage
    participant S as Linux server
    O->>S: Rehearse restore with dispatch and external effects blocked
    O->>L: Start maintenance and stop new work
    L->>L: Drain, checkpoint, reconcile and freeze writers
    L->>B: Export databases, artifacts, configuration and manifest
    B->>S: Restore into an inactive installation
    S-->>O: Report consistency, differences and missing prerequisites
    O->>L: Prevent restart and isolate source access
    alt Validation and source isolation confirmed
        O->>S: Authorize cutover
        S->>S: Recheck authority, timeouts, provider state and capacity
        S-->>O: Report resumed runs, held operations and catch-up scans
    else Verification failed
        S-->>O: Keep destination inactive and report the blocker
    end
```

A ticket awaiting clarification keeps its question and original clock. An interrupted Implementer restores a verified checkpoint in a fresh sandbox. A PR with an uncertain publication result stays on hold until the provider confirms the outcome. A missing Windows toolchain holds only the affected assignment. None of these requires copying a live runner session.
