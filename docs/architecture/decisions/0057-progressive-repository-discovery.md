# ADR 0057 — Lightweight initial discovery and progressive enrichment

**Status** — Accepted. Option C starts with a background scan and adds deeper knowledge as tickets require it.

**Later amendments**

- [0134 A02](0134-architecture-audit-resolutions.md#354--authority-and-intervention) · Run this background read under its own registered identity with explicit grants. It never inherits operator access.

## Decision

When a project is connected, the Orchestrator schedules a read-only scan of its configured repositories. The Knowledge module uses deterministic scanners for structural information. Agents investigate questions that require judgment during normal ticket work.

| When | What AgentForge collects |
| --- | --- |
| Initial background scan | Repository names and descriptions, branch metadata and configured targets, languages, frameworks, project and package manifests, and explicitly declared dependencies. |
| On demand | API contracts and consumers, business rules, implementation patterns and implicit relationships across repositories. |

The scan supplies starting evidence for [repository selection](0056-hybrid-repository-discovery.md). A declared dependency alone does not establish that a particular ticket requires changes in either repository.

## Responsibilities and failure behavior

1. Authorized adapters read repository metadata and relevant project files through the Access Gateway. The Knowledge module stores verified relationships, source references and revisions in PostgreSQL. Preserve provenance so later work can [refresh evidence selectively](0045-incremental-discovery.md).
2. The Orchestrator can start a ticket as soon as its own prerequisites are satisfied, even while other repositories are still being scanned. If coverage is incomplete, the assigned agent can [retrieve authorized evidence](0011-agent-context.md) directly.
3. The Implementation Analyzer, or the Implementer on a direct path, investigates the relevant code and reports discoveries with evidence. The Knowledge module automatically adds verified relationships to the graph and associates relevant sources with [ongoing monitoring](0046-relevance-based-monitoring.md).
4. If a scan fails or access is denied, record which evidence is missing. An incomplete scan cannot establish that a dependency is absent. Hold only work that requires unavailable evidence. Recheck affected decisions when the evidence becomes available.

## Example — the first ticket arrives during onboarding

1. The operator connects a project with 40 repositories. The scanner reads the portal manifest and identifies a declared client package.
2. An export ticket arrives before the remaining scans finish. The Orchestrator supplies the portal mapping and available evidence to the Analyzer.
3. The Analyzer follows the client's API calls, verifies which service supplies the export and cites the source revisions. The Knowledge module records the relationship for later tickets. The first milestone ends with the analysis in the console.

## Consequences

Teams can start analysis without paying for a full code investigation across every repository. Early tickets may need extra reads. The graph grows with actual use, so agents must account for gaps in coverage.
