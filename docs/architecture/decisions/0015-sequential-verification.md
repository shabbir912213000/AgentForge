# ADR 0015 — Implementation review before QA

**Status** — Accepted

## Decision

When a workflow enables both implementation review and QA, run them sequentially for each change. The Orchestrator waits for the Review Agent to finish and for the configured review requirements to be satisfied before dispatching QA on that exact revision. Reserve no QA slot while waiting. Unrelated tickets can proceed concurrently.

```mermaid
flowchart LR
    I[Implementer] -->|Revision and unit test evidence| R[Implementation review]
    R -->|Review requirements satisfied| Q[QA in a fresh workspace]
    R -->|Correction agreed| I
    Q -->|Correction agreed| I
    Q -->|Accepted pass| G[Check publication gates if configured]
```

Both stages remain optional. The [stage modes](0002-stage-progression.md) govern omitted, skipped and stopped work. [PR review](0012-delegated-review.md) examines the actual published PR and stays separate from this sequence.

## Example

1. The Implementer submits R7. The Review Agent identifies a defect. QA waits while the Implementer [assesses the finding](0013-finding-assessment.md). Persistent disagreements go to the [operator](0014-human-arbitration.md).
2. The Implementer fixes the defect in R8. The Review Agent reviews R8. Once the review requirements are satisfied, QA tests R8 in a fresh workspace.
3. If QA leads to a further code change, R9 returns to implementation review before fresh QA. Prior results remain in history. The Orchestrator enforces the [per-ticket rework limits](0016-rework-limits.md) throughout.

## Consequences

This saves QA capacity when review uncovers a change that would invalidate the tests. A clean revision takes longer to verify because QA waits for review to finish.
