# ADR 0078 — Ranking eligible hosted models

**Status** — Accepted. Discussion decision 97 selects Option C, with configurable weights per agent and a manual model override for a run. The current deployment uses hosted models only.

**Later amendments**

- [0134 A25](0134-architecture-audit-resolutions.md#358--evaluation-and-promotion) · Supervised evaluation may start with no qualified model. Delivery still needs qualification, and no missing mandatory measure can be waived.
- [0144](0144-first-milestone-scope.md) · M1 has one candidate, so ranking follows in F5.

## Decision

The Model Router is an internal runtime component. Start with deterministic scoring. Introduce optional AI-assisted assessment only if evaluation shows that scoring alone cannot reliably distinguish suitable candidates. Routing requires no separate agent or additional model call initially.

### Eligibility before ranking

1. The Orchestrator supplies the task, agent, required capabilities, context needs, evidence categories and remaining limits. Use the [versioned selection policy and approved candidate pool](0077-intelligent-model-selection.md) for the run.
2. Exclude candidates that fail availability, authorization, [provider data permissions](0076-model-provider-data-permissions.md), context capacity, required capabilities, minimum quality or budget checks. Retain the [Analyzer qualification rules](0062-analyzer-execution.md). No score can compensate for a failed prerequisite.
3. If no approved hosted model qualifies, preserve progress and report the limiting condition. Keep restricted evidence withheld. If one qualifies, a comparison is unnecessary.

### Scoring

Use comparable scores from 0 to 100, with higher values always preferable. Multiply each score by its share of the total weight and sum the contributions. The operator can adjust weights per agent.

| Criterion | Initial weight | Evidence |
| --- | ---: | --- |
| Intelligence and quality | 35% | Artificial Analysis Intelligence Index, comparable evaluations and operator feedback |
| Capability and task suitability | 25% | Relevant individual benchmarks and AgentForge evaluations for the task |
| Cost efficiency | 15% | Estimated cost for the expected workload. [Missing pricing](0081-unknown-model-costs.md) cannot improve a model's score. |
| Reliability | 15% | Successful execution on comparable requests |
| Speed | 10% | Artificial Analysis performance data and observed latency |

Apply [versioned benchmark and operational evidence](0087-model-benchmarks.md) separately for each model and reasoning effort. Use [billing eligibility](0085-model-entitlements.md) before ranking and the [assignment rules](0088-model-execution.md) for ties, stability and recovery.

### Selection and overrides

Apply the [per-agent quality threshold and execution policy](0092-runner-model-precedence.md) to determine which candidates compete. Select the highest-ranked eligible choice within that scope. The operator may select a different eligible model for this agent in a specific run without changing the saved weights. An ineligible override cannot be honored. Explain the failed check and let the operator revise the selection or return to automatic routing.

Record the candidate set, eligibility decisions, scores, weights, reasons for selection or rejection, any operator override and the model actually used. Recheck current restrictions before each call. If routing must be repeated, follow [model switching and recovery](0077-intelligent-model-selection.md) without resetting spending or retry limits.

## Example — three eligible hosted models

These scores illustrate the calculation and are not provider measurements.

| Model | Quality | Suitability | Cost efficiency | Reliability | Speed | Weighted score |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| A | 95 | 95 | 40 | 95 | 60 | 83.25 |
| B | 90 | 90 | 80 | 95 | 85 | 88.75 |
| C | 75 | 70 | 95 | 90 | 95 | 81.00 |

The router selects B. If B cannot receive a required attachment, the Gateway withholds it and the router excludes B before ranking. A wins among the remaining eligible candidates.

## Consequences

The operator can inspect a recommendation and tune trade-offs by agent. Scores can mislead when tasks differ or observations are sparse. Evaluate changes against representative cases before adopting new weights or additional AI-assisted routing.
