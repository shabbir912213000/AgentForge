# ADR 0128 — Application persistence and orchestration

**Status** — Accepted. Discussion decisions 317–322.

**Later amendments**

- [0134 A01](0134-architecture-audit-resolutions.md#353--durable-execution-and-module-ownership) · Use one stable workflow ID per run. Scope command keys to the installation, actor and operation. A delivery acknowledgement does not close a command. Reconcile it until applied, rejected or superseded.
- [0134 A08](0134-architecture-audit-resolutions.md#353--durable-execution-and-module-ownership) · Start a fresh history for a long-running workflow at a tested size, carrying references, deadlines and duplicate protection. Record unchanged observations outside it.
- [0134 A35](0134-architecture-audit-resolutions.md#353--durable-execution-and-module-ownership) · Projects owns mappings, Knowledge owns derived claims, Runs coordinates acceptance and Access owns grants. Test these boundaries.

AgentForge owns business decisions and accepted evidence. Temporal coordinates execution and waits. Keep each handoff recoverable if either system becomes unavailable after the other has recorded progress.

## 317 — Schema ownership

Use one application `DbContext` and migration history initially, with module-owned tables grouped by PostgreSQL schema. Keep Temporal's databases and migrations separate.

One transaction can cover acceptance, progression and any dispatch intent. Module boundaries prohibit unrelated writes. Use explicit read projections for cross-module reporting. Test against PostgreSQL.

## 318 — Operational state and payloads

Use relational state for decisions and JSON for versioned payloads. Index stable identifiers, scope, current state, revisions and timestamps. Store large artifacts behind the [storage abstraction](0120-storage-retention.md).

Keep verdicts and permissions directly queryable. Preserve validated original outputs and source revisions. Reject missing required artifacts. Avoid building a general event-sourcing system.

## 319 — Concurrency

Enforce concurrency in PostgreSQL. Use stable request and operation IDs, unique constraints, expected revisions and atomic reservations across workers.

Two workers racing for one slot yield one owner. A duplicate command returns the original receipt. A stale response cannot replace a newer accepted result. Never keep a database transaction open during external I/O or an approval wait.

## 320 — Reliable handoffs

Commit state and pending handoffs together. Deliver API commands to Temporal through the [transactional outbox](0104-reliable-handoffs.md) with stable message IDs and deduplicate at receipt. Inside a workflow, return the committed decision from a [repeatable activity](0141-activity-retries.md#375--what-the-outbox-carries).

Crash after committing the decision and again after sending it. Recovery completes the same handoff once from the business perspective. Keep the External Operation Ledger separate for future provider writes.

## 321 — Workflow lifetimes

Use a short discovery workflow and independent ticket workflows. The Orchestrator chooses routes. Temporal owns durable sequencing, timers and waits. Activities perform reads, persistence, model calls and commands.

Pass references and small metadata through workflow history. One stalled ticket cannot stop a new scan. Route responses to the correct run, reject stale signals and test replay before changing workflow code.

## 322 — Migrations

Run migrations explicitly with a single owner. Generate and review schema changes alongside each slice. Exercise empty installation, upgrade of a populated database and recovery of a waiting workflow.

No worker independently mutates schemas at startup. Report incompatibility before serving traffic. Prefer additive upgrades and preserve a recoverable prior state under [ADR 0124](0124-platform-upgrades.md).
