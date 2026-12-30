# ADR 0101 — Discovery, backlog refinement and implementation preparation

**Status** — Accepted. Discussion decisions 165–168. Decision 167 replaces the earlier combined readiness verdict and separate overall disposition. [ADR 0059](0059-analyzer-readiness.md) retains the readiness policies and verdict precedence.

**Later amendments**

- [0134 A06](0134-architecture-audit-resolutions.md#355--discovery-evidence-and-clarification) · Separate filters that apply only at entry from conditions that must keep holding. Assignment and open status keep holding by default. Absence from a query proves nothing.
- [0134 A15](0134-architecture-audit-resolutions.md#356--delivery-and-ownership) · On a direct path, the Implementer may show that every requirement is already met. The operator confirms or requests reassessment.
- [0134 A36](0134-architecture-audit-resolutions.md#355--discovery-evidence-and-clarification) · Accept each validated ticket or page as a complete unit, with its records, cursor and handoffs together.
- [0144](0144-first-milestone-scope.md) · The Ticket Readiness demonstration follows M1 as F3.

## 165 — Issue Finder

Issue Finder returns a scan summary and independent ticket records. Include criteria version, scan ID, source scope, page or cursor position when supported, completeness and per-ticket selection reasons and revisions.

The Orchestrator can process verified candidates from a partial scan and resume the missing portion. Advance only a safely consumed cursor. A failed page cannot establish that no tickets matched or that an earlier ticket disappeared.

## 166 — Two independently configured agents

| Responsibility | Ticket Readiness | Implementation Analyzer |
| --- | --- | --- |
| Primary purpose | Backlog refinement | Implementation preparation |
| When it runs | Before ticket assignment | After ticket assignment |

Both agents are optional. Configure their objectives, prompts, models, permissions, schedules and output contracts independently. Share evidence retrieval, requirement interpretation, ambiguity detection, solution-first reasoning, clarification management and knowledge graph access. Reuse current authorized findings and question IDs to avoid repeating investigations.

Ticket Readiness is disabled by default for ordinary delivery workflows. Enable it separately for pre-assignment backlog work. Its advisory report maps criteria to existing answers and citations, unanswered questions, suggested answers, assumptions, blockers and likely respondents when known. An advisory report never satisfies an implementation gate.

After assignment, the Implementation Analyzer checks the selected ticket against the target code, dependencies and current evidence. It can operate without a Ticket Readiness report. A [direct workflow](0003-core-delivery-agents.md) can omit both agents.

## 167 — Implementation Analyzer verdicts

Record each requirement as already satisfied, change required, unresolved decision, blocked by a prerequisite or not applicable with a reason. Include affected repositories, alternative solutions considered for ambiguities and suggested verification. Keep the [required analysis evidence](0060-analysis-contracts.md).

Return exactly one overall verdict for a completed valid analysis. The [verdict table](0059-analyzer-readiness.md#61--combine-findings-into-one-verdict) defines the order and next action for `Blocked`, `NeedsClarification`, `NoImplementationRequired` and `ReadyForImplementation`. Only a current, accepted `ReadyForImplementation` satisfies a configured implementation gate. An execution failure supplies no verdict.

For example, a missing export feature with clear requirements can be ready for implementation. If the export already meets every applicable requirement on the target, return `NoImplementationRequired` and wait for operator confirmation or reassessment. No code change or automatic tracker closure follows.

Treat the verdict change as a [breaking contract change](0105-contract-validation.md). Preserve earlier artifacts. Convert a prior positive result only when its recorded work status and evidence determine the new verdict unambiguously. Otherwise reassess. A conversion grants no authorization.

## 168 — Requirement change assessment

Represent requirement updates as a change assessment. Link source revisions and individual points to discussion, agreement, dispute, proposed instruction or confirmed change. Record affected requirements, impact, evidence and suggested interruption.

A permitted specialist assesses meaning. AgentForge applies [confirmation rules](0061-clarification-and-confirmation.md) and [interruption policy](0007-evidence-and-rework.md). A dispute holds the affected point. Batch confirmed changes waiting together and preserve the original assignment. This operation requires no new mandatory agent.

## Handoff example

A backlog scan identifies an open export question. A product owner answers it before assignment. After assignment the Analyzer reuses the confirmed answer, checks the target implementation and identifies the remaining change. The Orchestrator verifies the current verdict and other gates. In the first read-only milestone it stops at the console.
