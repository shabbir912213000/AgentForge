# ADR 0030 — Independent pipeline recommendations

**Status** — Accepted. Option A governs how the [advisory pipeline](0029-pipeline-recommendations.md) is generated.

## Decision

The Orchestrator keeps workflow selection and recommendation generation separate. The recommendation answers which agents and sequence best fit this ticket using only evidence available at the decision point. The operator compares the result with the configured workflow and actual execution. There is no second model pass to compare or revise the suggestion.

| Input | Handling |
| --- | --- |
| Ticket revision, current repository evidence, preliminary assessments and known dependencies | Supply the authorized evidence available at selection. Keep facts such as severity even if they also influence routing. |
| Available agents, permissions, mandatory checks and budgets | Supply the applicable constraints without workflow labels, stage order or optional defaults. |
| Selected workflow, version, routing rationale, stage configuration and execution history | Keep these in separate records for the operator. Exclude them from the recommendation context, including retrieval and prior conversation history. |
| Later findings, rework, costs and operator judgments | Use only when evaluating the saved suggestion. |

Save the original suggestion and its supporting reasons. AgentForge can flag a constraint violation without rewriting the suggestion. A new material input can justify a new recommendation tied to that revision. Seeing the configured workflow or its results cannot trigger a revision.

## Example

1. A ticket reports an error in a shared price calculation. Two applications consume the affected contract. The project requires QA.
2. The Orchestrator selects Bug delivery. Independently, the recommendation receives the ticket, dependency evidence, available agents and mandatory QA requirement. It suggests local review before QA because the contract has two consumers.
3. The console displays the saved suggestion alongside Bug delivery and later adds the actual execution. The operator judges whether the proposed review would have helped.

## Consequences

The selected workflow cannot anchor the suggestion through the supplied plan. Two plans can still agree because they share evidence and constraints. To verify the separation, hold the ticket, capabilities and restrictions constant and change only the selected workflow's name or optional sequence. The recommendation inputs should remain identical.
