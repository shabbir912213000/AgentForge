# ADR 0040 — One PR Agent for assessment and publication

**Status** — Accepted. One optional PR Agent handles assessment and publication.

**Later amendments**

- [0134 A12](0134-architecture-audit-resolutions.md#357--publication-safety) · Before publishing, screen all outgoing commits, files and text against source restrictions and the destination audience. Hold if disclosure scope is unknown.
- [0134 A41](0134-architecture-audit-resolutions.md#357--publication-safety) · Before publishing, establish which CI and deployment effects each branch and event can trigger. Hold publication if they cannot be bounded.

## Decision

Register and configure the **PR Agent** once. It applies the [publication strategy](0037-publication-strategies.md), evaluates [dependencies between related PRs](0039-dependency-aware-pr-promotion.md) and performs the authorized actions. Publishing is a deterministic capability of the same agent.

The Orchestrator supplies the verified revisions and relevant evidence, coordinates waits and routes failures. The PR Agent decides which drafts to promote, hold or investigate. AgentForge validates the decision and the Access Gateway enforces each operation's scope, revision, permissions and approvals. The PR Agent uses trusted Git adapters to push branches, create or update PRs and promote drafts. It records the provider result and returns it to the Orchestrator.

The PR Agent also decides how to [reply to and resolve human review threads](0049-review-thread-resolution.md) using the Implementer's assessment. It assesses merge readiness and performs authorized merges under the separate [merge policy](0052-pr-merge-automation.md). The [Review Agent](0012-delegated-review.md) remains an independent, optional code reviewer. Promotion grants no merge or deployment authority.

## Stage behavior

| Mode | Behavior |
| --- | --- |
| Automatic | Assess dependencies and execute the configured publication and promotion actions when all gates and permissions allow them. |
| Approval required | Prepare the proposed actions and reasons. Wait for authorization covering the exact actions and revisions before writing. Recheck the gates before execution. |
| Skip | Preserve local work, record the skip and evaluate remaining stages against available inputs. Perform no automated publication. |
| Stop here | Preserve local work and halt this workflow path at the PR boundary. No publication or downstream stage starts. |

When the PR Agent is inactive, retain its saved publication and promotion settings without applying them. Omitting the agent also leaves the workflow without automated branch pushes, PR creation, updates or promotion. Saved settings grant no authority. Follow the [stage rules](0002-stage-progression.md) for downstream prerequisites.

An agent failure or missing evidence leaves the affected action pending. The Orchestrator never takes over the assessment or writes. Reconcile uncertain provider outcomes before retrying.

## Example

1. The Orchestrator invokes the PR Agent for two verified repositories. After authorization, the agent pushes both feature branches, opens drafts and returns the PR references.
2. Temporal preserves the wait for CI without occupying a worker. The Orchestrator supplies updated results to the same PR Agent role.
3. The PR Agent identifies a failed check confined to one repository. It holds that draft, promotes the other through its authorized adapter and reports both outcomes. A changed revision requires reassessment before acting.

## Consequences

The operator manages one PR stage. Skipping it cannot leave an independent publication path active. Separate action permissions still let the operator approve branch creation and withhold promotion.
