# ADR 0095 — Parallel engine comparisons

**Status** — Accepted. Discussion decision 136 includes the comparison modes, defaults, safeguards and operator feedback below. It supersedes the earlier deferral of live comparisons in [ADR 0088](0088-model-execution.md).

**Later amendments**

- [0134 A17](0134-architecture-audit-resolutions.md#358--evaluation-and-promotion) · Give each trial a frozen starting point and isolate its knowledge changes. Verify discoveries again before operational use.
- [0134 A28](0134-architecture-audit-resolutions.md#359--spending-controls) · With hard limits enabled, recurring trials use only surplus or explicitly allocated funds.
- [0144](0144-first-milestone-scope.md) · On-demand comparisons in the console follow M1 as F4.
- [0145 D388](0145-pilot-delivery.md#388--delivery-order-for-remaining-capabilities) · F4 enables isolated replay. M6 adds comparisons during execution. F5 applies when models compete.

## Decision

The operator can save named engine configurations for Ticket Readiness, Implementation Analyzer, Implementer and other model-backed agents. Each identifies the execution method or runner, provider connection, model version and reasoning effort. Compare several models or effort levels within one runtime, or run the same model through different compatible runtimes. Record the actual configuration used for each result.

Start with native discovery, readiness, analysis, review, QA and PR coordination. For the Implementer, suggest Codex, Claude Code and then native execution in that order. The operator can edit these preferences. Only explicitly enabled and qualified methods participate. The first read-only milestone excludes implementation.

## When to compare

| Mode | Operator action and runtime behavior |
| --- | --- |
| **Standard** — default | Use the normal [execution policy](0091-execution-method-selection.md). Launch no extra evaluation calls. |
| **Compare this result** | Select a completed assignment and alternative engines. Reuse the saved result as the baseline or rerun the baseline engine. Execute the selected trials concurrently from the original inputs as capacity permits. |
| **Compare during execution** | Enable per agent for selected tickets, a configurable sample or every eligible assignment. Run independent evaluations alongside delivery. Only the delivery result controls progression. |

Start with **two engines total**, including the baseline, when comparison is enabled. Allow a higher configurable maximum within permissions, capacity and budget. Comparisons deliberately evaluate alternatives even when the first engine succeeds. Fallback remains a recovery mechanism for delivery.

## Isolation and comparability

1. Capture the original ticket, objective, prompt, evidence and source revisions, environment, test inputs and evaluation criteria. For an Implementer replay, start before its original edits. Recheck current permissions for every candidate. Report unavailable inputs and never broaden access to recreate a trial.
2. Keep candidates independent. Never give one engine another candidate's output. Pin the selected engine for each trial. Show failed or unavailable configurations explicitly without silently substituting another. Report differences in tools, permissions, retrieved evidence or environment. Exclude mismatched trials from equivalent comparisons.
3. Keep one [delivery Implementer](0031-single-implementer-per-ticket.md) per ticket. Evaluation implementations can edit and test separate [disposable checkouts](0097-workspace-environments.md) with independent branches, writable state and test resources. They cannot publish, post comments, change tickets, satisfy gates or initiate downstream work.
4. Preserve evaluation artifacts separately. A slow or failed trial never holds up the primary result. Only the delivery operation can advance through [controlled acceptance](0041-controlled-result-acceptance.md).

## Capacity and cost

Give delivery work priority. Apply [host and stage capacity](0098-tools-and-resources.md) to each execution. Queue trials when resources are scarce, label delayed runs and separate queue time from execution time. Skip comparisons that would exhaust resources or funds protected for delivery.

Show estimated incremental cost, quota use and missing prices before enabling recurring comparisons. Support an additional configurable spending or run-count cap for recurring trials. Apply [budget checks](0082-model-call-reservations.md) to each new call and attribute ticket-specific trials to the applicable execution, ticket, project and installation limits. Reusing a saved result incurs no new model charge.

## Results and operator feedback

Extend [hybrid evaluation](0055-hybrid-analyzer-evaluation.md) with a side-by-side view of structured findings, assumptions, citations, questions, changed files, diffs, test outcomes, elapsed time, token usage and costs. Compute field and test differences deterministically by default. No automatic model judge is required.

Offer an optional blind view that hides engine identities until assessment. Let the operator mark a preferred result, a tie or an inconclusive outcome and add notes. Aggregate comparable trials by agent, task type and engine. Show sample counts and failure rates separately from result quality.

A preference cannot replace an accepted result, promote a candidate's changes, publish work, alter routing weights or change the configured default. The operator can explicitly change future configuration. Reassessment of delivery work follows the normal workflow.

## Example — reviewing an unexpected clarification

1. The Analyzer asks a question about order export scope. The ticket waits for clarification. The operator chooses **Compare this result**.
2. AgentForge reuses the saved baseline and runs an alternative against the same authorized evidence. The alternative cites an existing export and explains why it would export all matching orders.
3. The console highlights the differing verdicts and evidence. The operator prefers the alternative. The original clarification wait remains intact until resolved or reassessed through the workflow.
