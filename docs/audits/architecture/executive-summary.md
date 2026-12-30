# Executive summary

[Audit home](README.md) · [All findings](findings.md) · [Readiness by slice](implementation-readiness.md)

**Proceed to local backlog design. Keep the first implementation supervised.** The proposed architecture is feasible enough to test through the fictional S1 path. The main uncertainty lies where responsibilities cross boundaries. A stored command can have a different status from a workflow message. An eligible provider account can lack authority for a particular action. A complete database backup can be missing the operator’s last stop decision.

## Independent verdicts

| Decision | Verdict | Basis |
|---|---|---|
| Create the backlog | **Ready** | No missing decision blocks decomposition. Keep unresolved policy choices visible as gates on affected work. The estimate for later slices should follow S1 measurements. |
| Start S1 | **Ready with conditions** | No pre-coding architectural blocker. Resolve dispatch acknowledgement semantics within S1 and test closure, duplicate resume, a worker crash and lost notification. Establish the first ownership tests. |
| Complete M1 | **Ready with conditions** | The plan supports a bounded pilot. Qualification requires working direct controls, safe evidence, recovery and one proven live scope alongside simulated acceptance. None of that has run. |
| Autonomous M1–M7 | **Not ready** | Source availability, durable coordinator ownership, bounded repair, independent validation, restart recovery and exit criteria are unproven. A product workflow cannot serve as evidence that its own development is controlled. |

## Scale and priorities

The review covered **137 source documents including 132 ADRs**. The consolidated register has **41 findings** — 0 Critical, 19 High, 21 Medium, 1 Low and 0 Observation. Counts reflect distinct design questions and test gaps after deduplication. High severity includes later and optional features. No demonstrated fundamental infeasibility or unavoidable authority violation warrants Critical. Missing safeguards must be proved before exposing the corresponding operation.

| Priority | Failure to prevent | Recommended order |
|---|---|---|
| S1 | Processing a duplicate start after engine closure or losing the outcome of a resume | A01, A35. Reuse transactional records and test failure windows first. |
| S2–S4 | A background scan inherits operator access, the same ticket gains two owners, or an offline view retains restricted content | A02–A06, A33, A40. Define actors, grants and canonical identity. Test isolation before live reads. |
| S5–S8 | An initial model cannot enter evaluation, an override inherits invalid evidence or a backup silently restarts cancelled work | A18, A25, A29, A34, A38. Prove a complete simulated path and a separate supervised live path. |
| M2–M4 | A repository is edited without admission, a dependency waits on its own release, or a stale approval advances a changed PR | A09, A21–A23, A41. Check dependencies before edits and each host action before enabling it. |
| Recovery and autonomy | A second host races reconciliation or a replacement coordinator trusts stale evidence | A30, A38–A39. Fence the former owner, validate the current state and record one next step. |

## Strengths to preserve

- One modular application, isolated workers, durable Temporal waits and PostgreSQL business decisions. No additional distributed service is justified.
- Explicit separation of execution, verdict, acceptance and progression. Current evidence, source permissions and scope survive agent and model changes.
- Independent optional delivery stages, revision-specific verification, one Implementer and bounded correction with human arbitration.
- Direct controls without model access, simulated acceptance separate from live qualification, default-denied authority and a separately reconciled write ledger.
- A pilot that can be narrowed by configuration. Delay open-ended routing, specialized indexing, broad comparisons, chat and unattended infrastructure until their evidence gates. Keep the M1 direct tools and security tests.

## Operator decisions

All 20 choices below and the remaining engineering recommendations were accepted after the audit. [ADR 0134](../../architecture/decisions/0134-architecture-audit-resolutions.md) records the decisions. Statistical starting values still need calibration before automatic promotion.

| Finding | Needed by | Question | Recommended default |
|---|---|---|---|
| [A02](findings.md#a02) | S2 | Who may initiate background work? | Use separate deterministic registered identities with explicit grants. Operator connection tests use scoped operator authority. |
| [A04](findings.md#a04) | S2 | How long is Allow once usable? | Start with 30 minutes from approval, bound to one intent. Preserve run-scoped read duration. |
| [A06](findings.md#a06) | S3 | Which discovery conditions remain binding? | Hold reassigned or completed work for reassessment. Keep entry-only filters distinct. |
| [A40](findings.md#a40) | S3 | How should overlapping projects share ownership? | One owner and balance per verified tracker instance and immutable ticket ID. Isolate access by project. |
| [A05](findings.md#a05) | S4–S5 | What remains available after disconnection or revocation? | Mask restricted views while fully offline. Fence and stop dependent sessions on revocation. |
| [A14](findings.md#a14) | S6 | Can a sole author confirm a new instruction immediately? | Keep the objection clock unless a defined exception applies. Hold uncertain chronology for targeted resolution. |
| [A18](findings.md#a18) | S7 | Which overrides invalidate qualification? | Retest behavior-changing overrides. Reuse evidence within tested bounds. |
| [A29](findings.md#a29) | S8 | What if a backup cannot prove recent local stops? | Require explicit revalidation before affected runs or schedules resume. |
| [A34](findings.md#a34) | S8 | Which model configurations receive repeat testing? | Repeat high-risk cases for every admitted configuration. Start with one if costs constrain testing. |
| [A38](findings.md#a38) | M1 exit | What evidence permits automatic milestone progression? | Require all local gates and at least one scoped live tracker, repository and qualified native analysis path. Predeclare later exits. |
| [A15](findings.md#a15) | M2 | What if direct investigation finds no work? | Confirm locally or reassess from target evidence. Create no artificial change. |
| [A23](findings.md#a23) | M2–M4 | What if verification requires a release blocked by this ticket? | Use a valid local candidate where allowed. Otherwise hold for an approved split. |
| [A16](findings.md#a16) | M3 | Who receives standalone review findings? | End with an operator report. Require separate authorization for remediation. |
| [A10](findings.md#a10) | M4 | Who handles a PR after takeover? | Transfer monitoring and cancellation responsibility with provenance. Reauthorize each operation. |
| [A12](findings.md#a12) | M4 | Which publication destinations are permitted? | Require explicit audience compatibility for commits and text. Hold unknowns. |
| [A11](findings.md#a11) | Before active migration | When may a running definition change? | Allow only at confirmed quiescent boundaries initially. |
| [A26](findings.md#a26) | Before ticket caps | Which cap governs concurrent workflows? | Use one lifetime balance, a project ceiling before selection and the strictest applicable cap. |
| [A28](findings.md#a28) | Before recurring trials | How much may evaluation consume? | Use explicitly protected surplus only. Skip when funds cannot be shown available. |
| [A19](findings.md#a19) | M6 | When may improvement promote or roll back automatically? | Stay manual until paired evidence, uncertainty, monitoring and rollback thresholds are approved per target. |
| [A39](findings.md#a39) | Before autonomy | What may the development coordinator do? | Approve bounded scope, claims, independent evidence, repair limits and restart drills. Separate external permissions. |

Provider selection, live prices, installed versions, recovery tooling and host capacity require experiments. No operator vote can substitute for that evidence. The [technical checks](consistency-matrix.md#technology-checks) identify the specific external assumptions.
