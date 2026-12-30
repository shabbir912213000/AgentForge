# ADR 0050 — External commits on a PR branch

**Status** — Accepted. Option C is the default per repository. The Implementer may resolve straightforward mechanical conflicts automatically.

**Later amendments**

- [0134 A12](0134-architecture-audit-resolutions.md#357--publication-safety) · Before publishing, screen all outgoing commits, files and text against source restrictions and the destination audience. Hold if disclosure scope is unknown.
- [0134 A21](0134-architecture-audit-resolutions.md#357--publication-safety) · An operation approved for an exact revision needs an atomic provider precondition or equivalent. Otherwise leave it manual.

## Decision

When another contributor pushes to the PR's source branch during implementation, preserve their commits and the Implementer's unpublished work. Configure the response per repository. [Target branch updates](0051-target-branch-updates.md) follow a separate policy.

| Policy | Response to external commits |
| --- | --- |
| A — Always pause | Hold affected implementation and ask the operator how to proceed. |
| B — Automatically integrate | Let the Implementer integrate changes and resolve conflicts within its authorized scope. Escalate if it cannot establish a valid result. |
| C — Impact-based integration (default) | Automatically integrate compatible changes and mechanical conflicts. Escalate choices between conflicting intentions. |

## Responsibilities and handoff

1. The Git adapter reports the new source revision. The Orchestrator compares it with the recorded revision, holds publication of stale work and supplies both revisions, the local work and the accepted requirements to the Implementer. Keep independent repository work running.
2. Before integration, [checkpoint unpublished work](0018-hybrid-checkpointing.md). If the branch was deleted or its published history was rewritten, preserve local work and escalate to the operator under every policy. If the remote state cannot be confirmed, wait for current evidence.
3. The Implementer assesses the combined behavior in an isolated checkout. Under the default policy, apply the rules below. Record the revisions, assessment, resolution and resulting evidence. A clean Git merge alone cannot establish compatibility.
4. The Orchestrator rechecks [affected gates and approvals](0007-evidence-and-rework.md). Require fresh verification of the resulting revision and renew any approvals that no longer cover it. Integration alone consumes no additional [rework cycle](0016-rework-limits.md).
5. Only the authorized [PR Agent](0040-unified-pr-agent.md) may publish. Require the remote branch to still point to the assessed revision and the proposed update to preserve its history. If the branch advances again, reject the stale update and repeat assessment. Never overwrite another contributor's commits or force-push automatically.

## Default handling

| Impact | Implementer's response |
| --- | --- |
| Independent changes or compatible edits in the same file | Incorporate both changes and verify the combined revision. |
| External commit already addresses the finding | Verify the fix, link the contributor's revision to the finding and omit any redundant correction. |
| Straightforward mechanical conflict | Resolve locally when both intentions can be preserved without choosing behavior, such as retaining two required imports. |
| Conflicting business rules, architectural intent or uncertain compatibility | Preserve both versions and explain the choice to the operator. Pause affected work until guidance arrives. |
| Change invalidates the solution | Halt the affected implementation and reassess the plan against current inputs. |

The Orchestrator releases worker capacity during a guidance wait and rechecks the branch when work resumes.

## Example — a contributor fixes part of a review batch

1. The Implementer starts from R1 to correct a missing export page and an incorrect date format. A contributor pushes R2 fixing pagination.
2. The Orchestrator supplies R2 to the Implementer. After saving its local work, the Implementer verifies the pagination fix, keeps only its date correction and combines the required imports in the same file.
3. The resulting R3 includes R2. After verification and any required approval, the PR Agent can advance the branch from R2 to R3. The two findings still belong to one Review correction batch.

## Consequences

Contributors can work alongside the Implementer without pausing for every push. Frequent updates can require repeated verification. Uncertain behavioral choices remain visible to the operator.
