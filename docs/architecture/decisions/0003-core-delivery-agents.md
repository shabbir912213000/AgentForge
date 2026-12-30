# ADR 0003 — Two core delivery agents

**Status** — Accepted. This narrows the scope of [ADR 0001](0001-best-effort-readiness.md) and distinguishes the minimum workflow from the defaults in [ADR 0002](0002-stage-progression.md).

**Later amendments**

- [0134 A15](0134-architecture-audit-resolutions.md#356--delivery-and-ownership) · On a direct path, the Implementer may show that every requirement is already met. The operator confirms or requests reassessment.
- [0143](0143-evidence-thresholds.md) · A ready verdict waits for approval. Direct workflows keep their own setting.

## Decision

**Issue Finder** and **Implementer** are the only core agents in a delivery workflow. A team that already clarifies tickets elsewhere can select those tickets and implement them directly. No AgentForge analysis, external readiness certificate, independent QA report or publication step is required to complete this workflow.

Ticket Readiness, Implementation Analyzer, QA, the Review Agent and any additional specialist agents are optional. The optional [PR Agent](0040-unified-pr-agent.md) handles publication and dependency assessment. Standalone analysis and review workflows can still run independently.

Agents must be able to work from available inputs without depending on the presence of another optional agent. Describe each required input by what it contains and which revision it covers. For example, the Review Agent can review an existing PR even if someone else published it. If a required input is missing, report the gap to AgentForge. The workflow decides how to obtain it.

## Minimum workflow

```mermaid
flowchart LR
    Start[Orchestrator receives discovery trigger] --> Finder[Issue Finder]
    Finder -->|Candidate ticket revision| Check{Orchestrator checks eligibility and selects workflow}
    Check -->|Missing prerequisite| Hold[Show reason in console]
    Hold -->|Resolved| Check
    Check -->|Eligible and capacity available| Implementer[Implementer]
    Implementer -->|Change and unit test evidence| Store[AgentForge artifact storage]
```

1. A third-party agent clarifies a ticket. The team moves it into a qualifying tracker state. The [Orchestrator invokes Issue Finder](0028-centralized-orchestration.md), which returns the ticket revision and why it matched.
2. AgentForge checks that the selection is current, resolves repository mappings and target revisions, and applies permissions, configured approvals and capacity limits. If capacity is full, the ticket waits. If the ticket changes while waiting, recheck selection before dispatch.
3. The Implementer receives the accepted ticket revision and repository context. It works in an isolated checkout, adds and runs unit tests, and returns the exact change, baselines, summary and test evidence.
4. AgentForge retains the result for the operator. The workflow ends without publishing a branch or opening a PR.

## Optional stages and failure behavior

When a workflow includes the Implementation Analyzer as a gate, the Implementer also receives its accepted, current `ReadyForImplementation` result. `NoImplementationRequired` waits for operator confirmation or reassessment. A clarification wait, blocked result, stale analysis or failed attempt cannot silently switch that run to direct implementation. When the Analyzer is omitted, there is no readiness verdict to produce or consume.

Likewise, a workflow can omit independent QA and send the implementation artifact to an authorized PR Agent if its configured prerequisites allow it. The Implementer's unit tests remain part of the handoff. Skipping QA supplies no independent verification. Explicit prerequisites and access controls still apply.

## Consequences

Teams can reuse existing preparation and verification processes without duplicating them. A direct workflow can discover unresolved requirements later, after implementation has begun. The operator can inspect which stages actually ran and what evidence they produced.
