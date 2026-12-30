# ADR 0077 — Intelligent model selection and switching

**Status** — Accepted. Discussion decision 96 selects Option C. This supersedes the single-model constraint in [decision 72](0062-analyzer-execution.md). [ADR 0078](0078-model-ranking.md) defines how eligible hosted models are ranked.

**Later amendments**

- [0144](0144-first-milestone-scope.md) · M1 uses one pinned model. Dynamic selection follows in F5.

## Decision

AgentForge dynamically selects a model from those approved for the agent and project. Consider task complexity, permitted data categories, availability, required context size, measured performance on comparable tasks and cost. Choose at initial dispatch and reassess when the current model can no longer perform the work. Models require no ordered fallback list. The [execution method policy](0091-execution-method-selection.md) governs the choice of native execution or an external runner separately.

Keep the approved candidate configurations and selection policy with the [workflow version](0006-workflow-versioning.md) for the run. Apply current restrictions and revocations immediately. [Automatic replacement within a family](0086-model-catalog.md) updates the pool for future runs. An installation can connect either or both initial providers. With a single eligible configuration there is no alternative to switch to.

Check [account entitlement and billing policy](0085-model-entitlements.md) independently for each connection. Follow [assignment and recovery rules](0088-model-execution.md) when eligibility changes.

## Responsibilities and handoff

1. The Orchestrator supplies the task, required capabilities, evidence categories, context needs and remaining limits. The runtime checks eligibility before comparing candidates. Exclude models that cannot satisfy mandatory quality, authorization, context or spending constraints. For the Analyzer, retain the [benchmark requirements](0062-analyzer-execution.md).
2. The runtime records the selected provider connection, model and configuration, attempt, selection policy version and reason. Obtain live availability and performance data in activities. Temporal replays the recorded selection without repeating a live choice.
3. Before each call, rebuild the necessary context from authorized evidence and current checkpoints. The Access Gateway enforces the destination's [data permissions and secret redaction](0076-model-provider-data-permissions.md). Never forward an unfiltered conversation to another connection. Switching cannot recover access denied to the agent itself.
4. If required input cannot be shared, context no longer fits, or the provider becomes unavailable or rate-limited, evaluate the remaining approved candidates. Record any change and its reason. Preserve operation identity, prior work, cost and retry counts. A switch cannot reset a limit or repeat a completed external action.
5. If no eligible candidate can finish, preserve progress and report the limiting condition to the operator. Follow the existing recovery rules for the cause. An execution failure produces no readiness verdict.

## Example and consequences

The Analyzer starts with a model permitted to read ticket descriptions. It then needs source code to check a disputed requirement. The agent has repository access, but the first connection cannot receive code. If a second approved model meets the quality and budget requirements and can receive all necessary inputs, AgentForge can switch and record why. Otherwise the code stays withheld.

Dynamic selection can keep useful work moving and avoid unnecessary cost. It requires comparable performance evidence and a visible explanation for each choice.
