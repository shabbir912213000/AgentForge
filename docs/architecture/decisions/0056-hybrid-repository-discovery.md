# ADR 0056 — Hybrid repository discovery

**Status** — Accepted. Option C combines configured mappings, the project knowledge graph and investigation by an authorized agent.

**Later amendments**

- [0134 A09](0134-architecture-audit-resolutions.md#353--durable-execution-and-module-ownership) · A repository added during work stays read-only until the whole scope passes access, impact and capacity checks. If capacity is short, pause safely, release slots and queue the full set.

## Decision

The operator configures a project catalog and initial repository mappings. For each ticket, the Orchestrator supplies candidate repositories, relevant known relationships, target revisions and constraints. The Implementation Analyzer investigates the candidates. In a [direct implementation workflow](0003-core-delivery-agents.md), the Implementer performs that investigation using the same inputs.

Agents can follow evidence to additional repositories within their [current permissions](0011-agent-context.md). Operators can manually include or exclude repositories. Record the reason for each inclusion, exclusion and override. Discovery and classification grant no read or write permission.

Use [repository identity and target rules](0063-repository-scope-and-targets.md) to resolve the scope and baseline of each investigation.

## Classify repositories for the current ticket

Return a [structured assessment](0044-structured-agent-outputs.md) for each investigated repository with its classification, reason, evidence references and source revisions. The classification describes the work this ticket requires. A later ticket can assign a different role to the same repository.

| Classification | What the ticket requires |
| --- | --- |
| Implementation required | Change code and verify the resulting revision. |
| Verification required | Check compatibility or regressions without a planned code change. |
| Reference only | Consult existing behavior or contracts to understand the work. |
| Unrelated | Record why the investigation excluded this repository from further work. |

If access or a mapping is missing, disclose the evidence gap. An unreadable repository cannot be classified as unrelated on that basis. Hold affected work when a required prerequisite is unavailable. A classification never enables a disabled stage. The first milestone ends at analysis.

## Reuse verified discoveries

The Knowledge module automatically adds [relationships verified against source evidence](0064-graph-structure-and-evidence.md) to the project knowledge graph. This creates no operator task or approval wait. Preserve the evidence, revisions, originating run and agent so future assessments can check freshness and [monitor relevant changes](0046-relevance-based-monitoring.md). Keep reusable relationships separate from the current ticket's classifications.

## Example — adding a column to an export

1. A mapping points to the export service. The Analyzer finds that the service reads a customer contract and that the portal imports its output.
2. The Analyzer marks the export service **Implementation required**, the portal **Verification required** and the contract repository **Reference only**. It records a similarly named report generator as **Unrelated** after checking that it uses a different data source.
3. The Knowledge module records the verified relationship between the portal and the export service. A future ticket can start with that relationship and assess the portal's role afresh.

## Consequences

Operators can start with a small set of mappings. Reusing verified relationships reduces repeated searches, but stale relationships can misdirect later investigations. Preserving the source revisions makes reassessment possible.
