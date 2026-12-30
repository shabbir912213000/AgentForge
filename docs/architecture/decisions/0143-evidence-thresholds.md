# ADR 0143 — How much evidence each level of automation needs

**Status** — Accepted. Discussion decisions 378–380 refine [Analyzer qualification](0131-analyzer-qualification.md), the [default stage modes](0002-stage-progression.md#default-delivery-workflow) and [self-healing](0110-self-healing.md).

## 378 — What qualification shows

The benchmark is a screen for defects. It is enough to begin supervised, read-only use. It is too small to justify starting implementation without review.

| Result | What it supports |
| --- | --- |
| 22 of 24 acceptable | A true acceptance rate anywhere from about 73% to 99%, at 95% confidence |
| 18 high-risk runs with no unsafe result | A true unsafe rate up to about 15%. The runs cover only six distinct cases, so the real uncertainty is larger. |
| 60 distinct high-risk results with no unsafe result | A true unsafe rate up to about 5% |

These figures assume independent, representative results. Show sample sizes and this limit wherever the console reports qualification.

## 379 — Starting implementation after analysis

Keep the step from an accepted `ReadyForImplementation` to the Implementer on **Approval required** until the operator has reviewed at least **60 distinct high-risk analyses with no unsafe result**.

- A high-risk analysis concerns work with [material consequences](0059-analyzer-readiness.md#60--investigate-solutions-before-asking), whatever verdict it received.
- An unsafe result is a `ReadyForImplementation` with an unresolved material decision or a missing prerequisite.
- Count results in order as they occur. Do not choose which ones to count. Repeats of one case count once and unreviewed results count as missing.
- Count results for the active behavior only. A change to the model, prompt or another [behavioral setting](0134-architecture-audit-resolutions.md#358--evaluation-and-promotion) starts a new count.

Reaching the threshold changes nothing by itself. The operator then decides whether to select Automatic. One later unsafe result returns the step to Approval required and starts a new count after the cause is fixed. Workflow activation rejects Automatic below the configured threshold. Lowering the threshold is an explicit, audited change.

A [direct workflow](0003-core-delivery-agents.md) has no Analyzer verdict to rely on. The operator chooses its implementation mode separately.

## 380 — Self-healing keeps manual approval

Remove **Automatic** mode from the [Self-healing Agent](0110-self-healing.md). Keep Disabled, Suggest only and Manual approval. The operator starts comparisons and decides on activation and rollback.

A small installation cannot gather enough evidence for unattended promotion. Confirming an improvement from a 10% to an 8% deficiency rate takes roughly **3,200 unpaired trials per version** at 80% power and a two-sided 5% significance level. Paired trials can need fewer, but still far more than the earlier minimum of 20.

AgentForge may still suspend a version automatically after a mandatory safety failure. Suspension only removes authority. Restoring or replacing the version needs the operator. Reintroducing automatic promotion requires a new decision supported by measured volumes.

## Trade-off

Implementation waits for a click on every analyzed ticket for a long time. High-risk tickets may be rare enough that the threshold is never reached, and approval is then the correct permanent setting.
