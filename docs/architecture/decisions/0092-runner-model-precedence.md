# ADR 0092 — Execution policy determines model selection

**Status** — Accepted. Discussion decision 133 selects Option C with configurable minimum model quality thresholds per agent.

**Later amendments**

- [0134 A25](0134-architecture-audit-resolutions.md#358--evaluation-and-promotion) · Supervised evaluation may start with no qualified model. Delivery still needs qualification, and no missing mandatory measure can be waived.

## Eligibility before preference

For assignments that need a model, the runtime identifies supported combinations of execution method, provider connection, model version and reasoning effort within the run's approved scope. Apply the existing [eligibility checks](0078-model-ranking.md), [billing policy](0085-model-entitlements.md) and [runner restrictions](0089-hybrid-agent-execution.md) before comparing candidates.

The operator can set a minimum model quality threshold independently per agent. Apply it to the normalized intelligence and quality measure for the relevant [model version, effort and task](0087-model-benchmarks.md) before weighting. A candidate must meet or exceed the configured minimum. If evidence cannot establish that it meets the minimum, report the gap and exclude it. Lower cost or faster responses cannot offset a quality failure. Mandatory checks, including [Analyzer qualification](0062-analyzer-execution.md), still apply regardless of the threshold.

## Selection

The [execution method policy](0091-execution-method-selection.md) determines which eligible choices compete. There is no separate precedence setting.

| Policy | How the runtime chooses |
| --- | --- |
| Fixed | Rank eligible models and efforts within the specified method only. Wait if none qualifies. |
| Ordered fallback | Use the first configured method with a qualifying combination. Rank eligible models and efforts within that method. Skip methods with no qualifying choice. |
| Dynamic | Compare eligible method, model and effort combinations together. Account for runner-specific performance on comparable assignments, including differences in tool use and context management. |

Record the selection, threshold, quality evidence and exclusions. Manual overrides must pass the same checks. If no combination qualifies, preserve progress and explain the obstacle to the operator. Recheck eligibility before dispatch. Follow the existing [safe handoff rules](0091-execution-method-selection.md) if execution has begun.

## Example and trade-off

An Implementer has Ordered fallback and a minimum quality of 85. The first runner's only model scores 84 for quality and 91 overall. It fails the threshold. The second runner offers a model with quality 89 and an overall score of 86. It qualifies, so the runtime selects it even if a third method could score higher overall. These numbers are illustrative.

This keeps a configured runner order predictable while allowing Dynamic selection to compare the full set. A high minimum can reduce availability, especially for newly released models with incomplete evidence.
