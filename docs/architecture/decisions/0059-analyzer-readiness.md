# ADR 0059 — Analyzer readiness, solution-first reasoning and verdicts

**Status** — Accepted. [Decision 167](0101-discovery-and-assessment-contracts.md) updates the verdicts for decisions 61–62. Discussion decisions 59–62 refine [best-effort readiness](0001-best-effort-readiness.md).

## 59 — Readiness policy

Configure the optional Implementation Analyzer per project and workflow. Record the effective policy and any evidence gaps with every result.

| Policy | Evidence policy for implementation preparation |
| --- | --- |
| Best effort (default) | Proceed through a gap if a defensible low-risk choice remains. Explain the gap and its likely effect. |
| Relevance-based | Check every source that could affect the decision. Explain why omissions are irrelevant. |
| Strict | Check every designated source. |

All modes respect explicit requirements, access restrictions, mandatory prerequisites and the material-risk rule below. A stricter policy can cause more waits.

## 60 — Investigate solutions before asking

For each material requirement, compare intended and current behavior. Identify affected repositories, how to verify the outcome and what remains uncertain. A missing feature is implementation work.

Before asking a question, examine existing code, tests, conventions, documentation and comparable tickets within scope. Consider the sensible answers and solution approaches. If at least one is viable, select the best-supported approach, explain the alternatives, evidence or educated assumption and consequences of being wrong. Proceed without clarification for reversible low-risk decisions, even when several answers would work.

Ask only when no sensible approach remains or the unresolved choice carries material business, financial, security, privacy or irreversible consequences. Evidence that settles the risk removes the need to ask. A comment counts as such evidence only when its author is [authorized to settle the decision](0135-requirement-authority.md). A plausible implementation or a confidence score alone cannot settle it. For example, a refund routine establishes how to issue a refund. It cannot decide who qualifies.

## 61 — Combine findings into one verdict

Retain every finding, including questions discovered alongside a blocker. For a completed, [valid analysis](0060-analysis-contracts.md), use the first applicable row.

| Condition | Verdict | Next action |
| --- | --- | --- |
| Required evidence or another prerequisite is unavailable | `Blocked` | Identify what is missing and how to restore it. Preserve any answers while waiting. |
| A product decision still needs an answer | `NeedsClarification` | Route the specific [questions and evidence](0061-clarification-and-confirmation.md) to the operator. |
| Neither condition applies and all applicable requirements are verified on the assigned target | `NoImplementationRequired` | Hold for operator confirmation of local completion or reassessment. |
| Neither obstacle applies and implementation work remains | `ReadyForImplementation` | Identify the work and check remaining workflow gates. |

An incomplete attempt, timeout or invalid result produces no verdict. Follow [execution recovery](0062-analyzer-execution.md). Independent investigation can continue during a wait.

## 62 — Work already present

Return `NoImplementationRequired` only with evidence for every applicable requirement on the assigned target. The Orchestrator holds implementation and asks the operator to confirm local completion or request reassessment. This extra check prevents unnecessary changes and accidental closure of an external ticket. For partial coverage, identify only the remaining work.

For example, an export already supports the requested format on a feature branch. The Analyzer must check the actual release target before proposing completion. The read-only milestone ends in the console without starting implementation.
