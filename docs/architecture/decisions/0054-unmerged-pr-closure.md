# ADR 0054 — Required PR closed without merging

**Status** — Accepted. Option C, context-aware closure handling, is the default per workflow. [Merge execution remains deferred](0052-pr-merge-automation.md#current-scope).

**Later amendments**

- [0142](0142-revision-identity.md) · Use its merge checks to confirm equivalent work on the target.

## Decision

When a monitored required PR closes without merging, preserve its history and hold work that depends on the missing change. Continue independent work. The Orchestrator supplies the configured PR Agent with the closure event, discussion, linked PRs, target revisions and ticket history. The PR Agent reports its assessment and evidence. If the agent is unavailable or the reason is unclear, send the case to the operator.

| Evidence | Response |
| --- | --- |
| Another PR supersedes the closed one | Verify the relationship and track the replacement under the applicable monitoring policy. An open replacement leaves merge dependencies outstanding. |
| Equivalent work already reached the target | Verify the required behavior against the target and record the actual delivery evidence. Preserve the original PR's closed status. |
| Reviewer rejected the implementation | Propose corrections based on the feedback. |
| Requirements changed | Route the change for [reassessment](0007-evidence-and-rework.md). |
| Explicit abandonment or human takeover | Stop or suspend the affected automation and preserve its artifacts. |
| Possible accidental closure or conflicting evidence | Request operator guidance before proceeding. |

Never reopen a manually closed PR or create a replacement without explicit authorization for that action. Ordinary publication permission alone is insufficient.

## Example and consequences

The API PR merges and a maintainer closes the portal PR with a link to a replacement. The PR Agent verifies the link. The delivery stays [Partially merged](0053-cross-repository-merges.md) while the portal change is outstanding. Only verified target evidence can satisfy that dependency. [Monitoring](0047-monitoring-lifecycle.md) can end without successful delivery.

This avoids recreating intentionally closed PRs. Ambiguous closures can require operator intervention.
