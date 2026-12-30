# ADR 0063 — Repository identity, target branches and scope

**Status** — Accepted. Discussion decisions 73–75 refine [hybrid repository discovery](0056-hybrid-repository-discovery.md).

## 73 — Identify repositories consistently

Key a repository by connection and stable provider ID. Preserve previous names as aliases after renames. Never merge identities solely because names, URLs or paths resemble one another. Several projects can reference the same repository with different mappings, permissions and targets. Keep project settings isolated.

## 74 — Resolve a target per repository

Support existing repository mappings in configuration. Operators can inspect and change each repository's default PR target in the administration panel. For each ticket, apply these sources in order.

1. An authorized operator override for this ticket and repository.
2. The saved target for that repository in the project's configuration.
3. If no target is configured, use authorized PR merge history, recurring target patterns and similar ticket characteristics to infer the target. Show the supporting evidence. The adapter retrieves the history and an authorized agent handles any judgment needed.
4. If there is no reliable choice, request operator guidance. Hold affected work on conflicting settings, a forbidden override or an unavailable required branch. Never silently substitute another branch.

The console shows the proposed target and its reason. When the operator changes it, offer exactly two choices.

| Choice | Effect |
| --- | --- |
| **This time only** | Use the selected target for this ticket. Keep the saved default unchanged. |
| **Set as default** | Use the selected target now and save it as this repository's default in the project for future tickets. |

Resolve the branch to a verified remote revision through the Git adapter. Record the selection source, branch and revision. A target change requires a fresh baseline and reassessment of affected work and approvals. Changing a setting grants no authority to edit an existing remote PR.

## 75 — Resolve ticket scope

Apply access restrictions and explicit exclusions first. Then apply operator inclusions and ticket mappings, followed by graph and agent suggestions. Allow multiple repositories. Record the evidence and reason for each inclusion or exclusion. An inclusion starts investigation within existing permissions. It grants no write access. If a required repository is excluded or cannot be resolved, surface the conflict and hold affected work.

## Example and trade-off

1. A ticket affects a portal and an API. The portal has a configured maintenance target. The API has no saved target, so the Orchestrator supplies a suggestion supported by prior merged PRs.
2. The operator chooses a different API target for **This time only**. The Git adapter resolves both baselines. The Analyzer receives two [revision-specific contexts](0058-revision-aware-knowledge.md).
3. The next API ticket still has no saved default. Historical patterns reduce setup work but can be misleading during a release transition.
