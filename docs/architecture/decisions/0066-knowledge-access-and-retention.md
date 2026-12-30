# ADR 0066 — Knowledge access, retention and visibility

**Status** — Accepted. Discussion decisions 83–84 apply to the shared Knowledge module and its consumers.

**Later amendments**

- [0134 A05](0134-architecture-audit-resolutions.md#354--authority-and-intervention) · On revocation, block new uses, identify dependent sessions and derived data, stop or isolate affected work and hold its slots until safe.
- [0136](0136-project-scoped-access.md) · Knowledge results stay inside the run's project.

## 83 — Enforce current permissions throughout retrieval

Check the current identity, project, run, resource, revision and permitted action before using graph information. Apply [source permissions](0011-agent-context.md) to traversal, relationships, cached findings, search results, citations, derived summaries and console views. Filter before supplying context to agents or operators. Do not reveal inaccessible names or content indirectly through neighboring nodes or explanations.

Apply revocations immediately. Prevent subsequent use of restricted evidence, including cached copies. Reassess dependent work against remaining authorized evidence. Return a permitted explanation of the gap and hold steps whose prerequisites can no longer be verified.

## 84 — Retain explainable history

Keep permitted [provenance and evidence references](0064-graph-structure-and-evidence.md) with the run. Apply the [retention periods and protected dependencies](0120-storage-retention.md#272--retention-periods) to large snapshots and temporary extracts, including permitted project overrides. Keep allowed audit metadata when content expires, mark it unavailable and reacquire it only with current authorization.

The console should explain why a repository was selected, which revisions and sources were checked, when checks occurred, what remains uncertain and which decisions depend on missing evidence. Apply the same access rules to this history.

## Example and trade-off

1. The Analyzer reads an authorized contract and cites it in a finding. A later policy change revokes access.
2. A subsequent graph query cannot expose the contract through an earlier summary. The Orchestrator requests reassessment and holds only decisions that still need the contract.
3. If the stored extract has expired when access returns, retrieve the authorized revision again or disclose that it cannot be recovered. Shorter retention saves space but can limit reproducibility.
