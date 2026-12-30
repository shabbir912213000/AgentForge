# ADR 0002 — Configurable workflow progression

**Status** — Per-stage progression and the default delivery settings are accepted. Two distinct inactive behaviors are required. The general rule for skipping required stages remains proposed. [Analyzer prerequisite checks](0060-analysis-contracts.md) are accepted.

**Later amendments**

- [0134 A24](0134-architecture-audit-resolutions.md#356--delivery-and-ownership) · The implementation batch cutoff is accepted. Reject a required Analyzer gate that has no producer. Only the PR Agent publishes.

## Decision

The operator chooses a mode for each stage in a workflow. This lets the same QA agent run automatically in one workflow and remain inactive in another. AgentForge evaluates prerequisites, policy, approvals and capacity. Temporal coordinates execution and waits. The console shows the configured mode separately from the outcome of each run.

| Mode | What AgentForge does when the workflow reaches the stage |
| --- | --- |
| Automatic | Start when all prerequisites, permissions and capacity checks pass. |
| Approval required | Wait for operator approval covering the exact action and revision. Recheck the gates before starting. |
| Stop here | Leave the stage inactive and stop this path before it. No later stage on this path starts. |
| Skip | Leave the stage inactive, record `Skipped` and evaluate the next stage against the available inputs. |

An inactive stage consumes no worker slot. An offline worker, a failed attempt or a denied operation never implies `Skip`. A skipped stage supplies no evidence and cannot be recorded as passed. [Dynamic routing](0005-orchestration-policy.md) respects explicit skips and stops. To make a specialist available only on demand, leave it out of the normal sequence and explicitly allow it in the orchestration policy.

### Default delivery workflow

This preset includes optional stages. The [minimum delivery workflow](0003-core-delivery-agents.md) needs only Issue Finder and Implementer. Operators can omit optional stages entirely without creating placeholder results. The [Orchestrator invokes Issue Finder](0028-centralized-orchestration.md) before selecting this workflow.

| Mode | Stages or actions |
| --- | --- |
| Automatic | Implementation Analyzer, QA |
| Approval required | Implementer after analysis, until the [evidence threshold](0143-evidence-thresholds.md#379--starting-implementation-after-analysis) is met. [PR Agent publication actions](0040-unified-pr-agent.md), posting review comments |
| Stop here | Merge, deployment |

Both [Review Agent modes](0012-delegated-review.md) are opt-in under [ADR 0016](0016-rework-limits.md). The first milestone ends at analysis with **Stop here** on the Implementer. Publishing comments is a separate action from drafting findings. Each external action still needs its own authorization.

## Proposed rule for required evidence

The default preset uses independent QA before publication. A workflow can omit QA. If the operator separately requires a QA report for publication, flag a missing or skipped stage that is the only source of that report and prevent activation of the conflicting configuration. At runtime, withhold publication if required evidence is missing, stale or failed. Show the specific reason and next action.

```mermaid
flowchart TD
    Change[Accepted change and unit test evidence] --> Mode{QA mode}
    Mode -->|Stop here| Halt[Stop before QA]
    Mode -->|Skip| Record[Record QA as skipped]
    Record --> Check{Publication requires QA?}
    Check -->|Yes| Block[Block publication and explain missing QA]
    Check -->|No| Gate[Check publication gates for this revision]
    Mode -->|Automatic or approved| QA[Run QA in a fresh workspace]
    QA -->|Accepted pass| Gate
    QA -->|Failed checks| Rework[Bounded rework and fresh verification]
    Gate -->|All gates pass and PR Agent automatic| Publish[Publish authorized revision]
    Gate -->|Unmet gate| Hold[Show unmet prerequisite in console]
```

### Example with an automatic PR Agent

1. The Implementer hands AgentForge revision R7 and its unit test evidence. The workflow has explicitly made QA optional and selected **Skip**.
2. AgentForge records that QA was skipped for R7. The console shows the missing independent verification. The PR Agent receives R7 and the actual test evidence.
3. AgentForge checks the current revision, required inputs and publication authorization. If all gates pass and capacity is available, the PR Agent publishes R7. If QA is now required, publication waits for an accepted QA pass on R7.

Skipping optional QA shortens the workflow and gives up independent verification. A failed QA run cannot be relabeled as skipped to bypass rework. A changed revision needs fresh verification wherever verification is required.
