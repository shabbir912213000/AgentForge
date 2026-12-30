# ADR 0058 — Revision-aware knowledge across branches

**Status** — Accepted. Option C uses a shared knowledge graph with revision-specific evidence. Agents can discover relevant work in progress on other branches within their permissions.

## Decision

Share stable catalog information such as repository identity and description. Reuse business context only where it applies. Tie dependencies, API contracts and any branch-dependent implementation or deployment constraints to the source revisions that support them. A branch name identifies where to look. It can move, so record the actual revision examined.

Follow [knowledge refresh and investigation rules](0065-knowledge-freshness.md) to select relevant work in progress and [current access and retention rules](0066-knowledge-access-and-retention.md) when reusing evidence.

## Responsibilities and handoff

1. The Orchestrator resolves the configured target and current baseline for each repository in scope. The Knowledge module supplies applicable evidence from the [shared project graph](0056-hybrid-repository-discovery.md) alongside any relevant work in progress, clearly identifying its branch, revision and source.
2. The Analyzer, or the Implementer on a direct path, may follow authorized references to other branches. Apply [the same access checks](0011-agent-context.md) to stored relationships and live reads. Verify that a finding applies to the ticket's baseline before relying on it. A feature branch can explain planned work without establishing current target behavior.
3. If a ticket requires another ticket's unmerged work, the Orchestrator preserves the [dependency wait](0020-wait-for-merge.md). If the target cannot be verified, report the evidence gap. Never substitute another branch's findings to clear a gate.
4. When an authorized adapter reports that the target has changed, automatically refresh affected relationships against the actual target and [reassess dependent evidence](0007-evidence-and-rework.md). Preserve previous findings with their original revisions for audit. Other branches keep their own evidence.

## Example — a fix for a maintained release

1. The portal uses contract v2 on its main branch and v1 on a maintained release. A feature branch introduces v3.
2. The Analyzer investigating a release defect receives the release revision. It can discover the v3 work but checks the defect against v1 and cites the release evidence.
3. When the main branch adopts v3, AgentForge refreshes the main branch relationship. The release assessment still uses v1 until relevant evidence there changes.

## Consequences

Agents can reuse information across branches without maintaining a separate graph per branch. The Knowledge module must track which revisions support each relationship. Verifying applicability can require extra reads.
