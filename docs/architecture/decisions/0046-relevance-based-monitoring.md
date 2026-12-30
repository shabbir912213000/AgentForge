# ADR 0046 — Relevance-based monitoring

**Status** — Accepted. Option C monitors the ticket and sources that can affect its work. [ADR 0047](0047-monitoring-lifecycle.md) defines when monitoring ends.

**Later amendments**

- [0134 A02](0134-architecture-audit-resolutions.md#354--authority-and-intervention) · Run this background read under its own registered identity with explicit grants. It never inherits operator access.
- [0145 D387](0145-pilot-delivery.md#387--monitoring-cadence) · Start with a configurable five-minute target per connection. Recheck material facts at gates independently.

## Decision

For every active or waiting ticket, monitor its description, acceptance criteria, comments and attachment changes. Track linked sources when evidence connects them to a requirement, implementation decision, dependency, verification step or approval. A link alone is insufficient to start monitoring every source reachable through it.

| Source | What establishes relevance |
| --- | --- |
| Parent, subtask or linked issue | Inherited requirements, a blocking dependency or a decision affecting the work |
| Document or specification | Requirements or contract details used by the ticket |
| Repository or shared dependency | A relevant revision, interface or version used by the change |
| Related PR | A change, check or review discussion affecting the implementation or its delivery |
| Indirect relationship | Evidence that a change to the source could affect this ticket, regardless of link depth |

## Responsibilities and handoff

1. Agents report newly discovered relationships in their [structured results](0044-structured-agent-outputs.md). The operator can also add a source manually. The Knowledge module records the ticket, source, reason, identifying agent or operator, supporting evidence, affected work and last observed revision. The console shows why each source is monitored.
2. Provider adapters use authorized events and periodic checks to detect changes independently of the ticket's own revision. Use [selective retrieval](0045-incremental-discovery.md) to refresh affected evidence. Adding a relationship grants no new [access rights](0011-agent-context.md).
3. The Orchestrator uses the recorded relationships to identify affected work and delegates questions of meaning to an authorized agent. Apply [impact-based re-evaluation](0007-evidence-and-rework.md) before interrupting work or requesting corrections. A change notification alone creates no rework.
4. If a source becomes inaccessible, report the gap and preserve its last known revision. Hold only the steps that require current evidence from that source. A waiting ticket can retain monitoring without reserving an implementation slot.

## Example — an unchanged ticket and a revised contract

1. The Implementer finds that the export API uses a date format defined in a specification linked from the parent issue. The Knowledge module records the specification and the affected API and dashboard work. Other tickets under the parent remain outside the monitored set unless relevant.
2. While the ticket waits for clarification, the adapter detects an edit to the specification. The ticket itself has not changed.
3. The Orchestrator requests an assessment. An editorial correction leaves the plan intact. A newly required date format triggers reassessment of the affected code and tests. The original clarification wait remains until its own condition is met.

## Consequences

Selective monitoring reduces unrelated reads and repeated assessments. A missed dependency can leave work based on stale evidence. Operators can inspect the recorded relationships and add missing sources as the work evolves.
