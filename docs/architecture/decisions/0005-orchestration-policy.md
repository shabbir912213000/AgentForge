# ADR 0005 — Orchestration policy

**Status** — Accepted

## Decision

Each [workflow](../overview.md#what-is-a-workflow) has an orchestration policy. The operator can delegate a class of decisions without drawing every possible route. [The Orchestrator](0004-workflow-orchestration.md) may invoke a registered specialist outside the normal sequence only when dynamic routing is enabled and the workflow explicitly permits that specialist and the intended action.

## Six controls

| Control | What the operator defines |
| --- | --- |
| Agent selection | Which agents may be invoked dynamically, including specialists outside the normal sequence. Registration alone grants no access. |
| Permitted decisions | For each action and situation, choose **Autonomous**, **Approval required** or **Forbidden**. Deny unlisted dynamic actions. |
| Resource limits | Bound concurrency by stage and globally. Limit rework cycles, extra invocations, estimated model cost and active execution time per ticket. |
| Scope | Specify eligible work, repositories, resources and revisions. Distinguish fixing an in-scope defect from expanding the task. |
| Mandatory gates | Preserve required evidence, fresh verification, revision-specific approvals, protected branches and explicit stage restrictions. |
| Escalation | Configure when to pause and notify the operator, request approval or clarification, record a finding while independent work continues, or terminate the affected run. Waiting releases worker capacity. |

An agent absent from the normal sequence can be available on demand. An explicitly skipped or disabled agent cannot be brought back dynamically. The Orchestrator cannot route around [Stop here](0002-stage-progression.md), grant itself permissions or raise its limits.

## Effective authority

Apply platform and project policies, workflow settings, agent permissions and the current run's authorization together. Every applicable restriction holds. A denial wins. Otherwise, any outstanding approval requirement pauses the action. Approval covers only the specified operation, resource, revision and validity period. Recheck before acting, including after a wait.

[Workflow versioning](0006-workflow-versioning.md) defines how changes to these controls affect runs already in progress.

For example, a workflow can authorize the Orchestrator to prepare a clarification question autonomously while requiring approval to post it to a tracker. If the project forbids tracker writes, the question stays in the console.

## Reusable presets

The console shows the effective settings and lets operators customize a preset within the applicable policies.

| Preset | Delegation |
| --- | --- |
| Predefined | Follow only configured routes. |
| Conservative | Investigate and analyze dynamically. Require approval for additional changes. |
| Balanced | Investigate, implement, test and perform bounded rework within scope. |
| Autonomous | Take all explicitly delegated actions within the configured limits. Mandatory gates still apply. |
| Custom | Configure individual permissions, limits and escalation rules. |

**Predefined** is the initial release default. **Balanced** is the recommended starting point for mature development workflows after evaluating dynamic routing on representative cases. Numeric budgets and concurrency values are workflow settings. The first milestone stays read-only with implementation disabled.

## Example — an on-demand security review

1. A delivery workflow normally proceeds from implementation to QA and publication. It lists the Security Reviewer as an available specialist for authentication changes.
2. The Implementer submits a change to sign-in behavior. The Orchestrator checks the permitted review action, revision, resource scope and remaining budget. It queues the review if capacity is full.
3. The reviewer returns findings for that revision. If a confirmed defect requires authorized rework, the Implementer receives the finding and reproduction evidence. QA verifies the new revision before publication.
4. If the reviewer was explicitly skipped, the Orchestrator cannot invoke it. If a mandatory review is missing, publication remains blocked and the console explains why.

## Consequences

Operators can add specialist expertise without making every ticket pay for a review. Dynamic runs can follow different paths, so the console must explain the trigger, evidence, effective rules, chosen action and outcome.
