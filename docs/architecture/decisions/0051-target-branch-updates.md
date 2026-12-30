# ADR 0051 — Target branch updates during PR delivery

**Status** — Accepted. Option C is the default per repository. AgentForge can test the prospective merge in an isolated workspace while leaving the published PR branch unchanged.

**Later amendments**

- [0134 A22](0134-architecture-audit-resolutions.md#357--publication-safety) · Tie each check to its trusted producer, job, event, tested head or merge tree, target and attempt. Hold ambiguous evidence.
- [0142](0142-revision-identity.md) · Compare tree IDs to reuse evidence after a squash or rebase merge.

## Decision

When the configured target branch advances, the repository policy determines when to retest and when to bring those commits into the PR branch. [External commits to the PR branch itself](0050-external-pr-branch-commits.md) follow a separate policy.

| Policy | Response |
| --- | --- |
| A — Always synchronize | Integrate the latest target into the PR branch and repeat verification on each update. |
| B — Synchronize only when required | Synchronize when a conflict, failed check or repository rule requires it. |
| C — Impact-based synchronization (default) | Assess the cumulative change, test affected behavior and update the published branch only when necessary. |

Repository requirements apply under every policy. A passing temporary test cannot satisfy a requirement to bring the published branch up to date or replace a mandatory provider check.

## Default behavior

| Target change | Response |
| --- | --- |
| Unrelated documentation or functionality | Record why existing evidence still applies. Leave the PR branch unchanged. |
| Shared dependency or relevant API contract | Reassess compatibility and run affected checks against the prospective merge. Keep the published branch unchanged if compatible. |
| Changes to the same business logic | Integrate and reverify both changes. If the intended behavior conflicts, pause affected work and request human guidance. |
| Straightforward mechanical conflict | The Implementer may resolve it automatically when both intentions can be preserved. Verify the resolution before updating the PR. |
| Repository requires an up-to-date PR branch | Synchronize through the authorized publication path and run the required checks. |

## Responsibilities and handoff

1. The Git adapter reports the target revision. The Orchestrator groups advances received during ongoing work and gives the Implementer the PR revision, previous target baseline and latest target revision. Assess the full change since that baseline.
2. The Implementer evaluates impact and, where needed, builds a temporary integration result in an isolated workspace. Record both input revisions, the resulting tree, the assessment and test evidence. Run affected checks, including independent QA when required, against that exact result.
3. Before advancing an affected gate, the Orchestrator refreshes both branch references. If either changed, [reassess affected evidence](0007-evidence-and-rework.md) against the latest revisions. Retain earlier results with their original inputs. If evidence is unavailable, hold the affected gate and follow [verification recovery](0036-verification-recovery.md).
4. When an update is necessary, the Implementer prepares the local change. Recheck verification and revision-specific approvals. Only the authorized [PR Agent](0040-unified-pr-agent.md) may update the feature branch under the [publication policy](0037-publication-strategies.md). Temporary testing never writes to either remote branch or grants merge authority.

Integration and compatibility testing alone consume no [rework cycles](0016-rework-limits.md). Apply the existing correction rules to actual findings, including [CI failures](0038-ci-rework.md).

## Example — a shared library changes

1. The PR branch is at F3. While the Implementer is busy, the target advances from T8 to T9 and then T10. T9 updates a shared library and T10 edits documentation.
2. The Implementer assesses both changes together and tests F3 combined with T10 in a temporary workspace. The library remains compatible.
3. The Orchestrator confirms both revisions are current and records the passing checks for F3 with T10. The repository permits the branch to remain behind, so F3 stays published without another push. Any outstanding required CI check still has to pass.

## Consequences

Selective testing avoids unnecessary branch updates and repeated publication approvals. It requires tracking the target revision alongside the PR revision and can require another assessment when the target changes during testing.
