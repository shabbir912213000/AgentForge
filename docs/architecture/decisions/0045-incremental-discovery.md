# ADR 0045 — Incremental discovery with selective retrieval

**Status** — Accepted. Option C combines lightweight ticket discovery with selective refresh of versioned evidence. [ADR 0046](0046-relevance-based-monitoring.md) defines which linked sources to monitor. Exact provider fields remain open.

**Later amendments**

- [0134 A06](0134-architecture-audit-resolutions.md#355--discovery-evidence-and-clarification) · Separate filters that apply only at entry from conditions that must keep holding. Assignment and open status keep holding by default. Absence from a query proves nothing.
- [0134 A40](0134-architecture-audit-resolutions.md#355--discovery-evidence-and-clarification) · Identify a ticket by tracker instance and immutable ID across connections. Projects keep separate evidence and discovery records.
- [0145 D386](0145-pilot-delivery.md#386--rediscovery-after-a-ready-stop) · After a ready stop, start one linked run on the next eligible scan when a relevant change invalidates the verdict.

## Decision

On each [manual or scheduled scan](0028-centralized-orchestration.md), the Orchestrator invokes Issue Finder with the configured criteria. The Finder returns a [structured result](0044-structured-agent-outputs.md) containing ticket identities, fields needed for selection, available revision information and reasons for selection or exclusion. Routine filtering and revision comparison use deterministic logic.

The Orchestrator checks the candidate against the project's recorded state, existing runs and [workflow-specific exclusions](0025-rediscovery-after-cancellation.md). It requests detailed evidence through authorized adapters only where needed. The Knowledge module stores versioned evidence with its source, revision and retrieval time. Agents and workflows can reuse current evidence within their [own access permissions](0011-agent-context.md).

| Evidence state | Action |
| --- | --- |
| New eligible ticket | Retrieve the relevant ticket details and record their source revisions. |
| Unchanged ticket with current evidence | Reuse the stored information. Repeating a scan cannot launch duplicate work. |
| Changed description, comments or attachments | Refresh the affected fields, discussion entries or attachment metadata. When the adapter cannot isolate the change, refresh the smallest reliable set of affected data. |
| Linked issue, document or repository revision changed | Refresh that source independently and [reassess affected work](0007-evidence-and-rework.md), even if the ticket revision is unchanged. |
| Revision unknown, access denied or retrieval incomplete | Record the gap. Do not mark the missing evidence current. Hold only steps that require it and apply the configured recovery policy. |

The adapter handles provider-specific queries and change detection. If the meaning of a change requires assessment, the Orchestrator delegates it to a permitted agent. A newly retrieved comment alone cannot establish a [requirement change](0008-requirement-comments.md).

## Example — two scans

1. The Orchestrator requests a scan. Issue Finder returns 30 candidates. AgentForge retrieves the relevant details for eligible tickets that lack current evidence.
2. On the next scan, the adapter identifies a new comment on one ticket and a revised description on another. AgentForge refreshes those sources and reuses the other current ticket records.
3. A separate check detects a new revision of a contract referenced by an unchanged ticket. The Orchestrator routes the changed evidence for impact assessment. Unrelated runs continue.

## Consequences

Reusing evidence reduces repeated tracker reads and agent work. AgentForge must maintain source revisions and relationships, and a provider with limited change information may require broader reads. A ticket timestamp alone cannot establish that its dependencies are current.
