# ADR 0052 — Configurable PR merge automation

**Status** — Accepted design for a deferred capability. Option C supports four merge modes. Merging is disabled by default.

## Current scope

Keep merge execution outside the delivery milestones until explicitly brought into scope. Do not provision merge permissions or expose an active merge command. Humans merge through the Git provider. When PR monitoring is available, AgentForge can observe outcomes and [verify dependencies](0020-wait-for-merge.md) with read access. The modes below describe future behavior.

## Decision

The operator sets the maximum merge authority per repository. A workflow can restrict that authority further. Only the configured [PR Agent](0040-unified-pr-agent.md) can request a merge through the Access Gateway. Publication, promotion, review approval and thread resolution each remain separate from merge authorization.

| Merge mode | When AgentForge may merge |
| --- | --- |
| Disabled (default) | Never. A human can merge through the Git provider. |
| Approval required | After the operator explicitly approves merging the specified PR revision into its target and all gates pass. |
| Automatic after human review | After the required human reviewers approve the current change and all gates pass. No separate operator approval is added by this mode. |
| Fully automatic | When all applicable gates pass. This mode adds no approval requirement of its own. |

Apply [all effective restrictions](0005-orchestration-policy.md). Disabled at either level prevents an AgentForge merge. If one policy requires operator approval and another requires human review, require both. A more permissive workflow cannot remove a repository requirement. Git provider protections, mandatory reviews and platform restrictions apply even in fully automatic mode.

For related PRs, apply the workflow's [cross-repository merge strategy](0053-cross-repository-merges.md) alongside these per-PR requirements.

## Responsibilities and failure behavior

1. The Orchestrator supplies current PR and target revisions, verification results, review decisions, blocking discussions and dependency evidence. It coordinates waits without holding worker capacity. If the PR Agent is absent or inactive, no automated merge occurs.
2. The PR Agent assesses required CI, review and QA results, human approvals, unresolved blocking threads, [target compatibility](0051-target-branch-updates.md) and cross-repository prerequisites. It reports readiness or identifies what is missing. A prior [promotion decision](0039-dependency-aware-pr-promotion.md) cannot establish merge readiness.
3. AgentForge validates the assessment and enforces the effective mode. Before execution, refresh the PR and target state and recheck affected gates, permissions and approvals. If evidence is missing or stale, hold the merge and reassess. An approval for a superseded PR revision cannot authorize the new one.
4. The Access Gateway checks authorization for the exact operation, repository, PR, revision and target. The PR Agent uses the trusted Git adapter to merge through the provider. Record the result in the [External Operation Ledger](0042-external-operation-ledger.md) and reconcile uncertain outcomes before retrying. Confirm the change reached the target before [releasing dependent work](0020-wait-for-merge.md).

## Example — a workflow requests more authority than the repository allows

1. The Bug workflow requests fully automatic merging. The API repository requires operator approval. The PR Agent reports R7 ready and the Orchestrator waits for approval.
2. The operator approves R7, but a contributor pushes R8 before execution. AgentForge holds the merge and requests fresh assessment and approval for R8.
3. Once the checks and approval cover R8, the PR Agent can merge it and report the provider's result. Deployment still requires its own authorization.

## Consequences

Teams can delegate merging gradually while retaining repository controls. The console should show the effective requirements and their sources so the operator can see why a workflow is waiting.
