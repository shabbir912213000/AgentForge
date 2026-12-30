# ADR 0034 — Implementer-defined phases

**Status** — Accepted. Option B gives the Implementer responsibility for defining the implementation phases for each ticket.

## Decision

Before editing code, the [Implementer responsible for the ticket](0031-single-implementer-per-ticket.md) investigates the requirements, relevant code and dependencies. It uses any available analysis to produce an ordered plan. The Implementer decides how many phases the work needs and where each phase ends. A small change can fit in one phase. A phase can span repositories.

The plan identifies each phase's objective, work, dependencies, expected result and [verification criteria](0035-phase-specific-verification.md). Record it with the ticket revision and repository baselines so later sessions can follow the same plan. Planning can take place at the start of the first phase.

The Orchestrator coordinates the [fresh session for each phase](0033-implementation-phase-sessions.md) and enforces existing permissions, limits and workflow gates. The plan cannot authorize additional access, skip required verification or replace the delivery workflow. If evidence changes, [reassess the affected work](0007-evidence-and-rework.md).

## Example

1. For a validation fix, the Implementer identifies one affected field and its tests. It plans one phase, applies the change and runs the tests in the same session.
2. For an export feature, the Implementer identifies a shared contract, an API and a dashboard. It groups the contract and API changes in the first phase, plans the dashboard update second and reserves a final phase for cross-repository verification.
3. After the first phase, the Orchestrator supplies the next session with the accepted handoff, including the contract revision and remaining objectives. A missing or stale handoff holds advancement until resolved.

## Consequences

The Implementer can keep closely coupled changes together and avoid unnecessary session transitions. Plan quality depends on the initial investigation. Overly broad phases can strain the available context, while overly narrow ones increase handoff costs.
