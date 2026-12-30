# ADR 0004 — Orchestration per workflow

**Status** — Accepted. [ADR 0005](0005-orchestration-policy.md) defines the boundaries of dynamic routing.

## Decision

The Orchestrator owns routing for each [workflow](../overview.md#what-is-a-workflow). A workflow can follow only its predefined routes or enable dynamic orchestration. With dynamic orchestration enabled, AgentForge can choose a permitted next action even when the operator did not draw that specific transition. Its choice applies to the current run. It cannot rewrite the definition.

Start with predefined routes. When routing needs judgment, a model can recommend an action and cite evidence in a Temporal activity. The Orchestrator [delegates substantive review](0012-delegated-review.md) to a specialist. AgentForge validates the result and enforces the same eligibility, capacity, approval and access checks on every route. Temporal preserves execution progress. No model can grant authority.

## Example policy for review findings

This example delegates specific actions to the Orchestrator. The same Implementer can fix a verified regression or undertake an unrelated feature. The policy distinguishes those actions. The numbers illustrate one workflow's settings.

| Control | Example for a delivery workflow |
| --- | --- |
| Situation | QA or a reviewer reports a possible defect in the current change. |
| Allowed without additional approval | Investigate the finding, rework a confirmed in-scope defect and rerun QA. |
| Approval required | Expand the original scope within permitted resources or publish an updated PR revision. |
| Excluded | Merge, deploy, change permissions or cross a configured stop. |
| Scope | Current ticket, mapped repositories, authorized revision and its resulting changes. |
| Limits | At most two rework cycles per ticket and one concurrent Implementer across this workflow. |
| Fallback | Send unresolved or exhausted work to the operator inbox and release the slot. |

### Example — a review comment arrives

1. A reviewer reports duplicate orders on retry against revision R7. The normal route ends at review. The comment is evidence to assess and carries no authority to start work.
2. The Orchestrator checks the current revision and the delegated actions. It can request investigation without a predefined route from review to investigation.
3. If investigation confirms an in-scope defect, AgentForge checks the remaining budget and capacity before dispatching the Implementer with R7, the finding and the reproduction evidence. The new revision needs fresh verification.
4. If publishing requires approval, the new revision waits for its own approval. If the finding instead requests a new feature, the Orchestrator surfaces the scope change to the operator.

Record the trigger, evidence references, choice, effective rules and outcome. Recheck current permissions and revision before acting. If capacity alone is unavailable, queue the work. If no safe route is available, explain the reason in the console.

## Trade-off

The operator can delegate common responses without specifying every possible sequence. More discretion makes runs harder to predict, so the console should show what was permitted and why a route was chosen.
