# ADR 0134 — Architecture audit resolutions

**Status** — Accepted. Discussion decisions 353–361.

The [architecture audit](../../audits/architecture/README.md) found that the existing boundaries are workable, but several handoffs could lose authority, duplicate work or accept stale evidence. Adopt the recommended resolution for each of the 41 findings. Each link below leads to the evidence, failure example, trade-off and verification guidance. These decisions govern the specific cases they refine. Other accepted rules remain in force. Each amended ADR lists its changes under **Later amendments**.

**Later amendments to this record**

- [0135](0135-requirement-authority.md) · Adds who may settle a requirement to A14.
- [0139](0139-sandbox-supervisor.md) · Defines the supervisor in A07 and allows read-only native work to be fenced.
- [0140](0140-console-session.md) · Adds a mandatory console session to A03.
- [0143](0143-evidence-thresholds.md) · Removes the Automatic mode that A19 prepared for.
- [0144](0144-first-milestone-scope.md) · Reduces the M1 evidence in A32, A34, A37 and A38.

The findings describe the original snapshot. Acceptance settles design direction. An affected capability still needs evidence before enablement. Neither a recommendation nor its acceptance grants credentials, spending, publishing, deployment or autonomous execution authority.

## 353 — Durable execution and module ownership

- [A35](../../audits/architecture/findings.md#a35) · Keep the four projects and one application context. Projects owns configured mappings, Knowledge owns derived claims, Runs coordinates acceptance and Access owns grants. Keep persistence in infrastructure. Test module dependencies, cycles, connector access and writes across ownership boundaries.
- [A01](../../audits/architecture/findings.md#a01) · In S1 use a stable workflow ID per business run and reject duplicate starts. In PostgreSQL scope each command key to the installation, actor and operation. Keep a payload fingerprint, expected wait revision and disposition. A transport acknowledgement can end send retries. Reconcile until applied, rejected or superseded. Consult durable records even after engine history expires.
- [A07](../../audits/architecture/findings.md#a07) · Only one worker may change a given reservation generation from reserved to running. Register waits atomically or recheck after registration. Before releasing a claim whose launch is uncertain, require [supervisor evidence](0139-sandbox-supervisor.md) for sandbox work or a committed ownership change for read-only native work.
- [A08](../../audits/architecture/findings.md#a08) · Coalesce unchanged observations outside the ticket history. At a tested history threshold, drain handlers and continue as new with references to the business run, versions, deadlines, pending decisions and duplicate protection.
- [A09](../../audits/architecture/findings.md#a09) · Keep additional repositories read-only until the full scope passes authorization, impact and atomic capacity checks. On contention checkpoint, confirm safe stop, release slots and queue the whole set without losing ticket ownership.
- [A11](../../audits/architecture/findings.md#a11) · For selected workflow definition migrations, require a quiescent boundary. Stop dispatch, fence earlier messages, settle effects and revalidate before switching versions atomically. Keep platform upgrade compatibility separate.

**S1 proof.** The operator submits a keyed start. The API commits a receipt and dispatch intent. A worker starts the fictional workflow, which waits for a resume. After a worker restart the operator resumes it. Lose the acknowledgement and deliver the same command again after closure. The console must show one business completion and the original disposition. Reject a different payload under the same key.

## 354 — Authority and intervention

- [A02](../../audits/architecture/findings.md#a02) · Use scoped operator authority for explicit connection checks. Give catalog refresh, repository scanning and monitoring separate deterministic registered identities with explicit grants, scoped operations, runs, attempts and audit. Apply Ask, Deny, expiry and revocation. Recheck each consumer independently. Keep operator credentials in the connector.
- [A03](../../audits/architecture/findings.md#a03) · Restrict hosts and origins, require antiforgery protection for mutations, validate WebSocket origins separately and render retrieved evidence inert. Test local and SSH-forwarded access.
- [A04](../../audits/architecture/findings.md#a04) · Default **Allow once** to 30 configurable minutes from approval. Claim it atomically at dispatch for one immutable operation and intent. Redelivery returns the recorded disposition. Recheck every provider retry, reconcile uncertainty first and obtain fresh approval after expiry. Check permitted reuse of stored evidence separately from a new fetch. Preserve the 72-hour pending Ask clock and end-of-run expiry of run-scoped reads.
- [A05](../../audits/architecture/findings.md#a05) · On committed revocation block new uses, identify dependent sessions and derived data, stop or isolate affected execution and retain slots until safe. Prevent unauthorized results from advancing. Resume with authorized inputs only. This narrows [D251](0117-console-recovery.md#251--live-updates). Keep polling while HTTP works. On full disconnection or tab restoration mask restricted content until reauthorized, purge denied caches and retain safe status only. Already disclosed information cannot be recalled.
- [A33](../../audits/architecture/findings.md#a33) · Expose a persistent emergency hold in the direct API and console. Unlike ordinary dispatch pause it blocks new external actions including reads. Continue local supervision, record in-flight uncertainty and reconcile when permitted. Clearing one hold leaves other holds intact.

## 355 — Discovery, evidence and clarification

- [A40](../../audits/architecture/findings.md#a40) · Key exclusive ownership and lifetime spend by verified tracker instance and immutable ticket ID across connections. Keep project grants, evidence and discovery records isolated. Hold uncertain aliases without disclosing another project’s evidence.
- [A06](../../audits/architecture/findings.md#a06) · Separate entry-only filters from continuing eligibility. Default assignment and open status to continuing. Refresh by stable ID at affected gates. Hold on loss or uncertainty and offer reassessment or cancellation. Absence from a query alone proves neither.
- [A32](../../audits/architecture/findings.md#a32) · Preview performs authorized reads and records its audit without advancing production cursors, deduplication or analysis. Require an explicit run or enabled trigger. The fixture returns five authorized tickets and excludes two locally. After the operator's answer C must produce one refreshed ready result citing it. Do not broaden live queries to match fixture counts.
- [A36](../../audits/architecture/findings.md#a36) · Accept a validated ticket or page as a complete operation. Commit accepted records, safe cursor and handoffs together. Keep the parent scan incomplete until exhausted. Resume from safe progress after failure.
- [A13](../../audits/architecture/findings.md#a13) · Apply the denial wait in [D71](0062-analyzer-execution.md#71--bound-recovery) only to required prerequisites under the effective evidence policy. Reassess optional gaps and disclose them. Never retry a denial on a timer.
- [A14](../../audits/architecture/findings.md#a14) · A solitary unsolicited instruction starts the objection clock. It does not itself establish unanimous early confirmation. Preserve immediate exceptions, definitive answers, explicit agreement and dispute holds. Use the latest trustworthy edit when meaning history is unavailable. Hold only affected decisions when timing or original participation cannot be established, pending recorded resolution.

## 356 — Delivery and ownership

- [A15](../../audits/architecture/findings.md#a15) · On the direct path the Implementer may demonstrate that every requirement is already met on the assigned targets. Return that planning evidence for operator confirmation of local completion or reassessment. No synthetic Analyzer verdict, edit, publication or tracker closure follows.
- [A16](../../audits/architecture/findings.md#a16) · End standalone review by giving the operator a report. A correction requires an authorized delivery assignment. Posting is separately controlled. Delivery findings still require individual Implementer assessment.
- [A23](../../audits/architecture/findings.md#a23) · Detect release prerequisites that block their own publication during planning. Use reproducible local candidates only where the check allows and reverify released versions when required. Otherwise hold and propose an explicit split at a safe release boundary.
- [A24](../../audits/architecture/findings.md#a24) · Freeze each implementation batch at its first durable dispatch. Include compatible changes confirmed while awaiting capacity, retain identity across retries and collect later arrivals separately. This settles the [earlier cutoff proposal](0007-evidence-and-rework.md#implementation-batch-cutoff) alongside [D178](0104-reliable-handoffs.md#178--rework-across-sources). Reject a required Analyzer gate without a producer. The broader editor rule for arbitrary skipped producers remains proposed. The Implementer prepares alternatives and only the authorized PR Agent publishes them, including in the [thread example](0049-review-thread-resolution.md). Merge execution remains [deferred](0052-pr-merge-automation.md#current-scope). Use milestone order for delivery.
- [A10](../../audits/architecture/findings.md#a10) · Transfer the owned PR set atomically on takeover, retaining original publisher attribution. Include inherited PRs in monitoring and cancellation. Exclude evidence-only PRs. After dispatch stops, require a separately authorized cancellation operation and report unsupported host actions.

## 357 — Publication safety

- [A12](../../audits/architecture/findings.md#a12) · Require compatible source restrictions and destination audiences. Screen all outgoing commits, files and text for restricted material and secrets. Bind approved content and destination to ledger intent. Hold unknown disclosure scope.
- [A20](../../audits/architecture/findings.md#a20) · Match incoming discussion events against provider IDs, revisions and pending ledger intents before attributing human authority. Keep machine echoes as evidence, assess later human edits separately and hold consequential uncertainty.
- [A21](../../audits/architecture/findings.md#a21) · For exact-revision operations require atomic provider preconditions or equivalent enforceable exclusion. Test an intervening change. Leave unsupported operations manual, preserve history and reconcile uncertain outcomes independently.
- [A22](../../audits/architecture/findings.md#a22) · Bind checks to trusted producer, job, event, tested head or merge tree, relevant target, run and authoritative attempt. Refresh on reordered events and hold ambiguous evidence.
- [A41](../../audits/architecture/findings.md#a41) · Qualify downstream CI and deployment effects for each ref and event before publication. Requalify changes to pipelines and triggers. Hold publication if the permitted effects cannot be bounded.

## 358 — Evaluation and promotion

- [A17](../../audits/architecture/findings.md#a17) · Freeze a shared authorized baseline. Isolate each trial’s knowledge and memory changes. Preserve costs, audit and evaluation records. Independently reverify discoveries before operational reuse.
- [A18](../../audits/architecture/findings.md#a18) · Version the effective model, effort, prompt, skills, contract and tool policy. Distinguish cosmetic overrides and tested ranges from behavioral changes needing affected safety cases. Keep untested combinations evaluation-only. Ordinary ticket content remains evidence.
- [A25](../../audits/architecture/findings.md#a25) · Permit initial supervised evaluation from an empty delivery pool. Use a frozen shortlist with versioned reference ranges and explicit missing measures. Preserve entitlement, disclosure, capability, spending and configured quality requirements. Missing optional ranking evidence may be disclosed. Never bypass an unproven mandatory threshold. Require qualification before delivery.
- [A34](../../audits/architecture/findings.md#a34) · Treat first-pass successes as provisional. Repeat each of six high-risk cases twice more for **every** configuration before admitting it, including fallbacks. Keep the 22-of-24 rule and mandatory repeat failures distinct. Reject higher-priority regressions. Repeat the four [adversarial cases](0137-untrusted-content.md#367--adversarial-benchmark-cases) as well. M1 qualifies one configuration with 28 first-pass assignments and 20 repeats. Each further configuration needs its own.
- [A19](../../audits/architecture/findings.md#a19) · Keep self-healing disabled by default and Manual approval when enabled. [Decision 380](0143-evidence-thresholds.md#380--self-healing-keeps-manual-approval) removes Automatic mode, so its promotion and rollback thresholds no longer apply. Suspend on mandatory safety failure. The operator rolls back confirmed material regressions, only to compatible versions.

## 359 — Spending controls

- [A26](../../audits/architecture/findings.md#a26) · Keep one balance for the canonical ticket. Use a project ceiling before workflow selection and the strictest applicable enabled ceiling thereafter. Require an audited increase to relax it. Retain permitted minimal lifetime totals after detail expires or hold unknown exposure. Hard limits remain disabled by default.
- [A27](../../audits/architecture/findings.md#a27) · At the last authorized send transition persist a claim bound to the request, period, price, policy and budgets. Re-admit stale unsent reservations. Release confirmed unsent amounts during approval waits. Preserve uncertain charges for reconciliation.
- [A28](../../audits/architecture/findings.md#a28) · Under hard limits allow recurring trials only from explicit surplus or trial allocations protecting delivery in every relevant scope. Skip and explain when protection is uncertain. Keep the ordinary warning rule for competition between delivery stages.

## 360 — Recovery and artifact integrity

- [A29](../../audits/architecture/findings.md#a29) · Recover cancellations, rediscovery exclusions and dispatch pauses alongside revocations. If continuity is uncertain, hold affected runs and schedules for explicit revalidation before any dispatch, including catch-up.
- [A30](../../audits/architecture/findings.md#a30) · On a second-host restore prove the original host cannot act before final reconciliation. Account for requests in flight and repeat provider scans through the isolation boundary. If isolation is unproven stay in inspection mode. Preserve explicit activation and holds on uncertain operations.
- [A31](../../audits/architecture/findings.md#a31) · Pin pending artifacts before adoption. Serialize reference acceptance and cleanup claims in PostgreSQL, reject adoption of an object claimed for deletion and reverify after recovery. Keep external I/O outside transactions. Test publication stalled beyond grace while cleanup and backup run.

## 361 — Milestone evidence and autonomous development

- [A37](../../audits/architecture/findings.md#a37) · Supplement the five-ticket regression with two-project isolation, independent Analyzer execution, visible storage health and portable restore. Overlapping schedules, advisory readiness and draft activation move to [follow-up work](0144-first-milestone-scope.md#follow-up-work).
- [A38](../../audits/architecture/findings.md#a38) · M1 exit requires the local suite, a scoped authorized live tracker and repository path and one qualified native Analyzer. Support one native provider adapter. The second is follow-up F5. Report other routes separately and keep unqualified ones disabled. Declare each subsequent milestone’s required evidence before starting it. Installation and privilege changes require separate authority.
- [A39](../../audits/architecture/findings.md#a39) · Adopt the [development coordinator protocol](../../audits/architecture/autonomous-development-readiness.md) as a requirement for future autonomy. Verify the source manifest including untracked inputs, enforce exclusive claims and independent evidence, bound repairs, persist advancement and rehearse interruption and recovery with fictional work before delegation. Advance automatically only within authorized scope after current integrated evidence passes. Keep supervised development available independently.

## Consequences

The initial work remains a credential-free S1 run. More checks are needed at later boundaries, especially for cross-project ownership, model qualification, publication and recovery. Some host actions will remain manual. Use the [slice and milestone demonstrations](../../audits/architecture/implementation-readiness.md) to plan verification. The audit's slice plan predates [ADR 0144](0144-first-milestone-scope.md), which governs M1 scope and order. The next planning step is a local milestone dependency map and a detailed M1 backlog. Estimate subsequent work from S1 measurements.
