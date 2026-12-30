# ADR 0023 — Shared capacity reservations

**Status** — Accepted. Option C combines PostgreSQL reservations with Temporal execution and durable waits. [ADR 0099](0099-runtime-monitoring-and-recovery.md) defines deterministic heartbeat checks and the evidence required before replacement.

**Later amendments**

- [0134 A07](0134-architecture-audit-resolutions.md#353--durable-execution-and-module-ownership) · Only one worker may move a reservation generation from reserved to running. Never release an uncertain launch on a timeout alone.
- [0134 A09](0134-architecture-audit-resolutions.md#353--durable-execution-and-module-ownership) · A repository added during work stays read-only until the whole scope passes access, impact and capacity checks. If capacity is short, pause safely, release slots and queue the full set.
- [0139](0139-sandbox-supervisor.md) · The supervisor supplies the evidence that sandbox work stopped.

## Decision

The Orchestrator selects eligible work. AgentForge records which attempt owns capacity in its own PostgreSQL database. Temporal coordinates execution, waiting, retries and recovery. A worker's local concurrency setting cannot enforce a limit shared by multiple workers.

Before execution, a Temporal activity asks AgentForge to acquire a reservation. In a single transaction, check all applicable global, stage, workflow and [repository constraints](0019-repository-concurrency.md) and reserve the required capacity. If any constraint prevents dispatch, reserve nothing. Retrying a claim after a lost response must recover its outcome without granting capacity twice. Only the current owner may execute under a reservation.

When capacity is unavailable, Temporal preserves the wait without occupying a worker. When capacity changes, the Orchestrator rechecks eligibility and applies the [implementation priority rules](0021-implementation-priority.md) where applicable. Workers renew reservations with heartbeats during execution. Release capacity when work finishes or a [safe pause](0022-emergency-interruption.md) is confirmed. Clarification and approval waits hold no capacity.

## Example — two workers compete for the last analysis slot

```mermaid
flowchart TD
    Pick[Orchestrator selects eligible work] --> Claim{AgentForge reserves all required capacity in PostgreSQL}
    Claim -->|Unavailable| Wait[Temporal waits without a worker]
    Wait -->|Capacity changes| Pick
    Claim -->|Granted| Run[Owning worker runs and renews reservation]
    Run -->|Finished or safely paused| Release[AgentForge releases capacity]
    Run -->|Heartbeat missing| Check[AgentForge checks the previous execution]
    Check -->|Still active| Run
    Check -->|Stopped or safely isolated| Release
    Release --> Pick
```

1. Two of three analysis slots are occupied. Two workers request the last slot for different tickets. Only one transaction can acquire it. The other ticket waits without holding a global slot.
2. The winning worker stops reporting. AgentForge marks the reservation as suspect and keeps it counted. A missed heartbeat alone cannot authorize a replacement.
3. Once AgentForge confirms that the worker stopped or was isolated from further execution and writes, it releases the reservation. Temporal coordinates [recovery](0018-hybrid-checkpointing.md). A replacement must acquire capacity again. A late attempt cannot release the replacement's reservation or supersede its accepted result.

## Consequences

The console can show ownership, utilization and reasons for waiting across replicas. Reservations add database coordination and recovery work. If ownership cannot be verified, affected capacity stays unavailable until reconciled. Reconcile uncertain external actions before retrying them.
