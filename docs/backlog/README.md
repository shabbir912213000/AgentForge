# Detailed development backlog

**Status** — [S1.1 and S2](../fictional-run.md) are integrated through `22031de`. [T.1](../analyzer-trial.md) passed its offline dry run. [T.2](../t2-decision.md) remains pending. The [architecture](../architecture/overview.md) and accepted ADRs govern behavior. The item boundaries and dependencies guide implementation planning. This plan grants no implementation, spending, publication or deployment authority.

**First item · [S1.1 — Start, inspect and resume a fictional run once](foundation.md#s11--start-inspect-and-resume-a-fictional-run-once).** The first useful result is one recoverable run through the API, PostgreSQL, Temporal, a worker and a minimal console. See the [local verification record](../s1-evidence.md) for timings and scope.

M1 has **33 items**, including the early trial and qualification. It ends with a supervised, read-only pilot. The [M1–M7 dependency map](milestones.md) covers later exits and conditional follow-ups. The [runner feasibility check](milestones.md#p1--decide-which-coding-route-is-feasible) precedes detailed M2 planning. [Release packaging](qualification.md#r1--prove-a-distributable-pilot-bundle) is separate.

## Delivery order

Follow [the reduced scope](../architecture/decisions/0144-first-milestone-scope.md) and [pilot dependencies](../architecture/decisions/0126-read-only-pilot.md#build-order). Start the trial immediately after S1. S2 depends on S1 and can proceed while the operator reviews the trial. S3 needs both S2 and an explicit Continue.

| Order | Items | Start when | Result the operator can verify |
| --- | --- | --- | --- |
| 1 | [S1.1](foundation.md#s1--recoverable-run) | Supervised implementation authorized | Restart and duplicate delivery still yield one completion |
| 2 | [T.1–T.2](foundation.md#trial--test-the-analyzer-assumption) | S1 passes. Live calls need a cap and billing approval | Continue, revise or stop based on every trial result |
| 3 | [S2.1–S2.6](foundation.md#s2--authorized-read) | S1 passes | Signed-in operator controls scoped simulated reads, approvals and holds |
| 4 | [S3.1–S3.4](discovery.md#s3--manual-discovery) | S2 passes and trial permits discovery | Five authorized tickets, two explained exclusions, three independent runs |
| 5 | [S4.1–S4.5](discovery.md#s4--revision-specific-evidence) | S3 passes | Two-repository evidence with exact revisions and selective invalidation |
| 6 | [S5.1–S5.7](analysis.md#s5--analysis) | S4 passes | Three concurrent analyses, four verdict paths, safety checks and measured usage |
| 7 | [S6.1–S6.3](analysis.md#s6--operator-intervention) | S5 passes | Durable Inbox question and one reassessment after the operator answers |
| 8 | [S8.1–S8.5](qualification.md#s8--restore-first-then-qualify-one-route) | S6 passes | Local regression and isolated restore, then live reads and a qualified Analyzer |

S7 moved to [F4](milestones.md#conditional-follow-ups). Schedules, discussion confirmation, Ticket Readiness, agent administration and model choice all follow M1. The [original audit](../audits/architecture/implementation-readiness.md) predates this reduction. Use its failure examples with [the accepted resolutions](../architecture/decisions/0134-architecture-audit-resolutions.md) and later amendments.

## Working from an item

Each item inherits this [definition of done](../architecture/decisions/0133-delivery-milestones.md#350--definition-of-done). **Needs** lists direct dependencies. Earlier prerequisites carry forward. A dependency on a demonstrated result requires the evidence for that result. Use stable item IDs across revisions and retries.

1. Record the governing decisions, baseline, allowed changes, API or contract impact, fixtures, expected observations and exclusions. Resolve any design contradiction before changing the affected behavior.
2. Deliver the smallest operator journey described, including its API, direct controls, persistence, authorization, failure recovery and observability where applicable. Keep business logic independent of hosts and provider SDKs.
3. Demonstrate the positive case and a meaningful negative or recovery case. Document reproducible setup, reset, commands, expected result and troubleshooting. Record measured effort, timings and estimated versus actual usage or cost where relevant.
4. Tie evidence to the exact candidate, dependency versions and environment. Record check, command, outcome, counts, omissions, safe artifact references and residual risks. A skip, interruption or stale result cannot count as a pass. Recheck affected behavior on the integrated revision.
5. Distinguish locally verified, integrated, milestone-qualified and released. A successful demonstration grants no new operational permission.

### Accepted pilot decisions

[ADR 0145](../architecture/decisions/0145-pilot-delivery.md) records the rationale. The [remaining architecture questions](../architecture/overview.md#remaining-architecture-questions) have their own decision points.

| Decision | Apply in | Rule |
| --- | --- | --- |
| [Host commands](../architecture/decisions/0145-pilot-delivery.md#384--host-management-commands) | S1.1, S2.1, S8.2 | Run `AgentForge.Api` in an offline CLI mode under the host account. Keep the web service unprivileged. |
| [Workflow priority ties](../architecture/decisions/0145-pilot-delivery.md#385--equal-workflow-priority) | S3.3 | Hold only the unowned exclusive scope. Show tied leaders and let the operator resolve the tie. |
| [Rediscovery after ready](../architecture/decisions/0145-pilot-delivery.md#386--rediscovery-after-a-ready-stop) | S3.3, S5.6 | Start one linked run on the next eligible scan if a relevant change invalidates a completed ready result. |
| [Monitoring cadence](../architecture/decisions/0145-pilot-delivery.md#387--monitoring-cadence) | S4.5, S8.3 | Start at five minutes per connection, configurable and subject to provider limits. Measure before live use. |
| [Later capabilities](milestones.md#accepted-behavior-without-an-m1-item) | From M2 or the named trigger | Add controls when their capabilities arrive. Require workflow simulation before unattended operation. |

### Check strategy

| Boundary | Required checks as the capability arrives |
| --- | --- |
| Change and PR | Locked restore, build, format, lint, static analysis, generated contracts, architecture and xUnit domain tests. Use fictional inputs without paid calls or live secrets. |
| API and workflow | Testcontainers PostgreSQL, disposable Temporal, controllable clocks, replay, process termination, transactional races, denied access and stale results. Keep the five-ticket regression in PR checks from S8.1. |
| Console | Vitest and essential Playwright journeys through setup, inspection, reconnect and intervention. Include keyboard navigation, focus, accessible labels and unavailable models. |
| Provider and model | Run shared contracts against simulators. Separately record authorized live scope, versions, limits and measured results. Keep disclosures, credentials and private evidence out of public artifacts. |
| Release | Schedule broader load, restart, backup, upgrade and compatibility checks. Require affected checks against the bundle before release. |

### Shared changes and parallel work

The [accelerated M1 plan](../m1-execution.md) permits isolated drafts against reviewed interfaces before upstream integration. Consolidation and acceptance follow the dependencies below. S4.1 and S4.2 can proceed independently after S3.4. S5.2 and S5.3 converge at S5.4. S8.3 and S8.4 converge at S8.5. Build negative fixtures alongside each capability. Reconcile changes to shared files before integration.

| Shared surface | Ownership and coordination |
| --- | --- |
| Application context, migrations and database constraints | One migration history. Projects owns mappings, Knowledge owns derived claims, Access owns grants and Runs coordinates acceptance. Serialize edits to migrations and the model snapshot. |
| API, client and agent schemas | Change endpoints and generated client together. Coordinate schema versions and examples across producers and consumers. Release incompatible meanings only with a version change. |
| Workflow messages, retries and fixture identities | Keep stable IDs. Review concurrent changes to replay histories, fixture baselines and reset logic together. |
| Toolchain, locks, Compose and CI | Coordinate version and profile changes. Verify a clean installation and preserve the no-secret default. |

## Audit coverage

Use these starting points for the [41 resolutions](../architecture/decisions/0134-architecture-audit-resolutions.md). Later amendments govern their final scope. Each row identifies where to demand evidence, including conditions outside M1.

| Resolutions | Primary proof |
| --- | --- |
| A01, A35 | S1.1 receipts, durable disposition and module boundaries |
| A02, A03, A04, A05, A33 | S2.1–S2.6 identities, sessions, grants and intervention. Repeat revocation with S4.5 and S5.6 |
| A06, A32, A36, A40 | S3.1–S3.4 preview, cursor, eligibility and ownership. S8.1 checks C's refreshed result |
| A31 | S4.2 artifact adoption and cleanup, S8.2 recovery |
| A07, A13 | S5.2 and S5.5 safe replacement and evidence gaps. P.1 and M2 add sandbox proofs |
| A18, A25, A34 | S5.3, S5.7 and S8.4 evaluation admission, version changes and repeat safety |
| A26, A27, A28 | S5.4 spending and dispatch. M6 covers recurring trial allocations |
| A14 | S6.1–S6.2 operator authority, F2 for contributor and objection rules |
| A29, A30, A37, A38 | S8.1–S8.5 local and live evidence. M4 and M5 extend recovery to writes and replacement hosts |
| A09, A15, A23 | M2 repository scope, direct completion and release dependencies |
| A16, A24 | M3 standalone review and correction batches. S3.3 checks Analyzer producers |
| A10, A12, A20, A21, A22, A41 | M4 PR ownership, disclosure, attribution, revision races, trusted CI and downstream effects |
| A08, A11 | S4.5 keeps unchanged observations outside the ticket history. M5 adds history rollover and optional migration. Apply rollover earlier if long-lived workflows reach the tested threshold |
| A17, A19 | S5.7 and F4 trial isolation, M6 manual self-healing controls |
| A39 | Separate development protocol below |

## Autonomous development stays disabled

Supervised work can proceed when requested. The [local coordinator](../development-loop.md) completed the serial S2 run. The [remaining M1 charter](../m1-execution.md) groups 21 local items into six commits and retains three separate live approvals. The [next-session prompt](../m1-next-session.md) starts with T.2. Follow the [adopted protocol](../audits/architecture/autonomous-development-readiness.md). Require a supervised trial, explicit Continue, a frozen plan, separate authorization and a trusted supervisor before any S3 assignment. S2 completion cannot launch S3.
