# ADR 0039 — Dependency-aware PR promotion

**Status** — Accepted. Option C is the default for coordinating related draft PRs. The [unified PR Agent](0040-unified-pr-agent.md) assesses dependencies and decides which drafts can advance. Its promotion settings remain inactive while the agent is inactive.

## Decision

Group the PRs for one delivery run in the console. Show each repository, PR, current revision, required checks, dependencies, decision and reason. Keep the [publication strategy](0037-publication-strategies.md) for each repository. Group membership cannot turn a draft-only PR into one eligible for automatic promotion.

| Workflow setting | How related drafts progress |
| --- | --- |
| All or nothing | Wait until every participating draft satisfies its required checks before starting promotion. |
| Independent | Each draft can advance when its own gates pass. |
| Dependency-aware | The PR Agent determines how a change or failure affects related drafts and which can proceed independently. |

## Responsibilities

| Actor | Responsibility |
| --- | --- |
| Orchestrator | Supply the PR group, change summaries, revision references, dependency evidence and check results to the configured PR Agent. Route its decisions, preserve waits and request reassessment when inputs change. |
| PR Agent | Evaluate relationships, contract compatibility and failure impact. Decide **Promote**, **Hold** or **Needs investigation** for each affected revision. Cite evidence and identify what would release a hold. Execute authorized promotions for the exact revisions and record the outcomes. |
| AgentForge application and Access Gateway | Validate result structure and freshness. Enforce mandatory checks, stage settings, current permissions and approvals. |
| [Review Agent](0012-delegated-review.md) | Independently review code and report findings when enabled. |

The PR Agent's decision determines technical readiness for promotion. It grants no write, merge or deployment authority. The Orchestrator never infers dependency impact or supplies a missing PR Agent decision. A fresh passing CI result on one draft alone cannot establish that a related failure is harmless.

## Example — a portal check fails

1. A single delivery run has drafts for a shared library, an API and two portals. One portal fails CI. The Orchestrator sends the current evidence for all four drafts to the PR Agent.
2. The PR Agent traces the failure to a formatting rule confined to that portal. It holds that draft and decides the other three can proceed. If the evidence instead suggests an incompatible API contract, it holds affected drafts pending investigation.
3. AgentForge checks the decision against the exact revisions and applicable gates. The PR Agent marks only eligible, authorized drafts ready for review. The console shows what advanced and why the other draft is waiting.
4. A changed contract or revision invalidates affected decisions. The Orchestrator requests a fresh assessment before further promotion. A duplicate or stale result cannot trigger a second write.

## Consequences

Independent changes can reach reviewers sooner. Dependency assessment adds cost and requires current evidence from several repositories. An unavailable or failed configured agent cannot silently switch the group to independent promotion. Respect [explicit skips and stops](0002-stage-progression.md) and surface unresolved decisions to the operator.
