# ADR 0053 — Coordinating merges across repositories

**Status** — Accepted. Option C is the default per workflow. AgentForge never automatically rolls back a successful merge.

**Later amendments**

- [0134 A23](0134-architecture-audit-resolutions.md#356--delivery-and-ownership) · Find release prerequisites that block their own publication during planning. Use a local candidate only where the check allows it. Otherwise propose a split.

While [merge execution is deferred](0052-pr-merge-automation.md#current-scope), the sequence is advisory. Track confirmed human merges and remaining dependencies without issuing merge requests.

## Decision

For related PRs in one delivery run, the operator chooses how the [PR Agent](0040-unified-pr-agent.md) coordinates merges. Each PR retains its own [repository restrictions, merge mode and approvals](0052-pr-merge-automation.md). The workflow's [draft promotion strategy](0039-dependency-aware-pr-promotion.md) does not determine merge order.

| Workflow strategy | When a PR can proceed |
| --- | --- |
| A — All-or-nothing readiness | Wait until all PRs are ready to begin the planned sequence. Stop the sequence on failure. Separate repositories cannot guarantee an atomic merge. |
| B — Independent | Proceed as each PR becomes eligible, subject to its mandatory prerequisites. |
| C — Dependency-aware (default) | Assess dependencies and intermediate states. Merge in dependency order and continue eligible independent work when another path is blocked. |

## Responsibilities and handoff

1. The Orchestrator supplies the PR Agent with the group, current revisions, target branches, gates, contract versions and evidence of dependencies. The PR Agent returns the proposed order, independent paths, holds and the evidence needed to release each hold.
2. Before starting, the PR Agent checks whether each intermediate state is safe if the sequence stops there. For example, removing a library interface before its consumers migrate would break them. Hold the affected sequence and report the incompatibility before merging. The Orchestrator can route authorized corrective work to the Implementer or escalate unresolved issues to the operator.
3. Before each merge, recheck the current evidence and authority. The PR Agent performs authorized operations through the Access Gateway. For a manual merge, wait for the Git adapter to confirm the outcome. Never infer success from approval or a submitted request.
4. Confirm that each required change reached its target before releasing dependents. The Orchestrator supplies updated evidence to the PR Agent for reassessment. Waits release worker capacity. Resume automatically when prerequisites, current checks and permissions allow.

## Partial delivery and recovery

Show **Partially merged** when at least one required PR has a confirmed merge and others remain unmerged or unconfirmed. Show each PR's outcome, blocker and next action. Preserve successful merges under every strategy. Never issue an automatic revert to compensate for a later failure.

If a merge outcome is uncertain, [reconcile it](0042-external-operation-ledger.md) before retrying or releasing dependents. Under the default strategy, hold only affected paths, investigate the failure and continue independent eligible merges. The Orchestrator delegates code corrections to the Implementer. A changed revision needs fresh verification and applicable approvals. Escalate unresolved failures to the operator.

The delivery status is separate from the [monitoring lifecycle](0047-monitoring-lifecycle.md). Closing a remaining PR without merging can end monitoring while the delivery stays **Partially merged**. A closure cannot satisfy a merge dependency.

## Example — a library, an API, a portal and a reporting service

```mermaid
flowchart LR
    L[Library merged] --> A[API merge failed]
    A --> P[Portal waiting for API]
    R[Independent reporting service] --> E[Merge if eligible]
```

1. The PR Agent confirms that the library update remains compatible with existing consumers. The library merges, but the API merge fails. The console shows **Partially merged**.
2. The portal waits for the API. The PR Agent can merge the independent reporting change. The library stays merged.
3. After the API issue is corrected and its gates pass, the PR Agent resumes the sequence. Once the Git adapter confirms the API merge, the PR Agent reassesses the portal and proceeds if authorized.

## Consequences

Independent changes can progress during recovery. The PR Agent needs current dependency evidence, and teams may need a compatibility change before any safe merge order exists.
