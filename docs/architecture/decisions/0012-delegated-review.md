# ADR 0012 — Delegate substantive review to specialist agents

**Status** — Accepted. Which reviews must pass before a workflow advances remains open.

**Later amendments**

- [0134 A16](0134-architecture-audit-resolutions.md#356--delivery-and-ownership) · A standalone review ends with a report to the operator. A correction needs an authorized delivery assignment.

## Decision

When AgentForge needs an assessment of an agent's work, the Orchestrator dispatches a separate, authorized specialist. The Orchestrator coordinates the review and applies the workflow rules. It never performs the review itself.

| Owner | Responsibility |
| --- | --- |
| AgentForge runtime and application | Check the result format, required references, revision, freshness and applicable permissions. A valid report can describe a defect. |
| Review Agent or other specialist | Examine the assigned work against the requirements. Report findings, supporting evidence and unresolved questions for the exact revision. |
| Orchestrator | Select an eligible specialist, provide context, track the attempt and route the result according to policy. |

The [orchestration policy](0005-orchestration-policy.md) controls which specialists can be invoked. A recommendation about routing cannot substitute for a review. The [minimum workflow](0003-core-delivery-agents.md) still works without a reviewer.

## Example — reviewing an implementation before publication

1. The Implementer returns local revision R7 and unit test evidence. AgentForge checks that the references belong to the current attempt.
2. The Orchestrator dispatches a Review Agent with the accepted requirements, baseline, exact change and test evidence. The reviewer can [retrieve additional authorized evidence](0011-agent-context.md).
3. The reviewer reports that the export drops the final page of matching orders. It cites the affected code and a reproducible example. AgentForge can accept that report even though the implementation needs correction.
4. The Orchestrator routes the finding to the Implementer for [independent assessment](0013-finding-assessment.md). The Implementer reproduces the defect and corrects it within the rework limit. Revision R8 needs fresh verification. R7's review remains in history.

If a required review cannot run or returns an invalid result, the gate remains unsatisfied. Apply the configured retry or escalation policy. A late review of R7 cannot clear R8.

## One Review Agent, two modes

QA and code review are independent, optional roles. When both implementation review and QA are enabled, [implementation review precedes QA](0015-sequential-verification.md). QA exercises the exact revision in a fresh workspace and returns observed behavior, failures and coverage gaps. The Review Agent inspects the change, requirements and surrounding code for defects and maintainability risks.

| Mode | Review target |
| --- | --- |
| Implementation review | A local change against its baseline before publication. |
| PR review | The actual published PR revision and its target, including PRs opened outside AgentForge. |

Use the same registered Review Agent for both modes. Each invocation receives its own revision, context and permissions. A required PR review needs a report on the actual PR revision. A local report alone cannot satisfy it. Posting findings requires separate authorization.

## Consequences

One registration supports both review contexts. Running both modes adds time and cost, so workflows can enable each independently.
