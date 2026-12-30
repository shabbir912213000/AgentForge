# ADR 0020 — Wait for merge before dependent implementation

**Status** — Accepted. Option A applies across all [repository concurrency strategies](0019-repository-concurrency.md).

## Decision

When ticket B requires a change from ticket A, B waits until AgentForge verifies that A's required change has been merged into the configured target branch. A local commit, successful QA, an open PR or approval alone cannot release B. AgentForge never starts B from A's unmerged feature branch.

The Orchestrator records the prerequisite, repository and target branch and shows the reason for waiting in the console. Temporal preserves the wait without reserving a worker. Independent tickets remain eligible under their repository and capacity rules.

An authorized Git adapter checks the target revision, including after a [squash or rebase merge](0142-revision-identity.md#376--merges-made-outside-agentforge) that changes the commit ID. This works even when a team uses the [minimum workflow](0003-core-delivery-agents.md) and handles publication and merge outside AgentForge. Observing a merge grants no permission to perform one.

## Example — a discount engine and a promotion

```mermaid
flowchart TD
    A[Implementer returns discount engine] --> Hold[Orchestrator keeps promotion ticket waiting]
    Hold --> Check{Git adapter verifies required change on target}
    Check -->|Pending| Wait[Temporal waits without a worker]
    Wait -->|New evidence| Check
    Check -->|Merged| Refresh[Refresh inputs and recheck gates]
    Check -->|Abandoned or superseded| Assess[Reassess the dependency]
    Refresh -->|Eligible and capacity available| B[Implementer starts promotion from current target]
```

1. A introduces the discount engine. B needs its new API. When A finishes implementation, another independent ticket can use the free slot while B waits.
2. A reviewer requests changes to the API. B stays queued while the team revises and merges A.
3. AgentForge verifies the merged change, records the current target revision and [rechecks affected evidence](0007-evidence-and-rework.md). The Orchestrator dispatches B against the updated API once all prerequisites and capacity checks pass.

## Failure behavior and consequences

If the merge cannot be verified, keep B waiting and show the missing evidence. If A is abandoned, superseded or reverted, reassess what B needs. A closed PR alone cannot satisfy a dependency. A required package version must also be available before a consumer can use it.

This avoids repeated changes to B while A is under review. Slow or missing merges can delay dependent tickets even when implementation capacity is available.
