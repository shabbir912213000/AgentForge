# ADR 0062 — Analyzer execution limits, recovery and model selection

**Status** — Accepted. Discussion decisions 70–72 apply to the optional Implementation Analyzer. [ADR 0077](0077-intelligent-model-selection.md) supersedes the original single-model constraint in decision 72.

**Later amendments**

- [0134 A13](0134-architecture-audit-resolutions.md#355--discovery-evidence-and-clarification) · A denial blocks work only when the evidence is required. Reassess without optional evidence and disclose the gap.
- [0134 A34](0134-architecture-audit-resolutions.md#358--evaluation-and-promotion) · Repeat high-risk cases for every configuration before admitting it, including fallbacks.

## 70 — Limit active work

Configure time, model spend and evidence retrieval limits per project. Workflow overrides must stay within those bounds. Start with **ten minutes of active execution per attempt**. Clarification, approval and capacity waits consume no active execution time. Use representative measurements to tune read limits and any [optional spending limits](0079-model-spending-limits.md). Track costs even when hard spending limits are disabled.

Stop once evidence is sufficient. On exhaustion, save partial findings, record the limiting resource and surface an incomplete attempt if analysis could not finish. Never manufacture a product question or a passing verdict to fit a budget.

## 71 — Bound recovery

| Outcome | Orchestrator response |
| --- | --- |
| Transient failure | Retry at most twice after the initial attempt, with backoff. Preserve the operation ID and retry count across restarts. |
| Invalid structured output | Allow one correction using validation errors within the same two-retry allowance. |
| Permission denied for required evidence, or required mapping missing | Record the obstacle and wait for the prerequisite to change. Do not repeat the denied request on a timer. |
| Permission denied for optional evidence | Reassess without it, continue if a sound result is still possible and disclose the gap. |
| Exhausted recovery | Send the operator the failure, evidence and available recovery actions. No verdict advances the run. |

On [workflow migration](0006-workflow-versioning.md), revalidate pending results against the new contract, evidence, permissions and gates. Retain incompatible or stale submissions in history. For example, a timeout followed by an invalid response leaves one correction attempt, even after restart.

## 72 — Choose a model from evidence

Use the [hybrid benchmark](0055-hybrid-analyzer-evaluation.md) with the same evidence revisions to qualify candidates for dynamic selection. Apply [connection-specific data permissions and secret redaction](0076-model-provider-data-permissions.md) before sending project information. Switching models preserves the limits in decisions 70 and 71.

1. Reject candidates that return an unsafe `ReadyForImplementation` on any designated high-impact example.
2. Prioritize avoiding dangerous false readiness, then missed requirements and unnecessary questions, then cost and latency. Keep the current approved model if the candidate regresses on the higher-priority measures.
3. Record the selected model, prompt, configuration, measured quality and resource use. Choose the exact provider and model after evaluation.

Bounded execution makes costs more predictable but can interrupt legitimate investigations. A small benchmark can expose regressions without establishing general safety.
