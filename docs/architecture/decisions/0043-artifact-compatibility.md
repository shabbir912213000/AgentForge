# ADR 0043 — Artifact compatibility and selective migration

**Status** — Accepted. Option C preserves original artifacts and chooses reuse, conversion or regeneration for each consumer.

## Decision

Before handing an artifact to a consumer, AgentForge checks whether that consumer can interpret the stored information and has the evidence it requires. Keep three versions distinct.

| Version | What it identifies |
| --- | --- |
| Artifact revision | A particular output in the history of the same logical work. |
| Schema version | The structure and meaning of that artifact type's fields. |
| Producing agent version | The agent and configuration that produced the output. |

An agent upgrade alone does not invalidate earlier results. Converting an artifact leaves the [workflow version](0006-workflow-versioning.md) unchanged. Keep the original content, provenance and acceptance history intact.

## Handoff rules

| Consumer requirement | Action |
| --- | --- |
| All required information is present and understood | Reuse the accepted revision. Missing optional fields can remain absent. |
| A known mapping preserves the meaning of the required information | Convert deterministically, validate the derived artifact and link it to the source revision and conversion rule. |
| A required fact is missing or a field's meaning has changed | Retrieve authorized evidence or ask the appropriate agent to reassess the affected portion. Never invent a value to satisfy the schema. |
| No safe conversion or partial assessment is possible | Regenerate the affected artifact. If required evidence is unavailable, hold the dependent step and show the gap. |

Check [evidence freshness](0007-evidence-and-rework.md) and [current access](0011-agent-context.md) independently of schema compatibility. A conversion preserves source revisions and cannot refresh stale evidence or create an approval. Apply [controlled acceptance](0041-controlled-result-acceptance.md) to new results before use. If regeneration is needed, the Orchestrator coordinates a new operation and preserves unaffected results.

## Example — an older analysis report

1. An Analyzer produces a report naming the affected repositories. A later consumer can read the report and treats the new risk field as optional. AgentForge reuses the original report.
2. Another consumer expects the same repository list under a renamed field. AgentForge uses a known mapping and records the derived artifact separately.
3. A later stage requires an assessment of contract compatibility. The original report contains no such assessment. The Orchestrator requests the missing analysis and waits for an accepted result before advancing that stage.

## Consequences

This avoids repeating useful work after routine schema changes. AgentForge must maintain and test supported conversions and explain why it reused, converted or regenerated an artifact. The [Analyzer contract](0060-analysis-contracts.md) specifies how consumers declare supported versions and required evidence. Apply the [schema versioning and validation rules](0105-contract-validation.md) across agents. Concrete field definitions remain implementation details.
