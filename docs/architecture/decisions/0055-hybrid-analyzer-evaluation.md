# ADR 0055 — Hybrid evaluation of the Implementation Analyzer

**Status** — Accepted. Option C combines automated benchmarks with operator feedback on real analyses.

**Later amendments**

- [0143](0143-evidence-thresholds.md) · Reviewed results count toward the evidence needed for automatic implementation.

## Decision

Start collecting evaluation data in the first read-only milestone. Use a small set of representative cases to compare the Analyzer's decisions against expected outcomes. Let operators identify mistakes and useful examples from real tickets in the console. Defer advanced evaluation infrastructure until there is enough evidence to justify it.

Evaluate [best-effort readiness](0001-best-effort-readiness.md) against the evidence and policy available at the time. A case can allow several defensible low-risk choices. Record what the Analyzer needed to establish, which assumptions were acceptable and which uncertainties required clarification or blocked access.

[Analyzer execution and model selection](0062-analyzer-execution.md) defines how benchmark results guide model changes.

## Evidence and feedback

1. AgentForge links each evaluation to the [versioned result](0041-controlled-result-acceptance.md), ticket and evidence revisions, readiness policy, model, prompt and agent configuration. Record execution time, token usage and estimated cost.
2. The console lets the operator choose **Agree**, **Disagree** with an explanation, or **Partially agree** with the specific findings identified. Preserve the original result alongside the feedback. An unrated result provides no evidence of agreement.
3. Reviewed examples can become reusable benchmark cases. Keep real ticket evidence within its authorized project scope. Use fictional examples in public fixtures.
4. When comparing models, prompts or configurations, run the same cases against the same evidence revisions. Check the structured verdict and expected findings automatically. Surface differences that require human judgment, including the quality of an explanation.

Use the [engine comparison controls](0095-engine-comparisons.md) to replay saved analyses or evaluate independent alternatives alongside delivery. Feedback stays in AgentForge. A rating alone cannot change an accepted verdict, authorize progression or update the tracker. If the operator supplies new evidence, follow the existing [reassessment rules](0007-evidence-and-rework.md).

## What to measure

| Measure | Evaluation question |
| --- | --- |
| False readiness | Did the Analyzer return `ReadyForImplementation` despite a material unresolved decision or missing prerequisite? |
| Incorrect no-work verdict | Did the Analyzer return `NoImplementationRequired` while a requirement still needed work on the assigned target? |
| Unnecessary clarification | Did it ask about an answered question or a low-risk choice it could reasonably make? |
| Evidence quality | Do the cited sources support the conclusions? |
| Assumption quality | Did the Analyzer explain the choice, alternatives and impact of being wrong? |
| Missed requirements | Which relevant instructions or constraints did the analysis overlook? |
| Cost and latency | How much did the analysis cost and how long did it take? |

Report execution failures separately from verdicts. Keep false readiness and unnecessary clarification visible independently. A model that always asks for clarification can avoid false readiness while creating unnecessary waits.

## Example — identical ambiguity, different consequences

For an export of authorized orders, accept a justified low-risk scope choice. For a refund with the same ambiguity, expect clarification before selecting orders. If the export verdict is sound but its explanation overlooks an acceptance criterion, the operator can select **Partially agree** and flag the omission for future comparisons.

## Consequences

Repeatable cases expose regressions while operator feedback reveals situations the benchmark missed. Maintaining representative cases takes effort. Feedback from selected tickets alone cannot establish overall accuracy.
