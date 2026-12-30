# ADR 0031 — One Implementer per ticket

**Status** — Accepted for the initial architecture. This revision replaces the earlier plan to distribute one ticket among multiple Implementers.

**Later amendments**

- [0134 A09](0134-architecture-audit-resolutions.md#353--durable-execution-and-module-ownership) · A repository added during work stays read-only until the whole scope passes access, impact and capacity checks. If capacity is short, pause safely, release slots and queue the full set.

## Decision

The Orchestrator assigns one logical Implementer to each ticket that reaches implementation. That Implementer owns the change across all affected repositories and works through a single plan in dependency order. At most one delivery implementation attempt may be active for the ticket, including during recovery and rework. [Parallel engine comparisons](0095-engine-comparisons.md) can produce isolated evaluation changes for the same inputs without acquiring delivery ownership or contributing edits to the delivery workspace.

Different tickets can proceed concurrently under [repository concurrency rules](0019-repository-concurrency.md) and [shared capacity limits](0023-capacity-reservations.md). A workflow can limit how many tickets are being implemented at once. A ticket waiting for clarification or approval releases worker capacity.

## Handoff

1. The Orchestrator provides the current ticket revision, relevant evidence, authorized repository baselines and any required analysis. The Implementer records the planned steps, dependencies, decisions and verification needed.
2. The Implementer uses an isolated checkout and a separate local feature branch for each affected repository. It starts a [fresh session for each implementation phase](0033-implementation-phase-sessions.md) and saves [checkpoints](0018-hybrid-checkpointing.md) for recovery within a phase.
3. The Implementer runs unit tests and applicable cross-repository checks. It returns exact commits, dependency versions, test results and verification gaps. AgentForge rechecks affected gates before advancing. [Review and QA](0015-sequential-verification.md) remain optional and independent.

## Example

1. A Bug ticket affects a shared contract, an API and a dashboard. One Implementer updates the contract, adapts the API and then updates the dashboard. An unrelated ticket can use another available slot.
2. If work stops after the API change, the Orchestrator checks the saved revisions and permissions before resuming. The next session validates completed work and continues with the dashboard.
3. The Implementer supplies the three revisions and verification evidence together. If the dashboard could not be tested against the updated API, the handoff identifies that gap. Required verification remains outstanding.

## Consequences

One owner avoids coordinating multiple sets of edits to the same ticket. Large tickets may take longer or require several sessions. Track implementation time, context limits, recovery cost and rework before reconsidering parallel implementation within a ticket.
