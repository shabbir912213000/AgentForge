# ADR 0087 — Artificial Analysis and AgentForge evaluation evidence

**Status** — Accepted. Discussion decisions 121–122 and 128–129 refine [weighted model ranking](0078-model-ranking.md).

**Later amendments**

- [0134 A25](0134-architecture-audit-resolutions.md#358--evaluation-and-promotion) · Supervised evaluation may start with no qualified model. Delivery still needs qualification, and no missing mandatory measure can be waived.

## 121 — Comparable evidence for each criterion

Use Artificial Analysis as the primary external benchmark source. The Model Router normalizes comparable measurements to 0–100 using fixed task-specific reference ranges, with higher scores preferred. A change in the candidate list alone must not change the scale. Apply the operator's per-agent weights from ADR 0078 after normalization and blending.

| Criterion | Evidence |
| --- | --- |
| Intelligence and quality | Artificial Analysis Intelligence Index, comparable AgentForge evaluations and rated outcomes. |
| Task suitability | Relevant individual benchmarks and task-specific evaluations. Keep the mapping configurable per agent. |
| Cost efficiency | Expected spend for a comparable complete task, including typical retries, at applicable connection prices. Unknown pricing earns no cost points and remains unknown in accounting. |
| Reliability | AgentForge execution history on comparable requests. Distinguish execution failures from task quality. |
| Speed | External performance measurements and observed latency for comparable workloads. |

For example, emphasize reasoning and instruction following for analysis, coding and terminal use for implementation, defect identification for review, tool use for QA and speed and cost for discovery. Preserve the metric name, units, source and methodology version. A coding pass rate and an Intelligence Index score measure different things.

## 122 — Blend comparable observations

For each measure with both sources, give internal evidence weight `n / (n + k)` and external evidence the remainder. The configurable starting value of `k` is **20**. Count only usable observations for the same task type, model version, effort and comparable conditions. Unrated work supplies no quality label. Keep [mandatory qualification](0062-analyzer-execution.md) independent of scoring.

| Internal observations | External share | Internal share |
| ---: | ---: | ---: |
| 0 | 100% | 0% |
| 5 | 80% | 20% |
| 20 | 50% | 50% |
| 80 | 20% | 80% |

Where only one source exists, use the available comparable evidence and disclose reduced confidence. Never fabricate an external reliability score or a successful internal evaluation. Keep unavailable measures visible. Calibrate reference ranges and blending against representative work.

## 128 — Score model and effort together

Each supported reasoning effort is a distinct candidate configuration. Match the provider model and version to the exact measured effort and retain the connection for observed performance and pricing. Never apply a maximum-effort score to a lower setting. Automatic effort selection compares only configurations within [task and execution limits](0088-model-execution.md).

## 129 — Synchronize benchmark data

Use a configurable Artificial Analysis Data API adapter with an operator-provided key held by the trusted connector. Respect the installation's data access, attribution and redistribution rights. Fetch benchmark metadata without transmitting project evidence. Store permitted, versioned snapshots locally with source and retrieval time. Refresh daily and on demand outside the dispatch path.

| Condition | Consequence |
| --- | --- |
| Temporary outage | Keep the last valid compatible snapshot, show its age and retry synchronization. |
| New version or effort lacks required scores | Show it in the catalog and defer [automatic promotion](0086-model-catalog.md). |
| Individual benchmark missing | Use remaining comparable evidence with reduced confidence if mandatory checks still pass. |
| Methodology changes | Recalculate comparisons on compatible versions. Preserve the original snapshot references and scores for past selections. |

This gives new models a starting assessment and lets project experience refine it. Benchmark coverage and release timing can delay adoption. An external ranking cannot confer permissions, establish billing terms or bypass a quality gate.
