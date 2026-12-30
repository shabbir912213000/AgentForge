# ADR 0133 — Delivery discipline and milestone progression

**Status** — Accepted. Discussion decisions 347–352.

**Later amendments**

- [0134 A38](0134-architecture-audit-resolutions.md#361--milestone-evidence-and-autonomous-development) · M1 needs the local suite, one authorized live tracker and repository path and one qualified native Analyzer. Declare each later milestone's evidence before starting it.
- [0134 A39](0134-architecture-audit-resolutions.md#361--milestone-evidence-and-autonomous-development) · Autonomous development needs the rehearsed [coordinator protocol](../../audits/architecture/autonomous-development-readiness.md). Supervised development does not.

Build and qualify each new capability before enabling it. The first release follows the [read-only pilot](0126-read-only-pilot.md). Keep installation releases separate from any permission to publish changes in a managed repository.

## 347 — Branches and CI

Use short-lived feature branches and reviewable pull requests. During initial AgentForge development, the [temporary direct-push exception](../../../AGENTS.md#temporary-direct-pushes-to-agentforge-main) applies to this repository's `main` until the first end-to-end live ticket run. Keep all verification requirements in force.

Start with GitHub Actions for repository CI and keep all checks callable locally.

Run locked restores, build, formatting, static analysis, architecture checks, unit tests, API integration, the five-ticket scenario and essential browser tests as their slices arrive. No secrets, live connectors or paid calls in ordinary PR checks.

## 348 — Check frequency

Separate fast checks from scheduled and release qualification. Run the broader restart, load, restore, upgrade and compatibility suite on a schedule and before relevant releases.

Keep the core recovery and denial paths in PR checks. Run live provider smoke tests only in a separately authorized environment with explicit scope and cost limits. A skipped check cannot count as a pass.

## 349 — Distribution

Build a versioned Compose bundle from a verified revision. Include pinned images, migrations, configuration examples, release notes, integrity metadata and recovery instructions.

Promote the tested artifacts without rebuilding per environment. Keep installation operator-approved. Prove a fresh installation and upgrade on disposable state before offering the release.

## 350 — Definition of done

Require a slice-specific definition of done. Document behavior, API or contract changes, authorization, failure handling, observability, tests and demonstration steps.

Each backlog item names its prerequisites, observable acceptance and deferred behavior. Record estimated versus measured cost where relevant. Update the authoritative decision if implementation reveals a contradiction.

## 351 — On-demand implementation

Advance to implementation behind a distinct opt-in milestone. After analysis qualification and the [runner feasibility check](0138-external-runner-feasibility.md#370--feasibility-check-before-planning-m2), add one isolated Implementer per ticket, on demand, without publication. Implementation after analysis [waits for approval](0143-evidence-thresholds.md#379--starting-implementation-after-analysis).

Prove both direct Finder → Implementer and Analyzer-gated paths. Verify one implementation slot queues another ticket. Introduce Codex first if it qualifies. Retain the read-only operating profile for installations that want analysis only.

## 352 — Milestone progression

Expand privileges in separately qualified milestones. Follow implementation with independent QA, opt-in review and publication, then unattended operation and optimization.

Prove unrelated QA progresses while another ticket waits for implementation. Before the first provider write, verify the ledger, permission expiry and restoration reconciliation. Keep merge and production deployment disabled by default. Server readiness follows [ADR 0125](0125-operational-readiness.md).

| Milestone | Capability to demonstrate |
| --- | --- |
| M1 — Discovery and analysis | Complete the [reduced build order](0126-read-only-pilot.md#build-order) through the console and API. S7 becomes [follow-up work](0144-first-milestone-scope.md#follow-up-work). Record local acceptance separately from live provider qualification. |
| M2 — Implementation | Run one isolated Implementer per ticket on demand, run unit tests and inspect the result locally. |
| M3 — Independent verification | Exercise the Review Agent, independent QA, findings, disagreement and bounded rework on the exact change. When both are enabled, [review precedes QA](0015-sequential-verification.md). |
| M4 — Publication | Qualify controlled feature branches, draft PRs, CI monitoring and human feedback. |
| M5 — Unattended operation | Demonstrate scheduling, interruption, prioritization and recovery on a qualified server. |
| M6 — Optimization | Expand comparisons, self-healing, dynamic orchestration and qualified administrative capabilities. |
| M7 — Extensibility | Extend supported providers, agents, connectors and external interfaces. |

These milestones group capabilities from the [roadmap](../../../AgentForge-Handoff.md#delivery-roadmap). A qualification scenario can exercise optional agents without making them required for every delivery workflow.

## Chat qualification

Interactive administration chat is eligible only after M3 and the following demonstrations. Test the Administration Agent in isolation through the Administration API before exposing a conversational interface. No later publication or server deployment is required to run these checks.

1. **Orchestrator.** Run analysis, isolated implementation, independent review and QA as one workflow. Route a finding back for correction, verify the new revision and recover an interrupted wait. Check that the configured gates hold and repeated messages cause no duplicate execution.
2. **Administration Agent.** First complete [follow-up F4](0144-first-milestone-scope.md#follow-up-work). Use scripted operator requests and isolated fixtures to verify target and scope selection, draft changes, validation, permissions, protected approvals, stale revisions, receipts, audit and recovery. Confirm parity with the direct controls. A denied action must leave state unchanged.
3. **Chat integration.** Before release, test the [interactive controls and plan approval](0113-administration-chat.md) against the qualified commands. Verify that a changed target cannot redirect an approved action, reconnecting does not repeat it and disabling chat preserves direct administration.

If a check fails, leave the affected capability unavailable through chat and retain the direct controls. Begin with explaining, configuring and evaluating agents. Expand authority [one capability at a time](0113-administration-chat.md#228--capability-rollout).
