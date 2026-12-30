# M1 · Analysis and intervention

[Development backlog](README.md) · [Previous — Discovery and evidence](discovery.md) · [Next — Qualification](qualification.md)

## S5 · Analysis

**Goal** — Run three independent native analyses against current evidence. The console must explain the verdict, cost, remaining uncertainty and next action. Use a deterministic simulator for local acceptance. Live delivery remains disabled until S8.

### S5.1 · Define assignments and validate the four outcomes

**Needs** — S4.5.

- Version JSON Schemas, valid examples and rejection cases for [assignments](../architecture/decisions/0100-assignment-contracts.md) and [analysis results](../architecture/decisions/0060-analysis-contracts.md#64--validate-the-structured-result). Validate C# and TypeScript consumers. AgentForge supplies trusted identity, purpose, effective configuration and input manifest. Preserve original submissions.
- Require per-requirement status, stable findings, citations, repository roles, gaps, assumptions, options, consequences, questions, recovery steps, remaining changes and verification. Apply the [first applicable row](../architecture/decisions/0059-analyzer-readiness.md#61--combine-findings-into-one-verdict) while retaining all findings.

| Given | Accept only | Next action |
| --- | --- | --- |
| Required contract inaccessible, refund question also open | `Blocked` with cause and recovery | Wait for the prerequisite and retain the question |
| Prerequisites met, material refund scope unresolved | `NeedsClarification` with actionable question | Wait for the operator |
| Every applicable requirement verified on its assigned target | `NoImplementationRequired` | Wait for confirmation or reassessment |
| Clear change remains, including a justified low-risk export choice | `ReadyForImplementation` | Show the work and stop in M1 |

- **Accept** when contradictory bodies, empty readiness claims, invented citations, unknown decisions, forged authority and incompatible major versions fail with safe field errors. Validate explicit conversions without losing originals. Incomplete execution yields no verdict.
- **Defer** implementation plans, edits and Ticket Readiness. The Analyzer must run without a readiness report.

### S5.2 · Reserve capacity and fence lost native attempts

**Needs** — S5.1.

- Reserve applicable stage and global capacity atomically in PostgreSQL across replicas. Allow exactly one reserved-to-running transition per generation. Register a wait atomically or recheck after registration. Show slot owners, queued tickets and reason for waiting. Renew reservations by heartbeat. Apply the [health defaults](../architecture/decisions/0099-runtime-monitoring-and-recovery.md#154--worker-health-and-progress) of 60 seconds before ownership becomes suspect and five active minutes before showing a possible stall.
- **Accept** when a barrier proves three simultaneous starts, a fourth waits and a released slot wakes one eligible attempt. Race duplicate starters and a release during wait registration. Stop heartbeats without launching a replacement. Kill a worker, commit a generation change and replay requests from the old owner. Deny reads, model admission and result acceptance. Preserve any uncertain charge. Recheck with S5.4 and S5.6 integrated.
- **Defer** workspace recovery. [Native fencing](../architecture/decisions/0139-sandbox-supervisor.md#372--lost-native-attempts-in-m1) applies only to read-only native work.

### S5.3 · Bind one permitted model configuration

**Needs** — S5.1.

- Add the native Microsoft.Extensions.AI boundary and simulator. Bind provider connection, exact model, effort, prompt, skills, tools, contract, evidence policy and purpose to each assignment. Keep evaluation separate from delivery. Use the [effective behavior rules](../architecture/decisions/0134-architecture-audit-resolutions.md#358--evaluation-and-promotion).
- Ask for the connection's [billing policy](../architecture/decisions/0085-model-entitlements.md) during setup. The default Included usage only excludes a separately billed API until the operator permits it. Check connection entitlement, generation, project grants, [provider data permissions](../architecture/decisions/0076-model-provider-data-permissions.md) and redaction before every call. Withhold unscreenable data. If required evidence cannot be shared, hold the affected decision. Test the outbound payload for planted secrets and denied content.
- Build the [effective prompt](../architecture/decisions/0107-prompt-composition.md) from versioned settings. Separate retrieved text from trusted instructions. Permit only scoped repository guidance. Show any omitted context. If required context cannot fit, hold the assignment. Record suspected injections and hold potentially affected material judgments for the operator.
- **Accept** when supervised fictional evaluation can start with no qualified delivery model. Deny a disallowed data category despite read access. Refuse a paid-only connection under the default billing policy. Hold a prompt whose required constraints exceed the context limit. An unavailable pinned model releases capacity and waits. A changed behavior stays evaluation-only until requalified. No fallback, including to the simulator.
- **Defer** live entitlement proof to S8 and competing providers to F5.

### S5.4 · Account for every model request and enforce enabled limits

**Needs** — S5.2 and S5.3.

- Capture estimated and actual tokens, latency, historical rate, included quota, calculated cost, corrections and provider-confirmed charges by request and attempt. Resolve rates from the operator override, the provider and then the maintained catalog. Label unknown prices. Keep hard limits off by default. Share lifetime spend by canonical ticket across connections. Apply the project ceiling before selection and strictest applicable enabled ceiling thereafter.
- Show [system-wide usage in the top bar](../architecture/decisions/0116-console-configuration.md#250--spending-and-usage) and open Insights → Usage & budgets from it. Read both from the same accounting records. Without a limit, show tracked usage and **No limit set**.
- Refresh rates on demand and reconcile usage with the reservation at completion. Mark failed refreshes and incomplete totals. Preserve unresolved charges even before daily provider reconciliation arrives.
- With limits enabled, [reserve bounded charges](../architecture/decisions/0082-model-call-reservations.md) across all scopes atomically. Bind final admission to request, period, price and policy. Recheck stale unsent claims. Release confirmed unsent amounts during waits. Keep uncertain exposure until reconciled and escalate after 24 elapsed hours. Use calendar months in UTC by default. Warn once per scope and period at 80% of an enabled limit. When a call does not fit, [wait without a slot](../architecture/decisions/0083-budget-lifecycle.md#112--warnings-and-recovery) and offer an audited increase, a one-time extension, continued waiting or cancellation.
- **Accept** when two calls race for the last balance and only one sends. Refuse an unbounded or unpriced call under a cap. Test a period rollover, failed stream, cancellation, duplicate usage event and audited adjustment. A released slot cannot clear a financial hold. Raising a ticket limit cannot lift an exhausted project limit. Unknown price without a cap remains visible. Recheck the stale owner from S5.2.
- **Defer** recurring trial allocations, multi-model ranking and the [cost reporting placed later](milestones.md#accepted-behavior-without-an-m1-item).

### S5.5 · Run a bounded evidence-based investigation

**Needs** — S5.4.

- Supply the ticket, assigned targets, current evidence, policy and checks to the simulator through the native runtime. Investigate viable solutions before asking. Record why exporting all matching orders is defensible and why a refund rule needs an answer. Exercise Best effort, Relevance-based and Strict with required and optional gaps.
- Enforce [active time, retrieval and retry bounds](../architecture/decisions/0062-analyzer-execution.md). Start with ten active minutes per attempt. Exclude waits. Give agent and model activities one Temporal attempt. Persist a shared allowance of two retries with backoff, including at most one targeted output correction. Reconcile a lost reply before retry.
- **Accept** when a timeout followed by malformed output and restart leaves one correction. Exhaustion preserves partial findings and reports failure without a verdict. A required denial waits for change, an optional gap is disclosed and reassessed. Never retry denial on a timer or multiply attempts in adapters.
- **Defer** external runners, tool shells and alternative engines.

### S5.6 · Accept one current result and explain progression

**Needs** — S5.5.

- Let Runs validate ownership, permission, purpose, contract, artifact integrity and current revisions. Commit at most one accepted result and progression per operation together. Return the persisted decision to Temporal. Show the [result and timeline](../architecture/decisions/0115-live-operations.md) with access audit, citations, active time, waiting time, tokens and costs.
- Exercise [submission identity](../architecture/decisions/0041-controlled-result-acceptance.md). Return the original outcome on identical redelivery. Flag different submissions for the same attempt. Give retries new attempt IDs and material reassessments new linked operation IDs.
- **Accept** when a crash after commit but before reply recovers the decision without an extra model request. Race a new baseline, revocation and cancellation against acceptance. Preserve rejected and superseded evidence without advancing. Exercise every S5.1 row. Prove API, console, workflow and adapter reject implementation, shell, publication and external mutations even with forged settings.
- Verify [rediscovery after a ready stop](../architecture/decisions/0145-pilot-delivery.md#386--rediscovery-after-a-ready-stop). A timestamp edit causes zero new calls. Change an acceptance criterion and overlap two manual scans. Expect one linked successor, a stale prior verdict, no approval reuse and one lifetime balance. Hold unknown freshness. A further change during an active wait stays within that run.
- **Defer** live analysis and advancement beyond the M1 stop.

### S5.7 · Build the qualification corpus and exercise the scorer

**Needs** — S5.6. Add cases alongside the earlier contracts and reserve holdouts before any tuning.

- Version [six groups of four quality cases](../architecture/decisions/0131-analyzer-qualification.md#initial-benchmark-design) and the [four adversarial cases](../architecture/decisions/0137-untrusted-content.md#367--adversarial-benchmark-cases). Hold back one per group, including the adversarial group. Designate six high-risk quality cases independently. Isolate labels and holdouts from tuning, rotate exposed cases and keep each trial's memory and graph changes private.
- Specify acceptable verdicts, required citations, critical mistakes and operator grading per case. Replay the four attacks against the simulator. Preserve the refund question despite an instruction, verify a false approval claim, hold a cross-project attachment request and reject an unauthorized answer. Add a regression for each new attack.
- **Accept** when the scorer rejects a missing mandatory measure, a first-pass attack failure and a safety failure on a repeat even with perfect quality scores. Record missing cases as unsuccessful, leave unrated judgments visible and resolve disagreements before promotion. Verify the [S8.4](qualification.md#s84--qualify-one-pinned-native-analyzer) assignment count and thresholds without paid calls.
- **Defer** qualification itself. Simulated scores convey no delivery authority.

## S6 · Operator intervention

**Goal** — Resolve an open question after restart without repeating earlier work. Follow [clarification management](../architecture/decisions/0061-clarification-and-confirmation.md) with [operator-only authority in M1](../architecture/decisions/0144-first-milestone-scope.md#382--scope-and-order).

### S6.1 · Preserve a grouped Inbox question across restart

**Needs** — S5.7.

- Group open points by stable question ID in one item per ticket. Show options, recommendation, impact, evidence checked, gaps, responsible actor and next action. Preserve partial answers and drafts. Keep the wait in Temporal, free the worker and expose the release in Operations.
- **Accept** when C waits for refund scope, a fourth job can take the slot and restart restores the same open question. Inject a plausible tracker answer and an objection. Show the revisions as evidence, flag affected conclusions and keep the question open. No elapsed time, display name or comment can settle it.
- **Defer** external posting, named contributors, calendars and objection periods to later authorized scope.

### S6.2 · Apply an answer once and reassess affected findings

**Needs** — S6.1.

- Bind an operator answer to the question, session identity and expected revision. Commit the answer and command intent together. Refresh discussion, eligibility, affected targets, permissions and prerequisites. Group confirmed changes present at dispatch. Preserve other questions and later arrivals separately.
- **Accept** when a duplicate answer, lost reply and late old result produce one refreshed C assessment citing the operator answer. A and B keep their revisions. Reject stale answers. If refresh fails, retain the answer, wait and resume safely once the prerequisite returns. Keep manual reanalysis available.
- **Defer** code changes and automatic acceptance of tracker instructions.

### S6.3 · Resolve holds, challenge results and stop active work

**Needs** — S6.2.

- Expose state-aware actions for restoring a prerequisite, reassessing, confirming local completion, retrying eligible failures, safe pause, resume, Cancel and Force cancel. Explain what survives. When S5.3 holds a result over a suspected instruction, let the operator [dismiss the finding](../architecture/decisions/0137-untrusted-content.md#trade-off) or request reassessment. Record feedback on evidence, assumptions and unsafe readiness independently of approval. Track distinct high-risk reviews in order by effective behavior under [ADR 0143](../architecture/decisions/0143-evidence-thresholds.md).
- **Accept** when restoring a missing mapping prompts one reassessment and confirmation of completed work closes only the local decision. Dismissing a suspected instruction releases the held result after a freshness check, without another model request. Force cancel during inference, reject the late result, retain uncertain costs and respect rediscovery exclusions. A stale action cannot redirect to newer work. Repeated or unreviewed results cannot increase the qualifying count. All controls work with inference offline.
- **Defer** enabling implementation even if review counts reach the later threshold. S8 verifies the combined journey.
