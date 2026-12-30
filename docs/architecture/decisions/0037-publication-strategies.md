# ADR 0037 — Configurable publication strategies

**Status** — Accepted. Option C supports five strategies per repository and workflow. **Draft then promote** is the default where supported when PR publication is enabled.

**Later amendments**

- [0134 A21](0134-architecture-audit-resolutions.md#357--publication-safety) · An operation approved for an exact revision needs an atomic provider precondition or equivalent. Otherwise leave it manual.
- [0134 A22](0134-architecture-audit-resolutions.md#357--publication-safety) · Tie each check to its trusted producer, job, event, tested head or merge tree, target and attempt. Hold ambiguous evidence.
- [0134 A23](0134-architecture-audit-resolutions.md#356--delivery-and-ownership) · Find release prerequisites that block their own publication during planning. Use a local candidate only where the check allows it. Otherwise propose a split.
- [0134 A41](0134-architecture-audit-resolutions.md#357--publication-safety) · Before publishing, establish which CI and deployment effects each branch and event can trigger. Hold publication if they cannot be bounded.

## Decision

The operator configures how far the [PR Agent](0040-unified-pr-agent.md) may take a verified change. [Stage settings](0002-stage-progression.md) determine whether publication can run. The strategy determines what the PR Agent does when authorized. The [minimum workflow](0003-core-delivery-agents.md) can still finish locally.

| Strategy | PR Agent behavior |
| --- | --- |
| Disabled | Retain the local change and evidence. |
| Branch only | Push the authorized feature branch without opening a PR. |
| Draft only | Open a draft and leave promotion to the operator. |
| Draft then promote | Open a draft, wait for the configured checks on its current revision and mark it ready for review when authorized. |
| Regular PR | Open a regular PR once pre-publication requirements are satisfied. Track any outstanding post-publication checks. |

Draft then promote requires a Git host that supports drafts and promotion and a CI configuration that can run the required promotion checks on drafts. If those capabilities are unavailable, show the incompatible requirement and ask the operator to select a supported strategy. Never silently substitute a regular PR.

## Gates and authority

The Orchestrator checks [mandatory implementation evidence](0035-phase-specific-verification.md), configured review and QA requirements, current revisions and [effective authority](0005-orchestration-policy.md) before publication. Only checks explicitly configured to run after publication can remain outstanding. An unavailable pre-publication check follows [verification recovery](0036-verification-recovery.md).

Enforce separate permissions for pushing, opening a PR, monitoring checks, investigating failures, promoting a draft and merging. The default workflow requires approval for publication. A single approval can cover both push and PR creation if it lists both actions and their exact scope. Recheck authorization before each operation. Promotion marks a PR ready for review. Remaining review and merge requirements still apply, and merge stays disabled by default.

For related drafts, apply the workflow's [PR group policy](0039-dependency-aware-pr-promotion.md). The configured PR Agent owns dependency assessment and promotion decisions. AgentForge enforces the resulting decision alongside the checks below.

## Draft then promote

```mermaid
flowchart TD
    Gate[Orchestrator checks evidence and authorization] -->|Satisfied| Draft[PR Agent pushes branch and opens draft]
    Draft --> Wait[Orchestrator tracks required checks for this revision]
    Wait -->|Pending| Sleep[Temporal waits without a worker]
    Sleep -->|Check update| Wait
    Wait -->|Failed or unavailable| Investigate[Investigate cause and keep draft]
    Investigate -->|Environment recovered| Wait
    Investigate -->|Code changed| Recheck[Repeat affected checks and authorize update]
    Recheck -->|PR Agent updates existing PR| Wait
    Wait -->|Passed| Check{Current revision, group decision and authorization permit promotion?}
    Check -->|Yes| Promote[PR Agent marks PR ready for review]
    Check -->|No| Hold[Keep draft and show outstanding requirement]
```

1. The operator approves pushing revision R7, which was [signed before verification](0142-revision-identity.md#377--finalize-and-sign-before-verification) if the repository requires it, and opening a draft. The PR Agent records the branch, PR identifier and revision. If an external result is uncertain, [reconcile it before retrying](0042-external-operation-ledger.md).
2. A required PR check fails. The Orchestrator keeps the draft open and routes the failure for investigation. An authorized fix produces R8. Repeat affected verification and obtain any required approval before updating the same PR.
3. A late passing result for R7 cannot authorize promotion of R8. Once R8 passes its required checks and any applicable group decision permits promotion, the PR Agent confirms the current PR revision and promotes it if authorized. Otherwise the console shows why it is still a draft.

## Consequences

Drafts let PR-triggered checks run before requesting review. The Orchestrator must track asynchronous results and attach them to the correct revisions. Publishing a branch or PR can trigger external activity even when the PR is a draft.

## CI corrections

Apply the [CI rework policy](0038-ci-rework.md) before dispatching a correction. An exhausted allowance leaves the required check outstanding and prevents draft promotion.
