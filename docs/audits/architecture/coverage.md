# Source coverage and review log

[Audit home](README.md) · [Findings](findings.md) · [Authority matrix](consistency-matrix.md)

## Inventory and provenance

**137 Markdown sources reviewed** — 132 ADRs, two additional documents under the architecture directory and three root documents. The architecture directory alone contains 134 files. The nine audit outputs, request attachment and license are outside the source count. No product source tree or test harness was present. See the [snapshot fingerprint](README.md#snapshot).

| Document | Discussion scope | Primary | Milestone | Status | Related findings |
|---|---|---|---|---|---|
| [Contributor instructions](../../../AGENTS.md) | Standing directions | R01 | All | Complete | A24, A35, A39 |
| [Handoff](../../../AgentForge-Handoff.md) | Baseline, roles, roadmap and remaining questions | R01 | All | Complete | A02, A05, A24, A32, A35, A39 |
| [Project introduction](../../../README.md) | Product intent only | R01 | All | Complete | — |
| [Overview](../../architecture/overview.md) | Cross-cutting narrative and decision indexes through 352 | R01 + lead | All | Complete | A01, A06, A24, A27, A32, A38 |
| [Agent definitions review](../../architecture/agent-definitions-review.md) | Historical 185–214 | R04 | M1–M6 | Complete, superseded | A17–A19 as context only |

## Numbering and status

**After the audited snapshot** — [0032](../../architecture/decisions/0032-reserved.md) now explicitly reserves the missing record and discussion position. [0134](../../architecture/decisions/0134-architecture-audit-resolutions.md) records decisions 353–361 for A01–A41. The current directory has 134 numbered files, 133 containing accepted decisions and one reservation. The original 132-record review follows.

- Filenames and title IDs agree for 0001–0031 and 0033–0133. All 132 records contain accepted decisions. Some also contain proposals or future-only choices. The scanned working tree and available Git history give no record numbered 0032, surviving reference to it or deletion commit. Git history contains no version of the untracked architecture directory. The revised 0031 explicitly retires parallel delivery Implementers. 0033 addresses fresh phase sessions. **The exact subject or reason for removing 32 cannot be proven here.** No dependency was found on it. Do not invent or renumber a record.
- An asterisk in the table marks **57 inferred early discussion slots** from ADR numbers 1–31 and 33–58. These earlier files do not separately certify the original discussion numbering. From 0059 onward there are **294 directly mapped discussion numbers, 59 through 352, each once** as a primary decision. Thus 351 positions are accounted for under the early-number convention. This is not a claim of 351 independently attested acceptances.
- For that later range, checked numbered sections and status declarations, including D91–92 in 0073. Compared the overview’s tabular entries for 272 numbers, narrative D85–100 and the linked execution decisions D130–135. Split mappings in 0084–0085 and 0087 are intentional. D115 and D127 belong to entitlements. D128–129 belong to benchmark evidence. References to earlier decisions do not reassign them.
- The overview links every ADR except 0001 directly. It describes the default and links 0059, which in turn cites 0001. The instructions and handoff also preserve that policy. This indirect path is sufficient. See [supersession and open scope](consistency-matrix.md#supersession-and-open-scope) for historical constraints, chat and merge.
- Before adding the audit, the local check resolved **897 internal Markdown links**, including **61 heading fragments**, and checked **188 explicit ADR-number occurrences** against filenames. It compared numeric link labels with targets, normalized heading slugs, checked duplicate suffixes and searched for reference-style links. No unresolved local link, anchor or named ADR was found. This was static validation, without rendering on a Git host.

## Reviewer assignments

Twelve fresh-context specialists worked in successive waves with up to three active specialists. Each reviewed the instructions, handoff, overview, primary records and relevant overlaps. The lead checked the full inventory, cross-references, high-impact evidence, scenarios and external sources. Primary assignments partition all 132 ADRs. Primary ownership does not limit cross-review.

| Primary reviewer and area | ADRs | Count | Review |
|---|---|---:|---|
| R01 · System boundaries | 127 | 1 | Complete |
| R02 · Orchestration | 2–6, 17, 20–22, 25–30, 45–47 | 18 | Complete |
| R03 · Temporal and execution | 18, 23–24, 41–42, 99, 104 | 7 | Complete |
| R04 · Agents and contracts | 11, 43–44, 100, 102–103, 105–111 | 13 | Complete |
| R05 · Requirements and knowledge | 1, 8–10, 56–66, 101 | 16 | Complete |
| R06 · Implementation and delivery | 7, 12–16, 19, 31, 33–40, 48–54 | 23 | Complete |
| R07 · Defensive security | 67–76, 90, 97–98, 119 | 14 | Complete |
| R08 · Models and cost | 77–89, 91–96 | 19 | Complete |
| R09 · Persistence and recovery | 118, 120–125, 128 | 8 | Complete |
| R10 · Console and operator | 112–117, 129 | 7 | Complete |
| R11 · Testing and verification | 55, 130–132 | 4 | Complete |
| R12 · Delivery strategy and autonomy | 126, 133 | 2 | Complete |

Cross-checks included background operations across R01/R02/R05/R07, confirmation and direct delivery across R04/R05/R06, takeover and recovery across R02/R03/R09, model qualification across R08/R11, and pilot gates across R10/R11/R12.

Two additional fresh reviewers challenged the consolidated register and matrix. The execution and security review narrowed the S1 claim to acceptance behavior, distinguished consent from redelivery, and identified downstream publication triggers. The contracts and evaluation review identified cross-connection ticket identity, protected mandatory model thresholds and separated accepted Analyzer activation checks from the broader proposal. Both challenged the initial runner evidence. The lead replaced CLI examples with the D138 interfaces and checked the official references. These reviewers challenged the synthesis, not the final file formatting.

## Record-level matrix

Milestones indicate where the policy matters most, not an extra delivery commitment. Each linked title gives the exact document. Related IDs identify direct register citations. A dash means no direct finding cites that document. The record still contributes to the design review.

| Record and document | Discussion | Primary | Application | Review | Related IDs |
|---|---|---|---|---|---|
| [0001 — Best-effort implementation readiness](../../../docs/architecture/decisions/0001-best-effort-readiness.md) | 1* | R05 | M1 | Complete | — |
| [0002 — Configurable workflow progression](../../../docs/architecture/decisions/0002-stage-progression.md) | 2* | R02 | M1–M4 | Complete | [A24](findings.md#a24) |
| [0003 — Two core delivery agents](../../../docs/architecture/decisions/0003-core-delivery-agents.md) | 3* | R02 | M1–M4 | Complete | [A06](findings.md#a06), [A15](findings.md#a15), [A16](findings.md#a16) |
| [0004 — Orchestration per workflow](../../../docs/architecture/decisions/0004-workflow-orchestration.md) | 4* | R02 | M1, M6 | Complete | — |
| [0005 — Orchestration policy](../../../docs/architecture/decisions/0005-orchestration-policy.md) | 5* | R02 | M1, M6 | Complete | [A16](findings.md#a16) |
| [0006 — Workflow versions and selective migration](../../../docs/architecture/decisions/0006-workflow-versioning.md) | 6* | R02 | M1 | Complete | [A05](findings.md#a05), [A11](findings.md#a11), [A33](findings.md#a33) |
| [0007 — Evidence changes, interruption and batched rework](../../../docs/architecture/decisions/0007-evidence-and-rework.md) | 7* | R06 | M2 | Complete | [A24](findings.md#a24) |
| [0008 — When a comment establishes a requirement](../../../docs/architecture/decisions/0008-requirement-comments.md) | 8* | R05 | M1 | Complete | [A14](findings.md#a14), [A20](findings.md#a20) |
| [0009 — Participant discovery and working calendars](../../../docs/architecture/decisions/0009-participants-and-calendars.md) | 9* | R05 | M1 | Complete | [A14](findings.md#a14) |
| [0010 — Active participants in an objection period](../../../docs/architecture/decisions/0010-active-participants.md) | 10* | R05 | M1 | Complete | [A14](findings.md#a14) |
| [0011 — Initial context and agent retrieval](../../../docs/architecture/decisions/0011-agent-context.md) | 11* | R04 | M1 | Complete | [A13](findings.md#a13) |
| [0012 — Delegate substantive review to specialist agents](../../../docs/architecture/decisions/0012-delegated-review.md) | 12* | R06 | M1–M4 | Complete | [A16](findings.md#a16) |
| [0013 — The Implementer assesses each review finding](../../../docs/architecture/decisions/0013-finding-assessment.md) | 13* | R06 | M3 | Complete | [A16](findings.md#a16) |
| [0014 — Human arbitration of unresolved findings](../../../docs/architecture/decisions/0014-human-arbitration.md) | 14* | R06 | M3 | Complete | — |
| [0015 — Implementation review before QA](../../../docs/architecture/decisions/0015-sequential-verification.md) | 15* | R06 | M3 | Complete | — |
| [0016 — Rework limits per ticket](../../../docs/architecture/decisions/0016-rework-limits.md) | 16* | R06 | M3 | Complete | — |
| [0017 — Operator intervention at a rework limit](../../../docs/architecture/decisions/0017-operator-intervention.md) | 17* | R02 | M1 | Complete | — |
| [0018 — Hybrid checkpointing and recovery](../../../docs/architecture/decisions/0018-hybrid-checkpointing.md) | 18* | R03 | M1 | Complete | [A39](findings.md#a39) |
| [0019 — Repository concurrency](../../../docs/architecture/decisions/0019-repository-concurrency.md) | 19* | R06 | M2 | Complete | [A09](findings.md#a09) |
| [0020 — Wait for merge before dependent implementation](../../../docs/architecture/decisions/0020-wait-for-merge.md) | 20* | R02 | M2 | Complete | [A23](findings.md#a23) |
| [0021 — Implementation queue priority](../../../docs/architecture/decisions/0021-implementation-priority.md) | 21* | R02 | M2, M5 | Complete | — |
| [0022 — Emergency interruption](../../../docs/architecture/decisions/0022-emergency-interruption.md) | 22* | R02 | M2, M5 | Complete | — |
| [0023 — Shared capacity reservations](../../../docs/architecture/decisions/0023-capacity-reservations.md) | 23* | R03 | M1 | Complete | [A07](findings.md#a07), [A09](findings.md#a09), [A24](findings.md#a24) |
| [0024 — Context-aware run cancellation](../../../docs/architecture/decisions/0024-run-cancellation.md) | 24* | R03 | M1 | Complete | [A10](findings.md#a10), [A29](findings.md#a29) |
| [0025 — Rediscovery after cancellation](../../../docs/architecture/decisions/0025-rediscovery-after-cancellation.md) | 25* | R02 | M1 | Complete | [A29](findings.md#a29) |
| [0026 — Workflow exclusivity by work scope](../../../docs/architecture/decisions/0026-workflow-exclusivity.md) | 26* | R02 | M1 | Complete | [A26](findings.md#a26), [A40](findings.md#a40) |
| [0027 — Impact-based workflow takeover](../../../docs/architecture/decisions/0027-workflow-takeover.md) | 27* | R02 | M2, M5 | Complete | [A10](findings.md#a10), [A11](findings.md#a11), [A26](findings.md#a26) |
| [0028 — Centralized orchestration and project discovery schedules](../../../docs/architecture/decisions/0028-centralized-orchestration.md) | 28* | R02 | M1 | Complete | [A06](findings.md#a06), [A26](findings.md#a26) |
| [0029 — Per-ticket pipeline recommendations](../../../docs/architecture/decisions/0029-pipeline-recommendations.md) | 29* | R02 | M1, M6 | Complete | — |
| [0030 — Independent pipeline recommendations](../../../docs/architecture/decisions/0030-independent-recommendations.md) | 30* | R02 | M1, M6 | Complete | — |
| [0031 — One Implementer per ticket](../../../docs/architecture/decisions/0031-single-implementer-per-ticket.md) | 31* | R06 | M2 | Complete | [A09](findings.md#a09), [A23](findings.md#a23) |
| [0033 — Fresh session per implementation phase](../../../docs/architecture/decisions/0033-implementation-phase-sessions.md) | 33* | R06 | M2 | Complete | — |
| [0034 — Implementer-defined phases](../../../docs/architecture/decisions/0034-implementer-defined-phases.md) | 34* | R06 | M2 | Complete | [A09](findings.md#a09) |
| [0035 — Phase-specific verification](../../../docs/architecture/decisions/0035-phase-specific-verification.md) | 35* | R06 | M2 | Complete | [A23](findings.md#a23) |
| [0036 — Recovering from unavailable verification environments](../../../docs/architecture/decisions/0036-verification-recovery.md) | 36* | R06 | M2 | Complete | [A23](findings.md#a23) |
| [0037 — Configurable publication strategies](../../../docs/architecture/decisions/0037-publication-strategies.md) | 37* | R06 | M4 | Complete | [A21](findings.md#a21), [A22](findings.md#a22), [A23](findings.md#a23), [A41](findings.md#a41) |
| [0038 — CI-triggered rework](../../../docs/architecture/decisions/0038-ci-rework.md) | 38* | R06 | M4 | Complete | [A22](findings.md#a22) |
| [0039 — Dependency-aware PR promotion](../../../docs/architecture/decisions/0039-dependency-aware-pr-promotion.md) | 39* | R06 | M4 | Complete | [A21](findings.md#a21) |
| [0040 — One PR Agent for assessment and publication](../../../docs/architecture/decisions/0040-unified-pr-agent.md) | 40* | R06 | M4 | Complete | [A12](findings.md#a12), [A24](findings.md#a24), [A41](findings.md#a41) |
| [0041 — Versioned results and controlled acceptance](../../../docs/architecture/decisions/0041-controlled-result-acceptance.md) | 41* | R03 | M1 | Complete | [A01](findings.md#a01), [A31](findings.md#a31), [A35](findings.md#a35), [A36](findings.md#a36) |
| [0042 — External Operation Ledger and provider-aware reconciliation](../../../docs/architecture/decisions/0042-external-operation-ledger.md) | 42* | R03 | M1–M4 | Complete | [A04](findings.md#a04), [A10](findings.md#a10), [A12](findings.md#a12), [A20](findings.md#a20), [A21](findings.md#a21) |
| [0043 — Artifact compatibility and selective migration](../../../docs/architecture/decisions/0043-artifact-compatibility.md) | 43* | R04 | M1 | Complete | — |
| [0044 — Fully structured agent outputs](../../../docs/architecture/decisions/0044-structured-agent-outputs.md) | 44* | R04 | M1 | Complete | — |
| [0045 — Incremental discovery with selective retrieval](../../../docs/architecture/decisions/0045-incremental-discovery.md) | 45* | R02 | M1 | Complete | [A40](findings.md#a40) |
| [0046 — Relevance-based monitoring](../../../docs/architecture/decisions/0046-relevance-based-monitoring.md) | 46* | R02 | M1 | Complete | [A02](findings.md#a02), [A06](findings.md#a06), [A08](findings.md#a08) |
| [0047 — Monitoring lifecycle per workflow](../../../docs/architecture/decisions/0047-monitoring-lifecycle.md) | 47* | R02 | M1 | Complete | [A08](findings.md#a08), [A10](findings.md#a10) |
| [0048 — Human feedback on open PRs](../../../docs/architecture/decisions/0048-human-pr-feedback.md) | 48* | R06 | M4 | Complete | [A20](findings.md#a20) |
| [0049 — Resolving human review threads](../../../docs/architecture/decisions/0049-review-thread-resolution.md) | 49* | R06 | M4 | Complete | [A12](findings.md#a12), [A20](findings.md#a20), [A21](findings.md#a21), [A24](findings.md#a24) |
| [0050 — External commits on a PR branch](../../../docs/architecture/decisions/0050-external-pr-branch-commits.md) | 50* | R06 | M4 | Complete | [A12](findings.md#a12), [A21](findings.md#a21) |
| [0051 — Target branch updates during PR delivery](../../../docs/architecture/decisions/0051-target-branch-updates.md) | 51* | R06 | M4 | Complete | [A22](findings.md#a22) |
| [0052 — Configurable PR merge automation](../../../docs/architecture/decisions/0052-pr-merge-automation.md) | 52* | R06 | M4 advisory only | Complete | [A24](findings.md#a24) |
| [0053 — Coordinating merges across repositories](../../../docs/architecture/decisions/0053-cross-repository-merges.md) | 53* | R06 | M4 | Complete | [A23](findings.md#a23) |
| [0054 — Required PR closed without merging](../../../docs/architecture/decisions/0054-unmerged-pr-closure.md) | 54* | R06 | M4 | Complete | — |
| [0055 — Hybrid evaluation of the Implementation Analyzer](../../../docs/architecture/decisions/0055-hybrid-analyzer-evaluation.md) | 55* | R11 | M1 | Complete | — |
| [0056 — Hybrid repository discovery](../../../docs/architecture/decisions/0056-hybrid-repository-discovery.md) | 56* | R05 | M1 | Complete | [A09](findings.md#a09), [A15](findings.md#a15) |
| [0057 — Lightweight initial discovery and progressive enrichment](../../../docs/architecture/decisions/0057-progressive-repository-discovery.md) | 57* | R05 | M1 | Complete | [A02](findings.md#a02) |
| [0058 — Revision-aware knowledge across branches](../../../docs/architecture/decisions/0058-revision-aware-knowledge.md) | 58* | R05 | M1 | Complete | — |
| [0059 — Analyzer readiness, solution-first reasoning and verdicts](../../../docs/architecture/decisions/0059-analyzer-readiness.md) | 59–62 | R05 | M1 | Complete | [A13](findings.md#a13), [A15](findings.md#a15), [A24](findings.md#a24) |
| [0060 — Evidence retrieval and analysis contracts](../../../docs/architecture/decisions/0060-analysis-contracts.md) | 63–65 | R05 | M1 | Complete | [A24](findings.md#a24) |
| [0061 — Clarification, early confirmation and reanalysis](../../../docs/architecture/decisions/0061-clarification-and-confirmation.md) | 66–69 | R05 | M1 | Complete | [A14](findings.md#a14) |
| [0062 — Analyzer execution limits, recovery and model selection](../../../docs/architecture/decisions/0062-analyzer-execution.md) | 70–72 | R05 | M1 | Complete | [A11](findings.md#a11), [A13](findings.md#a13), [A34](findings.md#a34) |
| [0063 — Repository identity, target branches and scope](../../../docs/architecture/decisions/0063-repository-scope-and-targets.md) | 73–75 | R05 | M1 | Complete | — |
| [0064 — Knowledge graph structure, trust and provenance](../../../docs/architecture/decisions/0064-graph-structure-and-evidence.md) | 76–78 | R05 | M1 | Complete | [A17](findings.md#a17) |
| [0065 — Knowledge freshness, traversal and conflict resolution](../../../docs/architecture/decisions/0065-knowledge-freshness.md) | 79–82 | R05 | M1 | Complete | [A23](findings.md#a23) |
| [0066 — Knowledge access, retention and visibility](../../../docs/architecture/decisions/0066-knowledge-access-and-retention.md) | 83–84 | R05 | M1 | Complete | [A04](findings.md#a04), [A05](findings.md#a05) |
| [0067 — Operator credentials and integration identity](../../../docs/architecture/decisions/0067-operator-credentials.md) | 85 | R07 | M1 | Complete | [A02](findings.md#a02), [A05](findings.md#a05), [A20](findings.md#a20) |
| [0068 — Individual agent permissions](../../../docs/architecture/decisions/0068-individual-agent-permissions.md) | 86 | R07 | M1 | Complete | [A02](findings.md#a02) |
| [0069 — Action-based permissions](../../../docs/architecture/decisions/0069-action-based-permissions.md) | 87 | R07 | M1 | Complete | [A41](findings.md#a41) |
| [0070 — All connected resources](../../../docs/architecture/decisions/0070-connected-resource-scope.md) | 88 | R07 | M1 | Complete | — |
| [0071 — Action permission states and operator requests](../../../docs/architecture/decisions/0071-action-permission-states.md) | 89 | R07 | M1 | Complete | [A04](findings.md#a04), [A13](findings.md#a13) |
| [0072 — Batched permission requests and run-scoped reads](../../../docs/architecture/decisions/0072-batched-permission-requests.md) | 90 | R07 | M1 | Complete | [A04](findings.md#a04) |
| [0073 — Automatic denial of unanswered permission requests](../../../docs/architecture/decisions/0073-permission-request-timeout.md) | 91–92 | R07 | M1 | Complete | [A04](findings.md#a04), [A13](findings.md#a13) |
| [0074 — Native API first](../../../docs/architecture/decisions/0074-native-api-first.md) | 93 | R07 | M1 | Complete | — |
| [0075 — Assisted mapping of MCP tools to actions](../../../docs/architecture/decisions/0075-assisted-mcp-mapping.md) | 94 | R07 | M1 | Complete | — |
| [0076 — Data permissions per model provider connection](../../../docs/architecture/decisions/0076-model-provider-data-permissions.md) | 95 | R07 | M1 | Complete | [A12](findings.md#a12) |
| [0077 — Intelligent model selection and switching](../../../docs/architecture/decisions/0077-intelligent-model-selection.md) | 96 | R08 | M1 | Complete | [A34](findings.md#a34) |
| [0078 — Ranking eligible hosted models](../../../docs/architecture/decisions/0078-model-ranking.md) | 97 | R08 | M1 | Complete | [A25](findings.md#a25) |
| [0079 — Model spending limits](../../../docs/architecture/decisions/0079-model-spending-limits.md) | 98 | R08 | M1 | Complete | [A26](findings.md#a26) |
| [0080 — Model pricing and cost reconciliation](../../../docs/architecture/decisions/0080-model-pricing-and-reconciliation.md) | 99 | R08 | M1 | Complete | — |
| [0081 — Budget-aware handling of unknown model costs](../../../docs/architecture/decisions/0081-unknown-model-costs.md) | 100 | R08 | M1 | Complete | — |
| [0082 — Bounding and reserving model calls](../../../docs/architecture/decisions/0082-model-call-reservations.md) | 101–106 | R08 | M1 | Complete | [A27](findings.md#a27) |
| [0083 — Budget ownership, renewal and intervention](../../../docs/architecture/decisions/0083-budget-lifecycle.md) | 107–112 | R08 | M1 | Complete | [A26](findings.md#a26), [A27](findings.md#a27), [A28](findings.md#a28), [A40](findings.md#a40) |
| [0084 — Pricing refresh, charge reconciliation and cost reporting](../../../docs/architecture/decisions/0084-model-cost-reporting.md) | 113–114, 116–118 | R08 | M1 | Complete | — |
| [0085 — Subscription eligibility and billing choices](../../../docs/architecture/decisions/0085-model-entitlements.md) | 115, 127 | R08 | M1 | Complete | — |
| [0086 — Hosted model discovery and replacement](../../../docs/architecture/decisions/0086-model-catalog.md) | 119–120 | R08 | M1 | Complete | [A02](findings.md#a02), [A18](findings.md#a18), [A34](findings.md#a34) |
| [0087 — Artificial Analysis and AgentForge evaluation evidence](../../../docs/architecture/decisions/0087-model-benchmarks.md) | 121–122, 128–129 | R08 | M1 | Complete | [A25](findings.md#a25) |
| [0088 — Model routing during execution and recovery](../../../docs/architecture/decisions/0088-model-execution.md) | 123–126 | R08 | M1 | Complete | — |
| [0089 — Hybrid agent execution](../../../docs/architecture/decisions/0089-hybrid-agent-execution.md) | 130 | R08 | M1–M4 | Complete | — |
| [0090 — Structured workspace tools and controlled shell access](../../../docs/architecture/decisions/0090-workspace-tools.md) | 131 | R07 | M1–M4 | Complete | — |
| [0091 — Execution method selection and fallback](../../../docs/architecture/decisions/0091-execution-method-selection.md) | 132 | R08 | M1–M4 | Complete | — |
| [0092 — Execution policy determines model selection](../../../docs/architecture/decisions/0092-runner-model-precedence.md) | 133 | R08 | M1–M4 | Complete | [A25](findings.md#a25) |
| [0093 — External runner communication and recovery](../../../docs/architecture/decisions/0093-runner-communication.md) | 134 | R08 | M1–M4 | Complete | — |
| [0094 — Codex first, Claude Code second](../../../docs/architecture/decisions/0094-initial-coding-runners.md) | 135 | R08 | M2 | Complete | — |
| [0095 — Parallel engine comparisons](../../../docs/architecture/decisions/0095-engine-comparisons.md) | 136 | R08 | M1 | Complete | [A17](findings.md#a17), [A28](findings.md#a28) |
| [0096 — Runtime activities, sessions and adapters](../../../docs/architecture/decisions/0096-runtime-segments-and-adapters.md) | 137–141 | R08 | M1–M4 | Complete | [A07](findings.md#a07), [A08](findings.md#a08) |
| [0097 — Portable hosting and isolated execution environments](../../../docs/architecture/decisions/0097-workspace-environments.md) | 142–147 | R07 | M1–M4 | Complete | — |
| [0098 — Tool access, host resources and execution limits](../../../docs/architecture/decisions/0098-tools-and-resources.md) | 148–153 | R07 | M1–M4 | Complete | — |
| [0099 — Runtime monitoring, recovery and operator controls](../../../docs/architecture/decisions/0099-runtime-monitoring-and-recovery.md) | 154–159 | R03 | M1 | Complete | [A05](findings.md#a05), [A07](findings.md#a07), [A33](findings.md#a33) |
| [0100 — Assignment contracts and evidence](../../../docs/architecture/decisions/0100-assignment-contracts.md) | 160–164 | R04 | M1 | Complete | [A02](findings.md#a02), [A13](findings.md#a13), [A24](findings.md#a24) |
| [0101 — Discovery, backlog refinement and implementation preparation](../../../docs/architecture/decisions/0101-discovery-and-assessment-contracts.md) | 165–168 | R05 | M1 | Complete | [A06](findings.md#a06), [A15](findings.md#a15), [A32](findings.md#a32), [A36](findings.md#a36), [A37](findings.md#a37) |
| [0102 — Implementation, review, QA and PR handoffs](../../../docs/architecture/decisions/0102-delivery-contracts.md) | 169–172 | R04 | M1–M4 | Complete | [A15](findings.md#a15), [A16](findings.md#a16), [A22](findings.md#a22) |
| [0103 — Messages, outcomes and active work](../../../docs/architecture/decisions/0103-agent-communication.md) | 173–176 | R04 | M1 | Complete | [A05](findings.md#a05), [A36](findings.md#a36) |
| [0104 — Reliable dispatch and batched rework](../../../docs/architecture/decisions/0104-reliable-handoffs.md) | 177–178 | R03 | M1 | Complete | [A01](findings.md#a01), [A24](findings.md#a24) |
| [0105 — Validation, correction and interoperability](../../../docs/architecture/decisions/0105-contract-validation.md) | 179–184 | R04 | M1 | Complete | [A05](findings.md#a05), [A12](findings.md#a12), [A17](findings.md#a17), [A25](findings.md#a25), [A36](findings.md#a36) |
| [0106 — Agent definitions and administration through chat](../../../docs/architecture/decisions/0106-agent-administration.md) | 185–190 | R04 | M1 | Complete | [A18](findings.md#a18) |
| [0107 — Effective settings and prompt composition](../../../docs/architecture/decisions/0107-prompt-composition.md) | 191–196 | R04 | M1 | Complete | [A18](findings.md#a18) |
| [0108 — Reusable skills](../../../docs/architecture/decisions/0108-reusable-skills.md) | 197–202 | R04 | M1 | Complete | — |
| [0109 — Agent memory and feedback](../../../docs/architecture/decisions/0109-agent-memory.md) | 203–207 | R04 | M1 | Complete | [A17](findings.md#a17), [A40](findings.md#a40) |
| [0110 — Controlled agent improvement](../../../docs/architecture/decisions/0110-self-healing.md) | 208 | R04 | M6 | Complete | [A19](findings.md#a19), [A28](findings.md#a28) |
| [0111 — Agent versions, evaluation and portability](../../../docs/architecture/decisions/0111-agent-version-lifecycle.md) | 209–214 | R04 | M1 | Complete | [A11](findings.md#a11), [A17](findings.md#a17), [A18](findings.md#a18), [A19](findings.md#a19) |
| [0112 — Console navigation and onboarding](../../../docs/architecture/decisions/0112-console-navigation.md) | 215–220 | R10 | M1 | Complete | [A02](findings.md#a02), [A32](findings.md#a32) |
| [0113 — Interactive chat and plan approval](../../../docs/architecture/decisions/0113-administration-chat.md) | 221–228 | R10 | After M3 | Complete | — |
| [0114 — Operator inbox, approvals and notifications](../../../docs/architecture/decisions/0114-operator-inbox.md) | 229–235 | R10 | M1 | Complete | [A04](findings.md#a04) |
| [0115 — Live operations and intervention](../../../docs/architecture/decisions/0115-live-operations.md) | 236–242 | R10 | M1 | Complete | [A03](findings.md#a03), [A29](findings.md#a29), [A33](findings.md#a33) |
| [0116 — Configuration, comparisons and budget visibility](../../../docs/architecture/decisions/0116-console-configuration.md) | 243–250 | R10 | M1 | Complete | [A32](findings.md#a32) |
| [0117 — Console reliability, audit and rollout](../../../docs/architecture/decisions/0117-console-recovery.md) | 251–256 | R10 | M1 | Complete | [A05](findings.md#a05), [A32](findings.md#a32) |
| [0118 — Installation and host lifecycle](../../../docs/architecture/decisions/0118-installation-lifecycle.md) | 257–262 | R09 | M1 | Complete | [A30](findings.md#a30) |
| [0119 — Operator access and secret management](../../../docs/architecture/decisions/0119-host-access.md) | 263–268 | R07 | M1 | Complete | [A03](findings.md#a03), [A30](findings.md#a30) |
| [0120 — Persistent storage, retention and deletion](../../../docs/architecture/decisions/0120-storage-retention.md) | 269–274 | R09 | M1 | Complete | [A01](findings.md#a01), [A05](findings.md#a05), [A26](findings.md#a26), [A29](findings.md#a29), [A31](findings.md#a31) |
| [0121 — Backup coverage and recovery objectives](../../../docs/architecture/decisions/0121-backup-objectives.md) | 275–280 | R09 | M1 | Complete | [A31](findings.md#a31) |
| [0122 — Moving an installation between hosts](../../../docs/architecture/decisions/0122-host-migration.md) | 281–286 | R09 | M1, M5 | Complete | [A30](findings.md#a30) |
| [0123 — Restart and disaster recovery](../../../docs/architecture/decisions/0123-disaster-recovery.md) | 287–292 | R09 | M1 | Complete | [A04](findings.md#a04), [A29](findings.md#a29), [A30](findings.md#a30) |
| [0124 — AgentForge releases, upgrades and rollback](../../../docs/architecture/decisions/0124-platform-upgrades.md) | 293–298 | R09 | M1 | Complete | [A08](findings.md#a08) |
| [0125 — Host capacity, maintenance and operational readiness](../../../docs/architecture/decisions/0125-operational-readiness.md) | 299–304 | R09 | M1 | Complete | [A31](findings.md#a31), [A37](findings.md#a37) |
| [0126 — Read-only pilot and build order](../../../docs/architecture/decisions/0126-read-only-pilot.md) | 305–310 | R12 | M1 | Complete | [A01](findings.md#a01), [A18](findings.md#a18), [A37](findings.md#a37), [A38](findings.md#a38), [A40](findings.md#a40) |
| [0127 — Solution structure and local development](../../../docs/architecture/decisions/0127-solution-structure.md) | 311–316 | R01 | M1 | Complete | [A35](findings.md#a35), [A39](findings.md#a39) |
| [0128 — Application persistence and orchestration](../../../docs/architecture/decisions/0128-application-persistence.md) | 317–322 | R09 | M1 | Complete | [A01](findings.md#a01), [A08](findings.md#a08), [A31](findings.md#a31), [A35](findings.md#a35) |
| [0129 — Operator API and console integration](../../../docs/architecture/decisions/0129-operator-api.md) | 323–328 | R10 | M1 | Complete | [A01](findings.md#a01), [A03](findings.md#a03) |
| [0130 — Integration development and evidence retrieval](../../../docs/architecture/decisions/0130-integration-development.md) | 329–334 | R11 | M1 | Complete | [A02](findings.md#a02), [A06](findings.md#a06), [A35](findings.md#a35), [A36](findings.md#a36), [A40](findings.md#a40) |
| [0131 — Initial Analyzer model qualification](../../../docs/architecture/decisions/0131-analyzer-qualification.md) | 335–340 | R11 | M1 | Complete | [A18](findings.md#a18), [A25](findings.md#a25), [A34](findings.md#a34), [A38](findings.md#a38) |
| [0132 — Testing strategy and milestone acceptance](../../../docs/architecture/decisions/0132-acceptance-testing.md) | 341–346 | R11 | M1 | Complete | [A03](findings.md#a03), [A07](findings.md#a07), [A32](findings.md#a32), [A37](findings.md#a37) |
| [0133 — Delivery discipline and milestone progression](../../../docs/architecture/decisions/0133-delivery-milestones.md) | 347–352 | R12 | M1–M7 | Complete | [A24](findings.md#a24), [A38](findings.md#a38), [A39](findings.md#a39), [A41](findings.md#a41) |

## Limits of coverage

All requested subject areas and all present architecture documents have a reviewer. The original discussion transcripts, historical content of the numbering gap, live operator policy, deployment-specific provider capabilities, actual account entitlements, measured costs and recovery times are outside the available evidence. No clone, product execution, live connector trial, billing experiment, restore or browser accessibility test was performed. The technology checks are a review of public documentation. The remaining proof obligations are in the [readiness assessment](implementation-readiness.md).
