# Milestone dependencies and exit evidence

[Development backlog](README.md) · [Accepted progression](../architecture/decisions/0133-delivery-milestones.md#352--milestone-progression) · [Open decisions](../architecture/overview.md#remaining-architecture-questions)

These are planning boundaries. Only M1 has a detailed product backlog. Before starting each subsequent milestone, agree on the required item versions, baseline, checks, supported configurations, permitted live scope, exclusions and measurable exit evidence. Retain earlier checks for affected behavior. Keep unqualified capabilities disabled. Include the [assigned capabilities](#accepted-behavior-without-an-m1-item) in the relevant exit checks.

```mermaid
flowchart TD
    M1[M1 Qualified read-only pilot] --> P[Runner feasibility before M2 planning]
    P --> D{Viable route established}
    D -->|External route| Plan[Plan M2 and obtain opt-in]
    D -->|Neither runner| N[Estimate native Implementer]
    N --> Plan
    Plan --> M2[M2 Local implementation]
    M2 --> M3[M3 Review and QA]
    M3 --> M4[M4 Controlled publication]
    M1 --> F1[F1 Scheduled discovery]
    F1 --> M5[M5 Unattended operation]
    M4 --> M5
    M5 --> M6[M6 Measured optimization]
    M6 --> M7[M7 Extension contracts]
    M1 --> F4[F4 Agent administration]
    M1 --> F5[F5 Model choice]
    F4 -.->|Agent changes| M6
    F5 -.->|Competing models| M6
    M1 -.-> F2[F2 Confirmation from discussion]
    F2 -.->|PR answers| M4
    M1 -.-> F3[F3 Ticket Readiness when requested]
    M3 --> C[Separate chat qualification]
    F4 --> C
```

M1 can remain the installation's permanent operating profile. The map puts the disposable runner check after M1 as a planning default. Its hard deadline is **before writing M2 tickets**. M2 execution requires qualified M1 and separate opt-in. Neither distribution nor chat is on the critical path. Dotted paths apply only when the named capability is used. F2 is required if PR discussion may settle requirements.

## M1 · Discovery through analysis

Require [S1 through S8 in the reduced order](README.md#delivery-order), including the early trial, simulated suite, recovery evidence, scoped live reads and one qualified native Analyzer in a combined demonstration. [S8.5](qualification.md#s85--demonstrate-and-record-the-combined-read-only-pilot) owns the exit report. Stop at analysis even if a workflow requests implementation.

## Before M2 planning

### P.1 · Decide which coding route is feasible

**Needs** — A disposable fictional repository, no project data, authorized connections, approved billing policies and a spending cap. Follow [ADR 0138](../architecture/decisions/0138-external-runner-feasibility.md#370--feasibility-check-before-planning-m2) and [ADR 0139](../architecture/decisions/0139-sandbox-supervisor.md).

- Test Codex and Claude Code separately. Record version, actual sign-in and billing path, any credential persistence, custom endpoint support and entitlement. Unknown access cannot qualify. A paid-only route needs an explicit policy change before use.
- Keep runner and bridge inside the sandbox. Prove the trusted proxy is the only reachable model path, rejects expired attempt tokens, checks data and reservations before send and records usage. Test cancellation, waits, recovery and child-process termination. Reject undeclared mounts, images and privileges.
- Compare supervisor hosting and engine isolation on Docker Desktop and Linux. Only the supervisor may control the engine. Record evidence and unresolved host limitations.
- **Accept** when each route has evidence for eligible, eligible with a paid policy or ineligible, and the hosting decision is supported. Missing tests remain open. If neither qualifies, estimate a native coding Implementer before committing to M2.
- **Defer** product integration, detailed M2 tickets, committing to a runner and live repository changes.

## M2 · On-demand local implementation

**Entry** — M1, P.1 and explicit opt-in. Keep analysis-only installations supported. Introduce Codex first and Claude Code second where eligible.

**Exit demonstration** — Prove direct Finder → Implementer and Analyzer-gated paths on isolated repositories. One Implementer owns a ticket across phases. Two eligible tickets compete for one slot. Resume a checkpoint in a fresh session without double editing. Check unit evidence and an [immutable change manifest](../architecture/decisions/0102-delivery-contracts.md). Prove safe stop before releasing workspace capacity. An added repository stays read-only until the whole scope passes checks. Show an already-satisfied direct assignment awaiting operator confirmation. Detect publication-dependent release cycles and hold unsafe splits.

Build the [sandbox supervisor](../architecture/decisions/0139-sandbox-supervisor.md) as the fifth project. For an external runner, also build the [model proxy](../architecture/decisions/0138-external-runner-feasibility.md#368--model-proxy). Reject an undeclared image, mount and privilege. Prove that **Confirm stopped** fails while a child process runs and that a sandbox cannot reach the console, databases or an unapproved address.

Hold a ticket that needs another ticket's unmerged change while an independent ticket proceeds. Release it only after [verifying the human merge](../architecture/decisions/0142-revision-identity.md#376--merges-made-outside-agentforge) on the target. Turn a compatible requirement change confirmed during work into a [separate follow-up commit](../architecture/decisions/0007-evidence-and-rework.md) and halt on one that invalidates the solution.

**Boundary** — No publication. Sign when required in trusted Git tooling after validation and [before verification](../architecture/decisions/0142-revision-identity.md#377--finalize-and-sign-before-verification). For analyzed work require approval. [Decision 379](../architecture/decisions/0143-evidence-thresholds.md#379--starting-implementation-after-analysis) requires 60 distinct consecutive high-risk reviews without unsafe readiness under the active behavior by default, then operator selection to enable Automatic. Reset on behavior change and revert on unsafe readiness. Direct mode is separate.

## M3 · Independent verification

**Entry** — M2 with exact final revisions, check manifests and fresh environments. Settle [which reviews must pass](../architecture/decisions/0012-delegated-review.md) before a workflow advances.

**Exit demonstration** — With both stages enabled, review before QA. While one ticket waits for implementation, show unrelated QA progressing. Trace each finding through Implementer response, one specialist reassessment and operator arbitration if disagreement persists. Freeze compatible corrections at first durable dispatch. Test one [mixed batch debit](../architecture/decisions/0016-rework-limits.md), exhausted limits, late findings and restart. Require fresh verification on the changed revision. Reject missing tests and stale evidence.

**Boundary** — Standalone review ends in a report. Corrections require delivery authority. Posting needs separate permission.

## M4 · Controlled publication

**Entry** — M3 and a provider action matrix covering audience, downstream pipeline effects, exact-revision guarantees and supported recovery. Before the first write, exercise permission expiry, duplicate activation, a missing ledger record after restore and uncertain provider outcomes in isolation.

**Exit demonstration** — Under separately authorized scope publish one feature branch and draft PR with [ledger intent](../architecture/decisions/0042-external-operation-ledger.md). Race a changed head, lose a successful response and reconcile once. Hold unsupported preconditions. Validate trusted CI producer, event, attempt, target and tested revision. Exercise dependency-aware partial promotion, separate promotion approval, review of the published head, human feedback versus machine echoes, stale approvals and external edits. Test takeover of owned PRs, cancellation and a verified human merge including squash, rebase and revert cases.

Exercise a [CI-triggered correction](../architecture/decisions/0038-ci-rework.md) within its own and the shared allowance, a [target branch update](../architecture/decisions/0051-target-branch-updates.md) and a required PR [closed without merging](../architecture/decisions/0054-unmerged-pr-closure.md).

**Boundary** — Screen outgoing commits, metadata and text. Permissions for push, PR, promotion, replies, resolution and cancellation are distinct. Until F2 is enabled, only the operator can settle a requirement raised in PR discussion. Leave merge execution and production deployment disabled.

## M5 · Unattended operation

**Entry** — M4, F1 and [server readiness](../architecture/decisions/0125-operational-readiness.md). Agree on the observation period, maximum alert delay, workload and recovery targets before qualification. Settle the open [priority aging thresholds](../architecture/decisions/0021-implementation-priority.md) and proposed [emergency settings](../architecture/decisions/0022-emergency-interruption.md#proposed-initial-settings).

**Exit demonstration** — Show private authenticated access, protected off-host recovery, independent alerts and measured restore times. Test portable move, returning source host, restart under load, operator account recovery, recovery keys, lost coverage, full disk and interrupted upgrade. Prove one active host before reconciliation. Check priority aging, emergency interruption, schedule deduplication, missed scans, history rollover and persistent operator stops. Rehearse safe workflow migration separately if enabled.

**Boundary** — No high availability claim. Host sizing, tooling and actual recovery performance require measured evidence.

## M6 · Measured optimization

**Entry** — M5 with a stable measured baseline. Require F4 for agent changes and F5 for competing models. Predeclare one target metric, safety thresholds, sample design and protected delivery budget.

**Exit demonstration** — Compare versions on isolated inputs. Report a supported improvement, an inconclusive result and a rejected regression. Demonstrate constrained dynamic routing that respects Stop here, skipped stages and grants. Show recurring trials skipping when surplus cannot be proven. Test mandatory safety suspension and operator-approved compatible rollback.

**Boundary** — [Self-healing](../architecture/decisions/0143-evidence-thresholds.md#380--self-healing-keeps-manual-approval) starts disabled. The operator controls comparisons, activation and rollback. Automatic promotion is unavailable. Keep speculative indexing or model optimizations outside the baseline.

## M7 · Extensibility

**Entry** — M6 and explicit supported contract versions, provider operations and external interface scope.

**Exit demonstration** — Add one configured specialist and one previously unsupported provider adapter without changing core rules. Exercise old consumers, rejected incompatible fields, unknown operations, disabled changed tools and [inactive imports without grants](../architecture/decisions/0111-agent-version-lifecycle.md). Prove an external client, including MCP when selected, receives the same authorization, receipts, audit and recovery behavior.

**Boundary** — Wider team access, arbitrary plugins, a marketplace and managed-project release authority require separate decisions.

## Conditional follow-ups

Start these after M1 when [their trigger arises](../architecture/decisions/0144-first-milestone-scope.md#follow-up-work). None blocks M2.

| ID | Trigger or deadline | Evidence before enabling |
| --- | --- | --- |
| F1 | Before scheduled discovery, by M5 | Overlap two schedules and a manual request. Recover after sleep with one catch-up per enabled schedule, no duplicate owner and no bypass of restored stops. |
| F2 | Before tracker discussion may settle requirements | Verify contributor and editor IDs, explicit owner answers for material issues, frozen participants, time zones, edits, disputes, partial answers and silence. Unknown chronology holds the affected point. |
| F3 | Before a team uses pre-assignment Ticket Readiness | Demonstrate an independent advisory report citing existing answers and unresolved points. It cannot satisfy an Analyzer gate. Preserve the default off setting. |
| F4 | S7, before Administration Agent qualification | Create, validate and compare a draft on a frozen isolated baseline. Reconnect by receipt, inspect costs, reject stale activation and verify future bindings only. Keep direct controls usable offline. |
| F5 | Before a competing model, fallback or automatic replacement | Qualify the second adapter and every candidate, including repeats. Rank eligible configurations only. Prove an ineligible fallback waits and a trial cannot change production memory. |

## Accepted behavior without an M1 item

[Decision 388](../architecture/decisions/0145-pilot-delivery.md#388--delivery-order-for-remaining-capabilities) fixes these delivery points. Exercise the stated checks before enabling each feature.

| Behavior | Delivery point and proof | Earlier behavior |
| --- | --- | --- |
| [Pipeline recommendations](../architecture/decisions/0029-pipeline-recommendations.md) | M6. Change the selected workflow and prove the [recommendation inputs](../architecture/decisions/0030-independent-recommendations.md) stay independent. A failed suggestion cannot block or redirect delivery. | Run the configured workflow only. Make no recommendation calls. |
| [Workflow editor and simulation](../architecture/decisions/0116-console-configuration.md#244--workflow-editor-and-simulation) | M2 adds stage modes, limits and prerequisite validation. M5 adds the structured editor, generated diagram and rule simulation before unattended operation. Show Skip versus Stop here and the first unmet gate with zero model calls. | Use versioned configuration files with validation. S3.1 previews discovery only. |
| [Assisted MCP mapping](../architecture/decisions/0075-assisted-mcp-mapping.md) | Before the first live operation that requires MCP. Reject ambiguous mappings and disable changed tools until revalidated. | Use native operations and S2.3 fixtures. Keep unmapped tools disabled. |
| [Daily rate refresh and provider billing reconciliation](../architecture/decisions/0084-model-cost-reporting.md) | M5 before unattended calls. Apply each attributable provider correction once, including across restarts. | S5.4 refreshes rates on demand, reconciles every call against its reservation and flags uncertain costs. |
| [Usage CSV](../architecture/decisions/0084-model-cost-reporting.md#118--dashboard-and-csv-export) and [audit export](../architecture/decisions/0117-console-recovery.md#253--audit-history) | M5. Recheck access on export, redact JSON and CSV and match totals to the permitted view. | Inspect costs and audit through the console. |
| [Daily catalog reconciliation](../architecture/decisions/0065-knowledge-freshness.md#79--refresh-affected-facts) | M5. Detect a missed change without treating an incomplete scan as deletion. | Refresh relied-on sources through S4.5 and at gates. |
| [Search and saved views](../architecture/decisions/0112-console-navigation.md#218--search-and-saved-views), [snooze and browser alerts](../architecture/decisions/0114-operator-inbox.md) and [bulk actions](../architecture/decisions/0115-live-operations.md#242--bulk-actions) | M5. Recheck visibility, preserve deadlines and freeze bulk targets. Report partial outcomes. | Use server-side filters, the durable Inbox and individual actions. |
| [Engine comparisons](../architecture/decisions/0095-engine-comparisons.md) | F4 adds isolated Compare this result. M6 adds Compare during execution with protected delivery capacity and spending. Require F5 when models compete. Trials cannot advance delivery. | Standard mode makes no comparison calls. |

## Chat qualification

After M3 and F4, follow [the three independent checks](../architecture/decisions/0133-delivery-milestones.md#chat-qualification). First demonstrate the combined workflow with correction and restart. Then test the Administration Agent through the API, including denials and parity with direct controls. Finally prove scoped plan approval, stale target rejection, reconnect without repetition and chat disablement. Leave failing capabilities unavailable through chat. No M4 publication or M5 server is required.
