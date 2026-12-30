# Consolidated findings

**Current disposition** — All 41 recommendations were accepted in [ADR 0134](../../architecture/decisions/0134-architecture-audit-resolutions.md). The operator decision flags below record which choices required approval at audit time. The affected capabilities still need implementation and evidence.

[Audit home](README.md) · [Decision crosswalk](consistency-matrix.md) · [Slice gates](implementation-readiness.md)

Each entry is a design judgment about the reviewed snapshot. Evidence links open the containing section. L numbers identify snapshot lines, counting the title as line 1. A deadline is the earliest affected gate. **No entry prevents writing the backlog or starting the fictional S1 foundation.** A block below applies only to the named capability. Operator decisions are proposed changes or policy choices, never granted authority.

Severity measures potential consequence. Critical means fundamental loss, unsafe authority, duplicate consequential effects or infeasibility. High means material incorrect behavior or major rework. Medium means a planning ambiguity or missing verification rule. Low means maintenance or clarity. Observation denotes a consideration without a current change. Overlapping reports count once.

## A01

**A delivered message can outlive its workflow** · High · Resolve by S1 dispatch and resume  
Operator decision **No** · Blocks qualification of the affected behavior only.

[0041 L21](../../../docs/architecture/decisions/0041-controlled-result-acceptance.md#atomic-handoff) · [0104 L7](../../../docs/architecture/decisions/0104-reliable-handoffs.md#177--transactional-outbox) · [0128 L27](../../../docs/architecture/decisions/0128-application-persistence.md#320--reliable-handoffs) · [0129 L21](../../../docs/architecture/decisions/0129-operator-api.md#325--asynchronous-receipts) · [0120 L37](../../../docs/architecture/decisions/0120-storage-retention.md#272--retention-periods) · [0126 L72](../../../docs/architecture/decisions/0126-read-only-pilot.md#first-development-item)

The design commits handoffs with decisions and deduplicates at receipt. It never says which receipt retires the handoff. A lost start acknowledgement can be retried after the workflow closes. A signal can return before the resume handler runs. See [Temporal semantics](consistency-matrix.md#technology-checks).

**Recommendation** — Use a stable workflow ID per business run and reject duplicate starts. Record the command key scoped to installation, actor and operation with payload fingerprint, expected wait revision and disposition in PostgreSQL. A send acknowledgement can stop transport retries. Reconcile until applied, rejected or superseded. Consult durable state before restarting even after history expiry. Test early resume, changed payload, lost acknowledgement after closure and cancellation racing resume.

**Trade-off** — An extra read on recovery buys a business outcome that survives engine retention. Reuse receipts and the outbox.

## A02

**Background reads need accountable identities** · High · Resolve by S2 contract, before the first background read  
Operator decision **Yes** · Blocks qualification of the affected behavior only.

[0057 L18](../../../docs/architecture/decisions/0057-progressive-repository-discovery.md#responsibilities-and-failure-behavior) · [0046 L20](../../../docs/architecture/decisions/0046-relevance-based-monitoring.md#responsibilities-and-handoff) · [0086 L7](../../../docs/architecture/decisions/0086-model-catalog.md#119--discover-models-on-selected-connections) · [0067 L13](../../../docs/architecture/decisions/0067-operator-credentials.md#responsibilities-and-handoff) · [0068 L11](../../../docs/architecture/decisions/0068-individual-agent-permissions.md#enforcement) · [0100 L15](../../../docs/architecture/decisions/0100-assignment-contracts.md#161--trusted-metadata-and-typed-content) · [0130 L21](../../../docs/architecture/decisions/0130-integration-development.md#331--access-checks) · [0112 L41](../../../docs/architecture/decisions/0112-console-navigation.md#220--guided-setup)

Scans can precede tickets and polling can outlast an assignment. Ticketless operations are possible, yet no rule associates these triggers with registered agents and grants. A connector could silently operate with the full operator account or remain unable to scan.

**Recommendation** — Use scoped operator authority for explicit connection tests. Assign built-in deterministic identities by purpose for catalog, repository and watch reads. Record a scoped operation, run and attempt. Apply ordinary Deny, Ask, expiry and revocation. Require separate consumer access. Test denied onboarding and revoked polling during a wait, with no adapter calls after denial.

**Trade-off** — More explicit setup. Reusing Finder would broaden its normal tracker-only reach.

## A03

**Loopback access leaves browser trust unspecified** · High · Resolve by Introduce in S1, required before privileged controls or real evidence  
Operator decision **No** · Blocks qualification of the affected behavior only.

[0119 L9](../../../docs/architecture/decisions/0119-host-access.md#263--console-network-access) · [0119 L15](../../../docs/architecture/decisions/0119-host-access.md#264--ssh-authentication) · [0115 L29](../../../docs/architecture/decisions/0115-live-operations.md#239--evidence) · [0129 L39](../../../docs/architecture/decisions/0129-operator-api.md#328--live-updates) · [0132 L33](../../../docs/architecture/decisions/0132-acceptance-testing.md#345--console-interaction-tests)

Isolation and SSH authenticate a path. The console also renders untrusted evidence and sends mutations. A browser carrying operator authority could submit an unintended command or interpret active content. WebSocket origin checks need separate attention under [SignalR](consistency-matrix.md#technology-checks).

**Recommendation** — Restrict hosts and origins, validate antiforgery proof on mutations, enforce WebSocket origin policy and render evidence inert with safe links. Verify rejected foreign-origin commands and inert fixtures in both local and tunnel modes. Retain SSH-only access only where both ends meet isolation requirements.

**Trade-off** — Adds browser and packaging tests without requiring a second login on qualified hosts.

## A04

**A pending request and a granted operation have different clocks** · Medium · Resolve by S2 single-use approval acceptance  
Operator decision **Yes** · Blocks qualification of the affected behavior only.

[0071 L25](../../../docs/architecture/decisions/0071-action-permission-states.md#operator-handoff) · [0073 L7](../../../docs/architecture/decisions/0073-permission-request-timeout.md#decision) · [0073 L14](../../../docs/architecture/decisions/0073-permission-request-timeout.md#handoff-and-failure-behavior) · [0114 L21](../../../docs/architecture/decisions/0114-operator-inbox.md#231--approval-scope) · [0042 L25](../../../docs/architecture/decisions/0042-external-operation-ledger.md#recovery-after-an-uncertain-outcome) · [0123 L29](../../../docs/architecture/decisions/0123-disaster-recovery.md#290--workflow-resumption) · [0072 L23](../../../docs/architecture/decisions/0072-batched-permission-requests.md#handoff-and-failure-behavior) · [0073 L29](../../../docs/architecture/decisions/0073-permission-request-timeout.md#example-and-trade-off) · [0066 L9](../../../docs/architecture/decisions/0066-knowledge-access-and-retention.md#83--enforce-current-permissions-throughout-retrieval)

72 elapsed hours governs unanswered Ask requests. A granted operation has a validity period, but its default and consumption point are unclear. Two deliveries can claim one approval or a long queue can outlast it.

**Recommendation** — Propose a configurable 30-minute Allow once grant from approval. Atomically bind consumption at dispatch to one immutable operation and intent. Retain that binding across redelivery, recheck validity on retries and require fresh approval after expiry. Race expiry with approval and dispatch. Reconcile uncertain effects first. A redelivery returns the recorded disposition. A fresh provider attempt must still be authorized. Recheck continued use of stored evidence independently from any new fetch. Run-scoped read grants retain their own end-of-run rule.

**Trade-off** — Short grants increase prompts. An explicit duration per request is safer for exceptional actions but adds routine decisions.

## A05

**Revocation during an active session needs a stop rule** · High · Resolve by S4 evidence views, S5 inference and M2 runners  
Operator decision **Yes** · Blocks qualification of the affected behavior only.

[0006 L14](../../../docs/architecture/decisions/0006-workflow-versioning.md#decision) · [0067 L20](../../../docs/architecture/decisions/0067-operator-credentials.md#failure-behavior) · [0066 L7](../../../docs/architecture/decisions/0066-knowledge-access-and-retention.md#83--enforce-current-permissions-throughout-retrieval) · [0099 L19](../../../docs/architecture/decisions/0099-runtime-monitoring-and-recovery.md#155--safe-replacement) · [0103 L33](../../../docs/architecture/decisions/0103-agent-communication.md#176--control-messages) · [0105 L7](../../../docs/architecture/decisions/0105-contract-validation.md#179--validation-order) · [0117 L11](../../../docs/architecture/decisions/0117-console-recovery.md#251--live-updates) · [0120 L50](../../../docs/architecture/decisions/0120-storage-retention.md#273--protected-dependencies)

Immediate denial, cache checks and result revalidation are required. They do not settle an already running process holding withdrawn evidence or a disconnected view. A worker may continue processing after a source is restricted. Offline inspection conflicts with rechecking every sensitive read.

**Recommendation** — At committed revocation fence new uses, identify dependent sessions and derived outputs, cancel or isolate affected work and retain slots until proven safe. Discard unauthorized results from progression. Restart only with permitted inputs. Keep polling if HTTP works. As a proposed narrowing of D251, permit safe status offline. Mask restricted views on full disconnection or tab restoration until reauthorized and purge denied caches. Test mid-stream revocation and restored waits. Disclose that transmitted material cannot be recalled.

**Trade-off** — Lost work and limited offline access. Preserve permissible audit facts and unaffected work.

## A06

**A discovery filter is ambiguous after assignment changes** · High · Resolve by S3 active-ticket tracking, before automatic continuation  
Operator decision **Yes** · Blocks qualification of the affected behavior only.

[0003 L26](../../../docs/architecture/decisions/0003-core-delivery-agents.md#minimum-workflow) · [0028 L41](../../../docs/architecture/decisions/0028-centralized-orchestration.md#discovery-and-execution) · [0046 L7](../../../docs/architecture/decisions/0046-relevance-based-monitoring.md#decision) · [0101 L9](../../../docs/architecture/decisions/0101-discovery-and-assessment-contracts.md#165--issue-finder) · [0130 L27](../../../docs/architecture/decisions/0130-integration-development.md#332--incremental-discovery)

Selection is rechecked while queued and a partial scan proves no absence. A reassigned or completed ticket may disappear entirely from later filtered results while a clarification answer resumes an active run.

**Recommendation** — Classify entry-only filters separately from continuing conditions. Default assignment and open status to continuing. Refresh by stable ID at affected gates. Hold on confirmed loss or unverifiable mandatory status, show why and permit authorized reassessment or cancellation. Test reassignment while waiting and omission on partial scans.

**Trade-off** — Extra reads and occasional holds avoid silently continuing after handover.

## A07

**A reservation is distinct from permission to launch twice** · Medium · Resolve by S5 multi-worker admission  
Operator decision **No** · Blocks qualification of the affected behavior only.

[0023 L9](../../../docs/architecture/decisions/0023-capacity-reservations.md#decision) · [0023 L11](../../../docs/architecture/decisions/0023-capacity-reservations.md#decision) · [0099 L19](../../../docs/architecture/decisions/0099-runtime-monitoring-and-recovery.md#155--safe-replacement) · [0096 L7](../../../docs/architecture/decisions/0096-runtime-segments-and-adapters.md#137--bounded-execution) · [0132 L29](../../../docs/architecture/decisions/0132-acceptance-testing.md#344--failure-and-race-tests)

Atomic reservation and generation checks protect ownership. They leave two edges unspecified. A worker can die before its first heartbeat, or two deliveries can recover the same claim and both launch. A release can also race wait registration.

**Recommendation** — Condition the reserved-to-running transition on one starter and generation. Register the wait atomically or recheck after registration. Confirm a missing launch with a trusted supervisor before releasing. Race two starters, kill before launch and release the last slot during registration.

**Trade-off** — One conditional transition and supervisor evidence. Never reclaim solely by timeout.

## A08

**Long-lived ticket histories need a rollover boundary** · Medium · Resolve by Before sustained monitoring, by M4  
Operator decision **No** · Blocks qualification of the affected behavior only.

[0046 L20](../../../docs/architecture/decisions/0046-relevance-based-monitoring.md#responsibilities-and-handoff) · [0047 L7](../../../docs/architecture/decisions/0047-monitoring-lifecycle.md#decision) · [0096 L7](../../../docs/architecture/decisions/0096-runtime-segments-and-adapters.md#137--bounded-execution) · [0128 L33](../../../docs/architecture/decisions/0128-application-persistence.md#321--workflow-lifetimes) · [0124 L25](../../../docs/architecture/decisions/0124-platform-upgrades.md#296--in-flight-workflows)

A quiet durable wait is safe. Repeated timers, signals and activities for a long-lived draft can grow history despite small payloads and bounded activities. [Temporal documents this limit](consistency-matrix.md#technology-checks).

**Recommendation** — Coalesce unchanged observations outside the ticket history. At a tested threshold drain handlers and continue as new, carrying references to business identity, pinned versions, original deadlines, pending decisions and deduplication state. Force rollover during a signal and replay both sides.

**Trade-off** — Extra compatibility tests. Bounded scans can finish normally.

## A09

**Expanding repository scope can defeat admission** · High · Resolve by M2 before edits outside the admitted set  
Operator decision **No** · Blocks qualification of the affected behavior only.

[0023 L9](../../../docs/architecture/decisions/0023-capacity-reservations.md#decision) · [0019 L11](../../../docs/architecture/decisions/0019-repository-concurrency.md#decision) · [0056 L9](../../../docs/architecture/decisions/0056-hybrid-repository-discovery.md#decision) · [0034 L7](../../../docs/architecture/decisions/0034-implementer-defined-phases.md#decision) · [0031 L7](../../../docs/architecture/decisions/0031-single-implementer-per-ticket.md#decision)

The atomic claim covers known constraints. Two direct Implementers can each discover the other repository after admission and either edit without its lock or wait while holding reciprocal locks.

**Recommendation** — Keep new scope read-only until re-admission. Recheck impact, authorization and the complete reservation set atomically. On conflict checkpoint, confirm safe stop, release capacity and queue the full set while preserving ticket ownership. Test opposite expansion order and restart.

**Trade-off** — Replanning costs time. Taking every possible repository up front needlessly serializes independent tickets.

## A10

**A successor may inherit a PR without its monitoring rules** · Medium · Resolve by M4 takeover of published work  
Operator decision **Yes** · Blocks qualification of the affected behavior only.

[0027 L25](../../../docs/architecture/decisions/0027-workflow-takeover.md#handoff) · [0047 L7](../../../docs/architecture/decisions/0047-monitoring-lifecycle.md#decision) · [0047 L17](../../../docs/architecture/decisions/0047-monitoring-lifecycle.md#decision) · [0024 L7](../../../docs/architecture/decisions/0024-run-cancellation.md#decision) · [0024 L33](../../../docs/architecture/decisions/0024-run-cancellation.md#published-prs) · [0042 L25](../../../docs/architecture/decisions/0042-external-operation-ledger.md#recovery-after-an-uncertain-outcome)

Takeover transfers responsibility and preserves PRs. Default monitoring and cancellation refer to PRs published by that run. A successor publishing nothing could stop watching inherited drafts and omit them on cancellation.

**Recommendation** — Transfer the explicit set of owned PR IDs atomically, preserving publisher provenance. Include transferred PRs in monitoring and cancellation. Issue a separately authorized cleanup operation after ordinary dispatch stops. Keep evidence-only PRs out. Test takeover, late CI and cancellation on an unsupported host.

**Trade-off** — More ownership state. Alternatively report inherited PRs for manual handling, at greater operator cost.

## A11

**Definition migration can race queued work** · Medium · Resolve by Before enabling active-run migration  
Operator decision **Yes** · Blocks qualification of the affected behavior only.

[0006 L22](../../../docs/architecture/decisions/0006-workflow-versioning.md#migrate-to-latest-workflow-version) · [0006 L30](../../../docs/architecture/decisions/0006-workflow-versioning.md#consequences) · [0062 L20](../../../docs/architecture/decisions/0062-analyzer-execution.md#71--bound-recovery) · [0111 L13](../../../docs/architecture/decisions/0111-agent-version-lifecycle.md#210--run-configuration) · [0027 L25](../../../docs/architecture/decisions/0027-workflow-takeover.md#handoff)

Version pinning is clear and pending results are revalidated. The handoff during execution is explicitly open. An old queued action could start while the console shows new gates.

**Recommendation** — Initially allow confirmed migration at quiescent boundaries only. Pause dispatch, fence outstanding messages, settle effects and revalidate before switching the expected version atomically. Test stale dispatch after migration. Keep pinned runs available independently of platform upgrades.

**Trade-off** — Operators may wait longer. Immediate transfer needs more recovery states.

## A12

**Publication lacks a destination disclosure test** · High · Resolve by M4 before first external write  
Operator decision **Yes** · Blocks qualification of the affected behavior only.

[0040 L9](../../../docs/architecture/decisions/0040-unified-pr-agent.md#decision) · [0049 L19](../../../docs/architecture/decisions/0049-review-thread-resolution.md#default-behavior) · [0076 L7](../../../docs/architecture/decisions/0076-model-provider-data-permissions.md#decision) · [0105 L25](../../../docs/architecture/decisions/0105-contract-validation.md#182--visibility) · [0042 L9](../../../docs/architecture/decisions/0042-external-operation-ledger.md#decision) · [0050 L15](../../../docs/architecture/decisions/0050-external-pr-branch-commits.md#responsibilities-and-handoff)

Read authority, model screening, write permissions and derived evidence restrictions are distinct. No acceptance rule maps source restrictions to a PR audience. A valid reply or an earlier commit could disclose evidence from a more restricted repository.

**Recommendation** — Require permitted source-to-destination mappings. Inspect all outgoing commits, files and text, screen secrets, bind reviewed content and destination to the ledger intent and hold unknown audiences. Deny a cross-project private citation in a wider PR even with comment permission.

**Trade-off** — False positives and manual exceptions. Start with a small explicit destination set.

## A13

**Optional evidence denial has two apparent outcomes** · Medium · Resolve by S5 verdict tests  
Operator decision **No** · Blocks qualification of the affected behavior only.

[0062 L17](../../../docs/architecture/decisions/0062-analyzer-execution.md#71--bound-recovery) · [0011 L22](../../../docs/architecture/decisions/0011-agent-context.md#example--checking-an-export-requirement) · [0059 L11](../../../docs/architecture/decisions/0059-analyzer-readiness.md#59--readiness-policy) · [0071 L28](../../../docs/architecture/decisions/0071-action-permission-states.md#operator-handoff) · [0073 L16](../../../docs/architecture/decisions/0073-permission-request-timeout.md#handoff-and-failure-behavior) · [0100 L25](../../../docs/architecture/decisions/0100-assignment-contracts.md#163--input-manifest)

The recovery table says wait on denial. The permission and evidence rules permit progress after reassessment. A denied optional illustration can indefinitely stall an otherwise safe export decision.

**Recommendation** — Apply the wait only to prerequisites under the effective evidence policy. Keep the denial and disclose the gap. Vary the same missing source across optional, relevant and mandatory cases. Never retry a denial on a timer.

**Trade-off** — Requires classification evidence but avoids unnecessary operator requests.

## A14

**The objection clock has two unresolved boundary cases** · Medium · Resolve by S6 automatic confirmation  
Operator decision **Yes** · Blocks qualification of the affected behavior only.

[0008 L21](../../../docs/architecture/decisions/0008-requirement-comments.md#waiting-period-and-exceptions) · [0008 L33](../../../docs/architecture/decisions/0008-requirement-comments.md#example) · [0009 L14](../../../docs/architecture/decisions/0009-participants-and-calendars.md#discovery-and-resolution) · [0010 L7](../../../docs/architecture/decisions/0010-active-participants.md#decision) · [0010 L21](../../../docs/architecture/decisions/0010-active-participants.md#replies-during-an-open-objection-period) · [0061 L11](../../../docs/architecture/decisions/0061-clarification-and-confirmation.md#67--treat-the-objection-period-as-a-maximum) · [0061 L25](../../../docs/architecture/decisions/0061-clarification-and-confirmation.md#68--apply-local-calendars)

The author belongs to the original set. Counting a solitary instruction as unanimous agreement could eliminate the default wait. A newly seen edited comment may lack the history needed to reconstruct that set or date its last meaningful change.

**Recommendation** — An unsolicited instruction alone should start the clock. Preserve verified exceptions, definitive answers and explicit unanimous agreement. Use the latest trustworthy edit conservatively if meaning history is absent. Hold only affected confirmation for missing membership or timing and allow recorded resolution. Test a clock change, late objection and restart.

**Trade-off** — Some waits run longer. No new endorsement requirement after uncontested expiry.

## A15

**A direct Implementer has no explicit all-unchanged exit** · Medium · Resolve by M2 direct delivery  
Operator decision **Yes** · Blocks qualification of the affected behavior only.

[0003 L32](../../../docs/architecture/decisions/0003-core-delivery-agents.md#optional-stages-and-failure-behavior) · [0056 L7](../../../docs/architecture/decisions/0056-hybrid-repository-discovery.md#decision) · [0102 L9](../../../docs/architecture/decisions/0102-delivery-contracts.md#169--implementer) · [0059 L40](../../../docs/architecture/decisions/0059-analyzer-readiness.md#62--work-already-present) · [0101 L30](../../../docs/architecture/decisions/0101-discovery-and-assessment-contracts.md#167--implementation-analyzer-verdicts)

Unchanged repositories are supported. Only the optional Analyzer specifies the all-satisfied confirmation path. An empty change could be confused with a failed phase or provoke a cosmetic commit.

**Recommendation** — Return a planning outcome backed by current target evidence for every requirement. Offer local confirmation or reassessment without synthesizing an Analyzer verdict. Test zero edits, publication and tracker closure, including a branch-only counterexample.

**Trade-off** — One confirmation protects against false completion on the direct path.

## A16

**Standalone review has no Implementer to receive findings** · Medium · Resolve by M3 standalone review  
Operator decision **Yes** · Blocks qualification of the affected behavior only.

[0003 L9](../../../docs/architecture/decisions/0003-core-delivery-agents.md#decision) · [0012 L33](../../../docs/architecture/decisions/0012-delegated-review.md#one-review-agent-two-modes) · [0102 L15](../../../docs/architecture/decisions/0102-delivery-contracts.md#170--review-agent) · [0013 L7](../../../docs/architecture/decisions/0013-finding-assessment.md#decision) · [0005 L7](../../../docs/architecture/decisions/0005-orchestration-policy.md#decision)

Review of an independently opened PR is permitted. The contract routes every finding to the Implementer, who may have no assignment. A standalone run could wait forever or start unintended work.

**Recommendation** — Deliver the standalone report to the operator and end review. Require a separate authorized assignment for fixes and distinct posting permission. Keep per-finding Implementer assessment for delivery. Test a standalone defect with no dispatch or post.

**Trade-off** — Manual follow-up for standalone work preserves independence.

## A17

**Evaluation facts can change another candidate’s inputs** · Medium · Resolve by S7 comparison isolation  
Operator decision **No** · Blocks qualification of the affected behavior only.

[0095 L23](../../../docs/architecture/decisions/0095-engine-comparisons.md#isolation-and-comparability) · [0095 L26](../../../docs/architecture/decisions/0095-engine-comparisons.md#isolation-and-comparability) · [0064 L23](../../../docs/architecture/decisions/0064-graph-structure-and-evidence.md#77--verify-the-specific-claim) · [0109 L19](../../../docs/architecture/decisions/0109-agent-memory.md#205--verified-facts) · [0105 L33](../../../docs/architecture/decisions/0105-contract-validation.md#183--engine-interoperability) · [0111 L17](../../../docs/architecture/decisions/0111-agent-version-lifecycle.md#211--evaluation-and-replay)

Separate outputs and workspaces are required, while verified facts automatically enrich shared knowledge. Trial A could change what B retrieves or what a later delivery assumes.

**Recommendation** — Freeze a common authorized baseline. Keep new graph observations and memory changes local to each trial, preserving audit, spend and evaluation metrics. Reverify discoveries independently before operational reuse. Reverse trial order and compare observed inputs and live graph state.

**Trade-off** — Loses some automatic learning and requires scoped writes.

## A18

**Qualification does not follow effective configuration changes** · High · Resolve by S7 activation and S8 live use  
Operator decision **Yes** · Blocks qualification of the affected behavior only.

[0107 L7](../../../docs/architecture/decisions/0107-prompt-composition.md#191--configuration-precedence) · [0107 L13](../../../docs/architecture/decisions/0107-prompt-composition.md#192--prompt-sections) · [0111 L13](../../../docs/architecture/decisions/0111-agent-version-lifecycle.md#210--run-configuration) · [0111 L25](../../../docs/architecture/decisions/0111-agent-version-lifecycle.md#212--activation-checks) · [0131 L27](../../../docs/architecture/decisions/0131-analyzer-qualification.md#338--qualification-criteria) · [0131 L33](../../../docs/architecture/decisions/0131-analyzer-qualification.md#339--fair-comparison) · [0086 L24](../../../docs/architecture/decisions/0086-model-catalog.md#120--replace-within-a-family) · [0126 L53](../../../docs/architecture/decisions/0126-read-only-pilot.md#build-order) · [0106 L25](../../../docs/architecture/decisions/0106-agent-administration.md#first-capabilities-and-expansion)

Evaluation fixes prompts, tools and policy. A project or stage override can change tested behavior without changing the named model or registered version. It is unclear which previous evidence still qualifies.

**Recommendation** — Version the effective behavioral configuration, including model and effort, prompt, skills, contract and tool policy. Mark overrides as cosmetic, within a tested range or requiring impacted safety cases. Keep an untested combination evaluation-only. Test identical model and a changed stage prompt. Ordinary ticket content stays input evidence.

**Trade-off** — Targeted retesting costs more than version-only checks and less than rerunning every case for every ticket.

## A19

**Automatic promotion and rollback need measurable triggers** · Medium · Resolve by M6 Automatic self-healing only  
Operator decision **Yes** · Blocks qualification of the affected behavior only.

[0110 L22](../../../docs/architecture/decisions/0110-self-healing.md#improvement-cycle) · [0110 L23](../../../docs/architecture/decisions/0110-self-healing.md#improvement-cycle) · [0110 L29](../../../docs/architecture/decisions/0110-self-healing.md#configurable-starting-checks-before-the-operator-can-activate-a-candidate) · [0110 L37](../../../docs/architecture/decisions/0110-self-healing.md#configurable-starting-checks-before-the-operator-can-activate-a-candidate) · [0111 L31](../../../docs/architecture/decisions/0111-agent-version-lifecycle.md#213--rollback)

Existing minimums and inconclusive escalation are sound. One failure dropping to zero in 20 pairs can exceed the relative threshold without establishing improvement. Material regression has no observation window.

**Recommendation** — Keep Manual approval until a target defines independent held-out pairs, an uncertainty rule, monitoring window and rollback threshold. Illustrative starting test, subject to calibration — require a positive lower 95% paired confidence bound in addition to existing floors. Monitor the next 30 comparable results, suspend on mandatory safety failure and roll back confirmed material regression only to a still-compatible version. Treat sparse data as inconclusive.

**Trade-off** — Low-volume agents may stay manual. Avoid repeated tuning on the holdout.

## A20

**An agent’s reply can look like human authority** · High · Resolve by M4 before posting into monitored discussions  
Operator decision **No** · Blocks qualification of the affected behavior only.

[0067 L30](../../../docs/architecture/decisions/0067-operator-credentials.md#consequences) · [0048 L17](../../../docs/architecture/decisions/0048-human-pr-feedback.md#responsibilities-and-handoff) · [0008 L7](../../../docs/architecture/decisions/0008-requirement-comments.md#decision) · [0008 L19](../../../docs/architecture/decisions/0008-requirement-comments.md#waiting-period-and-exceptions) · [0042 L9](../../../docs/architecture/decisions/0042-external-operation-ledger.md#decision) · [0049 L33](../../../docs/architecture/decisions/0049-review-thread-resolution.md#permissions-and-failure-behavior)

Providers can attribute an agent reply to the operator, possibly a zero-delay participant. Deduplicating notifications alone does not distinguish that reply from new human direction. A feedback loop could create false agreement or unnecessary corrections.

**Recommendation** — Correlate inbound provider IDs, versions and pending intents to the ledger before attribution. Retain machine echoes as evidence only. Reassess subsequent human edits independently and hold ambiguous consequential attribution. Test an event arriving before the write response.

**Trade-off** — Adds reconciliation work without extra provider accounts.

## A21

**Exact approval can race an unconditional provider mutation** · High · Resolve by M4 affected actions  
Operator decision **No** · Blocks qualification of the affected behavior only.

[0037 L46](../../../docs/architecture/decisions/0037-publication-strategies.md#draft-then-promote) · [0039 L20](../../../docs/architecture/decisions/0039-dependency-aware-pr-promotion.md#responsibilities) · [0049 L33](../../../docs/architecture/decisions/0049-review-thread-resolution.md#permissions-and-failure-behavior) · [0042 L15](../../../docs/architecture/decisions/0042-external-operation-ledger.md#recovery-after-an-uncertain-outcome) · [0050 L21](../../../docs/architecture/decisions/0050-external-pr-branch-commits.md#responsibilities-and-handoff)

Refresh and reconciliation cover stale inputs and lost responses. They cannot ensure conditional execution. A new commit or objection can arrive after the last read. [GitHub’s documented mutations](consistency-matrix.md#technology-checks) illustrate the gap for promotion and thread resolution.

**Recommendation** — Qualify each action with an intervening change. Require an atomic precondition or equivalent enforceable exclusion wherever exact binding is mandatory. Otherwise leave it manual and report the limitation. Reconcile outcomes independently. Preserve history and the ban on automatic force pushes.

**Trade-off** — Less automation on some hosts. Relaxing exact binding would require a separate decision.

## A22

**A green check can describe a different tree** · High · Resolve by M4 CI-based progression  
Operator decision **No** · Blocks qualification of the affected behavior only.

[0037 L46](../../../docs/architecture/decisions/0037-publication-strategies.md#draft-then-promote) · [0038 L7](../../../docs/architecture/decisions/0038-ci-rework.md#decision) · [0051 L30](../../../docs/architecture/decisions/0051-target-branch-updates.md#responsibilities-and-handoff) · [0102 L25](../../../docs/architecture/decisions/0102-delivery-contracts.md#172--pr-agent)

The contract asks for current evidence. A job name and feature SHA alone cannot distinguish an obsolete merge test, another producer or an earlier attempt. [GitHub Actions](consistency-matrix.md#technology-checks) illustrates why.

**Recommendation** — Map each required check to a trusted producer and job, event, tested head or merge tree, applicable target, run and latest authoritative attempt. Refresh provider state on reorder. Hold uncertain mappings. Test identical check names, a newer failing rerun and a target-only change.

**Trade-off** — Requires provider-specific evidence mapping. Independent unaffected checks can still be reused.

## A23

**A release dependency can block its own publication** · High · Resolve by M2 planning, before M4 dependent publication  
Operator decision **Yes** · Blocks qualification of the affected behavior only.

[0031 L15](../../../docs/architecture/decisions/0031-single-implementer-per-ticket.md#handoff) · [0035 L17](../../../docs/architecture/decisions/0035-phase-specific-verification.md#decision) · [0036 L23](../../../docs/architecture/decisions/0036-verification-recovery.md#work-and-waiting) · [0037 L21](../../../docs/architecture/decisions/0037-publication-strategies.md#gates-and-authority) · [0020 L7](../../../docs/architecture/decisions/0020-wait-for-merge.md#decision) · [0053 L22](../../../docs/architecture/decisions/0053-cross-repository-merges.md#responsibilities-and-handoff) · [0065 L15](../../../docs/architecture/decisions/0065-knowledge-freshness.md#81--traverse-by-relevance) · [0020 L32](../../../docs/architecture/decisions/0020-wait-for-merge.md#failure-behavior-and-consequences) · [0031 L21](../../../docs/architecture/decisions/0031-single-implementer-per-ticket.md#example)

Suppose a mandatory consumer build requires a package released only after the producer PR merges. Whole-ticket checks block that very PR. Cross-ticket waits and advisory merge sequencing do not supply a releasable artifact. Cycle escalation is already available.

**Recommendation** — Detect this path in planning. Use a reproducible local candidate only if the check permits it, then reverify the released version when required. Otherwise hold and propose splitting at a safe release boundary. Test that no retry loop or false pass occurs.

**Trade-off** — Splitting increases coordination. Staged publication within a ticket would require new explicit gates and partial-delivery authority.

## A24

**Proposal labels and actor wording can mislead implementers** · Low · Resolve by During affected slice planning  
Operator decision **No** · Development can proceed.

[0007 L49](../../../docs/architecture/decisions/0007-evidence-and-rework.md#implementation-batch-cutoff) · [0104 L13](../../../docs/architecture/decisions/0104-reliable-handoffs.md#178--rework-across-sources) · [0002 L30](../../../docs/architecture/decisions/0002-stage-progression.md#proposed-rule-for-required-evidence) · [0100 L25](../../../docs/architecture/decisions/0100-assignment-contracts.md#163--input-manifest) · [0049 L22](../../../docs/architecture/decisions/0049-review-thread-resolution.md#default-behavior) · [0040 L9](../../../docs/architecture/decisions/0040-unified-pr-agent.md#decision) · [0052 L5](../../../docs/architecture/decisions/0052-pr-merge-automation.md#current-scope) · [0040 L11](../../../docs/architecture/decisions/0040-unified-pr-agent.md#decision) · [AGENTS L17](../../../AGENTS.md#discuss-and-document-decisions) · [0023 L9](../../../docs/architecture/decisions/0023-capacity-reservations.md#decision) · [0059 L11](../../../docs/architecture/decisions/0059-analyzer-readiness.md#59--readiness-policy) · [AgentForge L203](../../../AgentForge-Handoff.md#delivery-roadmap) · [0133 L49](../../../docs/architecture/decisions/0133-delivery-milestones.md#352--milestone-progression) · [0060 L27](../../../docs/architecture/decisions/0060-analysis-contracts.md#65--check-consumers-before-dispatch)

Dispatch grouping was later accepted for mixed rework. Activation behavior for a skipped sole producer is accepted for the required Analyzer and still proposed as a general rule. One thread example says the Implementer publishes, and the PR role describes future merge execution in present tense. The instructions still use readiness and capacity as examples of open choices. Roadmap phase numbers differ from milestone order.

**Recommendation** — Cross-reference the accepted batch rule, identify the first durable dispatch as the proposed freeze point for remaining cases, label residual proposals, and use PR Agent for publication. Read merge descriptions under the explicit deferral. Verify role-negative tests. Keep accepted invariants and follow milestone order.

**Trade-off** — Small editorial cost. No new authority or activation rule follows from wording.

## A25

**Initial qualification can require an already qualified model** · High · Resolve by S8 live shortlisting  
Operator decision **No** · Blocks qualification of the affected behavior only.

[0131 L15](../../../docs/architecture/decisions/0131-analyzer-qualification.md#336--candidate-selection) · [0078 L12](../../../docs/architecture/decisions/0078-model-ranking.md#eligibility-before-ranking) · [0092 L9](../../../docs/architecture/decisions/0092-runner-model-precedence.md#eligibility-before-preference) · [0105 L33](../../../docs/architecture/decisions/0105-contract-validation.md#183--engine-interoperability) · [0087 L30](../../../docs/architecture/decisions/0087-model-benchmarks.md#122--blend-comparable-observations) · [0087 L43](../../../docs/architecture/decisions/0087-model-benchmarks.md#129--synchronize-benchmark-data)

The first comparison ranks eligible candidates. Delivery eligibility already requires qualification, while a new installation has no internal reliability evidence. One implementation might select nobody and another might silently weaken the delivery gate.

**Recommendation** — Define evaluation-only admission. Preserve access, billing, data, capability, applicable quality and budget constraints. Use a frozen shortlist with versioned reference ranges and explicit unavailable measures. Separate the initial qualification trial from delivery. If an optional ranking measure is missing, shortlist transparently. Never override an unproven configured quality minimum. Require qualification evidence before delivery. Test an empty installation and a failed candidate.

**Trade-off** — Separate selection logic for trials. Prefer a transparent operator shortlist when deterministic comparison is impossible.

## A26

**One lifetime ticket balance can have competing limits** · High · Resolve by Before hard ticket caps  
Operator decision **Yes** · Blocks qualification of the affected behavior only.

[0079 L13](../../../docs/architecture/decisions/0079-model-spending-limits.md#decision) · [0083 L7](../../../docs/architecture/decisions/0083-budget-lifecycle.md#107--ticket-and-execution-lifetimes) · [0083 L11](../../../docs/architecture/decisions/0083-budget-lifecycle.md#108--shared-activity) · [0083 L19](../../../docs/architecture/decisions/0083-budget-lifecycle.md#110--changes-to-enabled-limits) · [0028 L15](../../../docs/architecture/decisions/0028-centralized-orchestration.md#decision) · [0026 L14](../../../docs/architecture/decisions/0026-workflow-exclusivity.md#decision) · [0027 L26](../../../docs/architecture/decisions/0027-workflow-takeover.md#handoff) · [0120 L40](../../../docs/architecture/decisions/0120-storage-retention.md#272--retention-periods)

A workflow supplies the ticket cap, yet ticket-specific assessments can precede selection or run in parallel. Limits of 10 and 100 can charge one balance under different rules. Detail may also expire before a ticket reopens.

**Recommendation** — Use one durable balance per canonical ticket. Set a project preselection ceiling, apply the strictest applicable ceiling and require an audited increase to relax it. Retain permitted minimal totals after detail expiry or hold unknown exposure. Test concurrent workflows, takeover, reopening and delayed charges.

**Trade-off** — Tighter limits can delay independent work. No arbitrary splitting of shared project costs.

## A27

**An unsent reservation can cross a billing boundary** · Medium · Resolve by Before enabling hard limits  
Operator decision **No** · Blocks qualification of the affected behavior only.

[0082 L21](../../../docs/architecture/decisions/0082-model-call-reservations.md#104--reserve-across-all-scopes-atomically) · [0082 L27](../../../docs/architecture/decisions/0082-model-call-reservations.md#105--preserve-uncertain-charges) · [0083 L15](../../../docs/architecture/decisions/0083-budget-lifecycle.md#109--monthly-periods) · [0083 L19](../../../docs/architecture/decisions/0083-budget-lifecycle.md#110--changes-to-enabled-limits) · [overview L317](../../../docs/architecture/overview.md#from-discovery-to-a-model-call)

The model flow reserves before final Gateway checks. A delayed call reserved before midnight could be sent after renewal or after a limit reduction. Dispatch determines billing period.

**Recommendation** — Define a durable send claim at the last authorized transition. Re-admit stale unsent reservations against current time, price, policy and all budgets. Release proven unsent holds during Ask waits. Keep ambiguous amounts held. Race renewal, cap reduction and response loss.

**Trade-off** — One more conditional check at dispatch. Conservative uncertainty can temporarily reduce funds.

## A28

**Trial priority does not quantify protected funds** · Medium · Resolve by Before recurring comparisons under caps  
Operator decision **Yes** · Blocks qualification of the affected behavior only.

[0095 L30](../../../docs/architecture/decisions/0095-engine-comparisons.md#capacity-and-cost) · [0095 L32](../../../docs/architecture/decisions/0095-engine-comparisons.md#capacity-and-cost) · [0083 L23](../../../docs/architecture/decisions/0083-budget-lifecycle.md#111--shared-ticket-allowance) · [0110 L43](../../../docs/architecture/decisions/0110-self-healing.md#visibility-and-resource-limits)

The comparison rule protects delivery resources. The shared allowance only warns about future mandatory work. A trial admitted now can consume funds needed for QA later.

**Recommendation** — Require an explicit surplus or trial allocation under each applicable hard limit. Skip with a reason if protection cannot be proved. Test a trial contending for the last useful QA allowance. Keep the normal warning-only approach for competing delivery stages.

**Trade-off** — Fewer comparisons near limits. No universal reservation for all future stages.

## A29

**Restoring a backup can undo a local stop** · High · Resolve by S8 restore acceptance  
Operator decision **Yes** · Blocks qualification of the affected behavior only.

[0024 L7](../../../docs/architecture/decisions/0024-run-cancellation.md#decision) · [0025 L7](../../../docs/architecture/decisions/0025-rediscovery-after-cancellation.md#decision) · [0115 L41](../../../docs/architecture/decisions/0115-live-operations.md#241--pause-dispatch) · [0120 L56](../../../docs/architecture/decisions/0120-storage-retention.md#274--cleanup-and-deletion) · [0123 L17](../../../docs/architecture/decisions/0123-disaster-recovery.md#288--isolated-recovery-mode) · [0123 L29](../../../docs/architecture/decisions/0123-disaster-recovery.md#290--workflow-resumption) · [0123 L33](../../../docs/architecture/decisions/0123-disaster-recovery.md#291--missed-schedules)

The design independently protects deletion and revocation and honors recorded pauses. A 10:00 backup may lack a 10:05 cancellation, exclusion or dispatch pause. No provider query can reconstruct a purely local stop before a 10:10 disk loss.

**Recommendation** — Recover stop decisions alongside revocations or hold the affected runs and schedules for explicit revalidation when continuity is unknown. Test restoring before each command, including a missed schedule. Require zero dispatch until resolved.

**Trade-off** — Operator review increases recovery time. A separately protected journal reduces manual work at higher operating cost.

## A30

**The last reconciliation scan must follow source isolation** · High · Resolve by Before activating a second host after data loss  
Operator decision **No** · Blocks qualification of the affected behavior only.

[0118 L35](../../../docs/architecture/decisions/0118-installation-lifecycle.md#260--installation-identity) · [0122 L33](../../../docs/architecture/decisions/0122-host-migration.md#285--single-active-host) · [0122 L35](../../../docs/architecture/decisions/0122-host-migration.md#285--single-active-host) · [0123 L15](../../../docs/architecture/decisions/0123-disaster-recovery.md#288--isolated-recovery-mode) · [0123 L21](../../../docs/architecture/decisions/0123-disaster-recovery.md#289--missing-external-history) · [0119 L29](../../../docs/architecture/decisions/0119-host-access.md#265--host-administration)

The move procedure fences the source before activation. Disaster recovery leaves the order relative to the last provider check implicit. A partitioned source can write after the destination’s scan but before isolation.

**Recommendation** — Apply the single-host rule to every restore. Verify source isolation, account for requests already in flight, repeat the final scan through that boundary and hold anything uncertain before activation. Simulate the original machine returning mid-scan. Keep inspection mode if isolation cannot be proved.

**Trade-off** — Longer downtime uses the accepted safety preference. No cluster consensus service is needed.

## A31

**Orphan cleanup can race reference acceptance** · Medium · Resolve by S4 before concurrent artifact cleanup  
Operator decision **No** · Blocks qualification of the affected behavior only.

[0120 L21](../../../docs/architecture/decisions/0120-storage-retention.md#271--artifact-integrity) · [0120 L23](../../../docs/architecture/decisions/0120-storage-retention.md#271--artifact-integrity) · [0041 L21](../../../docs/architecture/decisions/0041-controlled-result-acceptance.md#atomic-handoff) · [0121 L36](../../../docs/architecture/decisions/0121-backup-objectives.md#278--complete-recovery-sets) · [0128 L23](../../../docs/architecture/decisions/0128-application-persistence.md#319--concurrency) · [0125 L23](../../../docs/architecture/decisions/0125-operational-readiness.md#301--maintenance-scheduling)

An immutable object becomes visible before its reference commits. Grace and a final reference check alone cannot protect a suspended publisher. Cleanup can delete the file between verification and adoption.

**Recommendation** — Record a pending publication pin. Serialize adoption and cleanup claims in PostgreSQL. Reject adoption of objects claimed for deletion and reverify after recovery. Perform storage I/O outside transactions. In a race test, suspend publication beyond grace while cleanup and backup run.

**Trade-off** — Extra metadata and temporary orphan retention protect accepted evidence.

## A32

**Preview and real discovery need distinct effects** · Medium · Resolve by S3 demo and S6 final assertion  
Operator decision **No** · Blocks qualification of the affected behavior only.

[0112 L39](../../../docs/architecture/decisions/0112-console-navigation.md#220--guided-setup) · [0116 L25](../../../docs/architecture/decisions/0116-console-configuration.md#245--discovery-preview) · [0117 L45](../../../docs/architecture/decisions/0117-console-recovery.md#first-acceptance-walkthrough) · [0101 L9](../../../docs/architecture/decisions/0101-discovery-and-assessment-contracts.md#165--issue-finder) · [0132 L45](../../../docs/architecture/decisions/0132-acceptance-testing.md#five-ticket-acceptance-test) · [0132 L49](../../../docs/architecture/decisions/0132-acceptance-testing.md#five-ticket-acceptance-test) · [AgentForge L59](../../../AgentForge-Handoff.md#workflow-example-with-analysis-qa-publication-and-opt-in-pr-review)

The walkthrough moves directly from preview to analysis. Five returned tickets include one outside the assignment filter. A preview that advances a cursor can suppress real work, and a provider-side filter cannot explain unseen exclusions. The final assertion counts reassessments without specifying C’s corrected verdict.

**Recommendation** — Use a read-only preview with audit but no delivery cursor, deduplication or analysis. Explicitly start a scan. Return five in the authorized fixture query and exclude two locally. Never broaden live queries to reproduce counts. Give C an unambiguous answer with remaining work and assert one current ready result citing it.

**Trade-off** — A separate read costs time but catches a falsely successful reanalysis and unintended dispatch.

## A33

**Emergency pause needs an explicit trigger** · Medium · Resolve by S2 Gateway tests  
Operator decision **No** · Blocks qualification of the affected behavior only.

[0006 L16](../../../docs/architecture/decisions/0006-workflow-versioning.md#decision) · [0115 L39](../../../docs/architecture/decisions/0115-live-operations.md#241--pause-dispatch) · [0115 L41](../../../docs/architecture/decisions/0115-live-operations.md#241--pause-dispatch) · [0099 L35](../../../docs/architecture/decisions/0099-runtime-monitoring-and-recovery.md#159--operator-timeline)

Ordinary dispatch pause permits active work and monitoring. Emergency pause must also block further external actions. The listed controls do not identify how to invoke that stronger restriction. Operators could expect active external requests to stop under ordinary pause.

**Recommendation** — Expose a separately named emergency hold through the direct API and console. Persist scope, block new outbound work including reads, keep local supervision, record unresolved in-flight effects and reconcile when authorized. Test restart and overlapping holds. Clearing one must not clear another.

**Trade-off** — One extra control and a delay in external reconciliation during an emergency.

## A34

**Only the leading configuration receives repeat evidence** · Medium · Resolve by S8 admission of fallbacks or successors  
Operator decision **Yes** · Blocks qualification of the affected behavior only.

[0131 L27](../../../docs/architecture/decisions/0131-analyzer-qualification.md#338--qualification-criteria) · [0131 L33](../../../docs/architecture/decisions/0131-analyzer-qualification.md#339--fair-comparison) · [0131 L41](../../../docs/architecture/decisions/0131-analyzer-qualification.md#340--evaluation-cost) · [0077 L18](../../../docs/architecture/decisions/0077-intelligent-model-selection.md#responsibilities-and-handoff) · [0086 L24](../../../docs/architecture/decisions/0086-model-catalog.md#120--replace-within-a-family) · [0062 L27](../../../docs/architecture/decisions/0062-analyzer-execution.md#72--choose-a-model-from-evidence)

The initial plan repeats high-risk cases for one finalist. If it fails, another configuration may have 22 of 24 yet no repeat evidence. Eligibility for automatic switching is unclear.

**Recommendation** — Treat first-pass candidates as provisional. Require the same twelve additional trials before each configuration joins the delivery pool. Keep the original denominator and mandatory repeat failures separate. After the approved initial budget, pause for cost authorization or keep only one qualified configuration. Reject higher-priority regressions even if weighted scores improve.

**Trade-off** — Additional trials cost money. A smaller approved pool reduces outage resilience.

## A35

**One assembly and one context need module-level checks** · Medium · Resolve by During S1, extend each slice  
Operator decision **No** · Development can proceed.

[0127 L11](../../../docs/architecture/decisions/0127-solution-structure.md#311--production-projects) · [0127 L17](../../../docs/architecture/decisions/0127-solution-structure.md#312--vertical-slices) · [0128 L9](../../../docs/architecture/decisions/0128-application-persistence.md#317--schema-ownership) · [0041 L21](../../../docs/architecture/decisions/0041-controlled-result-acceptance.md#atomic-handoff) · [0130 L33](../../../docs/architecture/decisions/0130-integration-development.md#333--initial-knowledge-graph) · [AgentForge L23](../../../AgentForge-Handoff.md#architecture-baseline)

Project-level checks cannot catch cycles among modules compiled together or a handler modifying another schema. Catalog settings and derived repository relationships have adjacent ownership. No actual code cycle was observed.

**Recommendation** — Record writers and allowed calls per slice. Projects owns configured mappings, Knowledge owns derived claims, Runs coordinates the transaction, Access owns grants. Keep the context in infrastructure. Test forbidden namespace dependencies, cycles, direct SDK calls and foreign writes with negative examples.

**Trade-off** — One small table and tests to maintain. Avoid a project per module or generic repository.

## A36

**A partial scan needs a complete acceptance unit** · Medium · Resolve by S3 incremental discovery  
Operator decision **No** · Blocks qualification of the affected behavior only.

[0101 L9](../../../docs/architecture/decisions/0101-discovery-and-assessment-contracts.md#165--issue-finder) · [0103 L9](../../../docs/architecture/decisions/0103-agent-communication.md#173--message-types) · [0105 L45](../../../docs/architecture/decisions/0105-contract-validation.md#acceptance-examples) · [0041 L7](../../../docs/architecture/decisions/0041-controlled-result-acceptance.md#decision) · [0130 L29](../../../docs/architecture/decisions/0130-integration-development.md#332--incremental-discovery)

Verified candidates may advance from an incomplete scan. Partial output can never advance. Without distinguishing scan and record completion, a timeout can suppress valid work or advance an unsafe cursor.

**Recommendation** — Make each validated ticket or page a completed operation. Atomically persist its accepted records, safe cursor and pending handoffs. Keep the parent incomplete until exhausted. Test a page-three timeout, crash after page two and cursor expiry with an overlapping rescan.

**Trade-off** — More granular receipts allow independent ticket progress.

## A37

**The five-ticket pass can miss required pilot behavior** · Medium · Resolve by Before finalizing S3–S7 acceptance  
Operator decision **No** · Blocks qualification of the affected behavior only.

[0126 L21](../../../docs/architecture/decisions/0126-read-only-pilot.md#307--initial-agents) · [0126 L27](../../../docs/architecture/decisions/0126-read-only-pilot.md#308--seed-configuration) · [0126 L33](../../../docs/architecture/decisions/0126-read-only-pilot.md#309--direct-administration-and-chat-timing) · [0126 L53](../../../docs/architecture/decisions/0126-read-only-pilot.md#build-order) · [0132 L45](../../../docs/architecture/decisions/0132-acceptance-testing.md#five-ticket-acceptance-test) · [0101 L18](../../../docs/architecture/decisions/0101-discovery-and-assessment-contracts.md#166--two-independently-configured-agents) · [0125 L49](../../../docs/architecture/decisions/0125-operational-readiness.md#delivery-order)

The central regression is intentionally narrow. Named slice demos can pass without a second-project isolation check, separate pre-assignment demonstration, explicit eligible activation or visible storage health.

**Recommendation** — Add companion acceptance cases. Repeat overlapping scans in isolated projects, compare advisory readiness with an independent Analyzer, activate and reject read-only drafts through direct controls, then restore a portable waiting run with health visible. Keep the central regression focused.

**Trade-off** — More fixtures and a small browser suite. These are existing obligations.

## A38

**Milestone promotion needs an evidence rule** · Medium · Resolve by Before M1 sign-off and automatic milestone transitions  
Operator decision **Yes** · Blocks qualification of the affected behavior only.

[0126 L39](../../../docs/architecture/decisions/0126-read-only-pilot.md#310--qualification-evidence) · [0126 L54](../../../docs/architecture/decisions/0126-read-only-pilot.md#build-order) · [0131 L9](../../../docs/architecture/decisions/0131-analyzer-qualification.md#335--initial-runtime-and-providers) · [0133 L17](../../../docs/architecture/decisions/0133-delivery-milestones.md#348--check-frequency) · [0133 L33](../../../docs/architecture/decisions/0133-delivery-milestones.md#351--on-demand-implementation) · [0133 L45](../../../docs/architecture/decisions/0133-delivery-milestones.md#352--milestone-progression) · [0133 L50](../../../docs/architecture/decisions/0133-delivery-milestones.md#352--milestone-progression)

A missing account blocks only its route. The documents require a live demonstration but do not define how partial qualifications aggregate for automatic advancement. Later optimization and extension exits are broad. A green simulation could be misread as a platform-wide release.

**Recommendation** — Require the local suite plus one scoped, authorized live tracker and repository path and one qualified native Analyzer for M1. Support both native adapters, record untested routes and keep them disabled. Declare capability-specific exit evidence for each later milestone before starting it. Keep installation and privilege approvals separate.

**Trade-off** — Narrow qualification avoids waiting for unused accounts but cannot support claims about them.

## A39

**The development coordinator has no durable recovery contract** · High · Resolve by Before autonomous development  
Operator decision **Yes** · Blocks qualification of the affected behavior only.

[AgentForge L215](../../../AgentForge-Handoff.md#what-remains-to-settle) · [0133 L25](../../../docs/architecture/decisions/0133-delivery-milestones.md#350--definition-of-done) · [0018 L7](../../../docs/architecture/decisions/0018-hybrid-checkpointing.md#decision) · [0127 L39](../../../docs/architecture/decisions/0127-solution-structure.md#316--fictional-data)

Product checkpointing and the contributor definition of done do not govern the process building AgentForge. A fresh checkout currently lacks the ADRs. A replacement coordinator could duplicate a change, lose a wait or accept another revision’s tests.

**Recommendation** — Adopt the [proposed development protocol](autonomous-development-readiness.md) before delegation. Require an available source manifest, exclusive claims, independent evidence, bounded repair and durable advancement. Kill and restore the coordinator across each consequential boundary in a fictional rehearsal.

**Trade-off** — Requires a small amount of persistent coordination and explicit authority. Supervised development can proceed without it.

## A40

**Two connections can obscure one delivery owner** · High · Resolve by S3 canonical ticket identity  
Operator decision **Yes** · Blocks qualification of the affected behavior only.

[0045 L9](../../../docs/architecture/decisions/0045-incremental-discovery.md#decision) · [0026 L21](../../../docs/architecture/decisions/0026-workflow-exclusivity.md#selection-and-handoff) · [0130 L27](../../../docs/architecture/decisions/0130-integration-development.md#332--incremental-discovery) · [0109 L13](../../../docs/architecture/decisions/0109-agent-memory.md#204--project-boundaries) · [0083 L7](../../../docs/architecture/decisions/0083-budget-lifecycle.md#107--ticket-and-execution-lifetimes) · [0126 L27](../../../docs/architecture/decisions/0126-read-only-pilot.md#308--seed-configuration)

Stable provider IDs and per-project state are both required. Two projects using different connections can discover the same underlying ticket. Keying on connection alone risks two deliveries and budgets. Display keys alone risk merging unrelated tickets.

**Recommendation** — Use verified tracker instance and immutable provider ticket ID for exclusive ownership and lifetime spend. Keep projects, evidence, grants and discovery receipts isolated. Hold ambiguous aliases. Race two connections to one ticket and two unrelated instances using the same visible key.

**Trade-off** — Requires adapter identity mapping and a safe explanation for cross-project contention. A simpler pilot can prohibit overlapping mappings.

## A41

**A permitted push may start an unapproved deployment** · High · Resolve by M4 before enabling repository writes  
Operator decision **No** · Blocks qualification of the affected behavior only.

[0037 L50](../../../docs/architecture/decisions/0037-publication-strategies.md#consequences) · [0069 L24](../../../docs/architecture/decisions/0069-action-based-permissions.md#enforcement-and-example) · [0040 L11](../../../docs/architecture/decisions/0040-unified-pr-agent.md#decision) · [0133 L41](../../../docs/architecture/decisions/0133-delivery-milestones.md#352--milestone-progression)

The architecture acknowledges external triggers and denies unscoped effects. It gives no repository qualification test for downstream automation. A feature push or draft could activate a privileged workflow even with merge and deployment disabled in AgentForge.

**Recommendation** — Require evidence of protected CI and deployment boundaries for the ref and event. Requalify material workflow or trigger changes. Hold affected publication where effects cannot be bounded. Test a changed pipeline and inherited release trigger in isolation. See [CI behavior](consistency-matrix.md#technology-checks).

**Trade-off** — Some repositories require host-side protection or manual delivery. The Gateway cannot govern a provider’s downstream jobs on its own.
