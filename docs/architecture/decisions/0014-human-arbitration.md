# ADR 0014 — Human arbitration of unresolved findings

**Status** — Accepted

## Decision

The operator resolves disagreements that remain after the Implementer and the specialist have exchanged evidence. This applies regardless of severity. The Orchestrator routes the exchange and enforces workflow gates. The operator owns the final judgment.

## Handoff

1. The Implementer [challenges a finding](0013-finding-assessment.md) with evidence for the reviewed revision.
2. The Orchestrator gives the originating Review Agent or QA agent one opportunity to reassess. It can withdraw the finding or explain why it still applies. A withdrawal and its rationale remain in the record.
3. If the disagreement persists, the operator inbox shows the finding, revision, both assessments, supporting evidence and affected gates. Temporal preserves the wait across restarts. Waiting releases worker capacity. Independent work can continue.
4. The operator decides whether the finding requires correction and records the rationale. AgentForge preserves the decision with the finding and revision. The Orchestrator routes any required rework and rechecks applicable gates before progression.

An unresolved finding cannot satisfy a required check. An operator decision does not turn a failed test into a pass, authorize publication or automatically apply to a later revision. Changed work needs fresh verification.

## Consequences

One reassessment lets the specialist correct a misunderstanding without involving the operator. Persistent disagreements can delay affected work until the operator responds. Automated arbitration is deferred.
