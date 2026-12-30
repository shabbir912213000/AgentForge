# ADR 0028 — Centralized orchestration and project discovery schedules

**Status** — Accepted. One logical Orchestrator controls discovery, assessment, workflow selection and execution. A project can have multiple independently configurable discovery schedules.

**Later amendments**

- [0134 A06](0134-architecture-audit-resolutions.md#355--discovery-evidence-and-clarification) · Separate filters that apply only at entry from conditions that must keep holding. Assignment and open status keep holding by default. Absence from a query proves nothing.
- [0144](0144-first-milestone-scope.md) · M1 starts discovery manually. Schedules follow in F1.

## Decision

The Orchestrator receives manual requests and scheduled triggers. Temporal delivers scheduled triggers and preserves execution and waits. The Orchestrator invokes Issue Finder with the relevant criteria and receives candidate revisions and exclusion reasons. Issue Finder never starts itself or dispatches another agent.

| Configuration | Responsibility |
| --- | --- |
| Project | Define discovery schedules, allowed agents and assessments before workflow selection, eligible workflows and project restrictions. |
| Discovery schedule | Independently enable or pause it and configure its timing, tracker connection, filters and purpose. Several schedules can use the same Finder. |
| Selected workflow | Define the versioned stages, permitted [routing decisions](0004-workflow-orchestration.md), limits, approvals and completion conditions. Project restrictions continue to apply. |

The Orchestrator uses deterministic checks for filters, duplicate detection and eligibility. When classification requires judgment, it can request an assessment from a permitted specialist. Only authorized activities perform external reads or model calls. The Orchestrator applies the resulting evidence to the configured selection rules.

## Discovery and execution

```mermaid
flowchart TD
    Schedule[Temporal schedule] --> Start[Orchestrator loads project criteria]
    Manual[Manual discovery] --> Start
    Start -->|Authorized query| Finder[Issue Finder]
    Finder -->|Candidates and reasons| Check[Orchestrator checks current state per ticket]
    Check -->|Excluded or unchanged| Record[Record reason without duplicating work]
    Check -->|Changed active ticket| Reassess[Reassess the existing run]
    Check -->|New eligible ticket| Assess{Assessment configured?}
    Assess -->|Yes| Specialist[Invoke permitted assessment agents]
    Specialist -->|Evidence| Decide[Orchestrator evaluates results]
    Assess -->|No| Decide
    Decide -->|Readiness only| Report[Return report to operator]
    Decide -->|Delivery| Select[Orchestrator selects an eligible workflow]
    Select --> Run[Orchestrator coordinates that ticket independently]
    Run -->|Permitted next stage| Agent[Invoke agent or operation]
    Agent -->|Result| Run
    Run --> End[Wait or complete]
```

Use [Ticket Readiness for backlog refinement before ticket assignment](0101-discovery-and-assessment-contracts.md). It is disabled by default for ordinary delivery workflows. After assignment, the Orchestrator can reuse current authorized findings when selecting a workflow. The optional Implementation Analyzer prepares assigned tickets for implementation. A backlog report cannot satisfy its gate.

An incoming schedule identifies candidates. [Workflow priority and exclusivity](0026-workflow-exclusivity.md) determine delivery ownership. Apply [rediscovery exclusions](0025-rediscovery-after-cancellation.md) per ticket and workflow. If a later scan finds a material change, reassess the [affected evidence](0007-evidence-and-rework.md) and apply the [takeover policy](0027-workflow-takeover.md) when appropriate.

## Example — overlapping schedules

1. At 09:00 a project's two-minute incident scan and thirty-minute assigned-ticket scan both match a critical defect. The Orchestrator records both matches and starts one Emergency delivery run. A second ticket starts an independent Bug run.
2. The Bug run waits for clarification without holding a worker. At 09:02 the next incident scan proceeds. Finding the same unchanged defect creates no second delivery run.
3. The operator pauses the incident schedule. The assigned-ticket schedule and active runs continue. A separate backlog scan can still request a readiness report without starting delivery.

## Failure behavior and consequences

Keep discovery executions independent of ticket lifetimes. A failed query remains visible as a failure and follows bounded retry rules. An empty successful query ends that scan. A wait or failed assessment for one ticket cannot block unrelated tickets or future discovery. Enforce [shared capacity](0023-capacity-reservations.md) across executions.

Centralized control makes scheduling and decisions visible in one place. Independent schedules increase the chance of duplicate matches, so deduplication must work across schedules, manual requests and retries. Start with manual and scheduled discovery. Future event triggers can enter through the same Orchestrator.
