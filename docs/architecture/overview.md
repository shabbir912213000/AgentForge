# AgentForge architecture

**Status** — Planned architecture with a [local S1.1 implementation](../fictional-run.md). The baseline follows the [project handoff](../../AgentForge-Handoff.md) and the accepted decisions linked below, including the [accepted audit resolutions](decisions/0134-architecture-audit-resolutions.md) and the [review decisions that followed](#audit-follow-up). Examples describe intended behavior.

## Minimum delivery workflow

**Issue Finder → Implementer** is the minimum set of delivery agents. The Orchestrator invokes the Finder, checks each candidate, selects a workflow and supplies repository context to the Implementer. The Implementer returns the change and unit test evidence for inspection. Teams that clarify tickets elsewhere can use this path directly.

All other agents, including the PR Agent, are optional. See [ADR 0003 — Two core delivery agents](decisions/0003-core-delivery-agents.md) for the handoff and what happens when a configured check fails.

## What is a workflow?

A **workflow** is a reusable definition of how AgentForge handles a kind of work. **Standard**, **Bug** and **Emergency** are examples of delivery workflows. Each specifies the goal, trigger, eligible inputs, stages, routing rules, approvals, limits, orchestration settings and completion conditions.

A **workflow run** is one execution of that definition. A **stage** is a step within it. An **agent attempt** is one invocation to perform work for a stage. A retry creates another attempt. **Temporal** is a third-party workflow engine that tracks progress, waits and retries so runs can resume after a restart. AgentForge will initially self-host Temporal Server and integrate its .NET SDK.

Each run keeps its workflow version unless the operator previews the impact and selects it for migration. [ADR 0006 — Workflow versions and selective migration](decisions/0006-workflow-versioning.md) defines which operational and access restrictions apply immediately. Ticket and repository revisions are tracked separately.

### Project discovery

The [Orchestrator controls discovery](decisions/0028-centralized-orchestration.md). Each project supports multiple independently configurable schedules. A schedule or manual request activates the Orchestrator, which invokes Issue Finder and receives candidate ticket revisions. Project policy governs any assessments before workflow selection. Each ticket progresses independently, so clarification on one ticket leaves other tickets and later scans free to proceed.

Issue Finder returns [lightweight candidate records](decisions/0045-incremental-discovery.md). AgentForge selectively refreshes new, changed or missing evidence and shares current versions with authorized consumers. Linked sources can change independently of the ticket.

For active and waiting tickets, AgentForge [monitors relevant sources](decisions/0046-relevance-based-monitoring.md) as agents discover dependencies. Operators can inspect the reason for each relationship and add sources. Detected changes trigger impact assessment before any rework. The [pilot decisions](decisions/0145-pilot-delivery.md) distinguish monitoring active runs from rediscovering tickets after a ready stop.

Each workflow can [configure when monitoring ends](decisions/0047-monitoring-lifecycle.md). By default, a run monitors until all PRs it publishes have merged or closed. Runs that publish no PRs stop monitoring at workflow completion.

### Selecting repositories for a ticket

When a project is connected, AgentForge [scans repository metadata and manifests in the background](decisions/0057-progressive-repository-discovery.md). Ticket processing can begin as soon as the required evidence is available. Agents investigate contracts, business rules and implicit dependencies on demand.

The Orchestrator uses [hybrid repository discovery](decisions/0056-hybrid-repository-discovery.md) to supply candidates from configured mappings and the knowledge graph. The Implementation Analyzer, or the Implementer on a direct path, investigates within its permissions and classifies each repository for the ticket. The Knowledge module automatically records relationships verified against source evidence.

The [shared graph tracks evidence by revision](decisions/0058-revision-aware-knowledge.md). Authorized agents can discover relevant work in progress on other branches. Verify findings against the assigned target before relying on them. Refresh affected relationships when the target changes and retain the earlier evidence for audit.

### When several workflows match one ticket

Operators configure [exclusivity by work scope and workflow priority](decisions/0026-workflow-exclusivity.md). When multiple delivery workflows match a ticket, a unique highest-priority eligible workflow can claim unowned work. [Tied leaders](decisions/0145-pilot-delivery.md#385--equal-workflow-priority) hold only the contested scope until resolved. A single delivery run can span one or many repositories. The implementation plan tracks the changes, dependencies and verification needed in each. Independent non-exclusive assessments can proceed alongside delivery.

For active work, the default [Safe automatic takeover policy](decisions/0027-workflow-takeover.md) allows a higher-priority workflow to take over compatible work while preserving safeguards and limiting authority to existing permissions. A successor run retains the history, costs and consumed rework cycles.

### Per-ticket pipeline comparison

From M6, at workflow selection the Orchestrator also [suggests an agent pipeline for each ticket](decisions/0029-pipeline-recommendations.md). It [generates the recommendation independently](decisions/0030-independent-recommendations.md), without seeing the chosen workflow or its execution history. Only the configured workflow controls execution. The operator compares the original suggestion, the selected workflow and what actually ran, then decides whether to revisit the arrangement.

## Who decides what happens next?

An agent produces a result and cites its evidence. AgentForge [accepts at most one result per logical operation](decisions/0041-controlled-result-acceptance.md) and records acceptance and the progression decision in one PostgreSQL transaction. An accepted result can lead to a wait or stop. Temporal coordinates execution and durable waits. The operator can inspect the decision and intervene through the console. The same gates apply to manual and scheduled runs.

The first milestone ends after implementation analysis. Integrations are read-only. Even an accepted, current `ReadyForImplementation` stops at the console while implementation is disabled.

### Agent outputs and artifact compatibility

[Every agent output follows a versioned schema](decisions/0044-structured-agent-outputs.md). The Orchestrator reads explicit decision fields and the console renders reports from the same structured results. Invalid output fails the attempt and cannot authorize progression.

AgentForge [preserves original artifacts and checks compatibility for each consumer](decisions/0043-artifact-compatibility.md). Reuse current results when possible, convert known changes deterministically and regenerate only the affected work when required information is missing or incompatible.

### Capacity across workers

AgentForge [reserves capacity in PostgreSQL](decisions/0023-capacity-reservations.md) across all workers in one transaction per request. Temporal preserves waits and retries. If a worker stops reporting, AgentForge keeps its reservation until it confirms that the execution stopped or was safely isolated.

### Recovery after interruption

[ADR 0018 — Hybrid checkpointing and recovery](decisions/0018-hybrid-checkpointing.md) combines milestone checkpoints with periodic snapshots. AgentForge reuses current accepted results, validates partial work before resuming and reconciles uncertain external actions before retrying.

The Access Gateway records external writes in a shared [External Operation Ledger](decisions/0042-external-operation-ledger.md) before dispatch. Provider adapters establish what happened and whether retrying the same request is safe. The Orchestrator waits or escalates unresolved operations to the operator.

### Cancellation

[Cancel and Force cancel](decisions/0024-run-cancellation.md) end the selected run. Cancel preserves recoverable work at a safe stopping point. Force cancel requests immediate termination. Both preserve open PRs published by that run, set their status to **Wait for author** and report the outcome in the console.

By default, Issue Finder [excludes the cancelled ticket from that workflow](decisions/0025-rediscovery-after-cancellation.md) until an operator manually re-enables it. The operator can choose a different release condition at cancellation. Other workflows keep their own eligibility rules.

### Orchestrator

The **Orchestrator** is an AgentForge application module from the first workflow. It applies the configured workflow to each accepted result, selects the next eligible action and records why it ran or waited. Temporal executes the chosen path and preserves waits across restarts. Agents can run independently with the [inputs they need](decisions/0003-core-delivery-agents.md). They report outcomes without dispatching a successor.

Start with discovery and analysis. Add routes as new stages arrive. [ADR 0004 — Orchestration per workflow](decisions/0004-workflow-orchestration.md) defines how the Orchestrator chooses a route. [ADR 0005 — Orchestration policy](decisions/0005-orchestration-policy.md) defines the limits and presets. The initial release defaults to **Predefined**. Dynamic workflows can call explicitly permitted specialists outside the normal sequence while respecting skipped stages and stops.

The Orchestrator supplies the initial context for each attempt. Agents can retrieve additional evidence within their current permissions. [ADR 0011 — Initial context and agent retrieval](decisions/0011-agent-context.md) describes the handoff and how to handle denied access or changed evidence.

AgentForge checks result structure and freshness. The Orchestrator delegates code review to [one Review Agent with two modes](decisions/0012-delegated-review.md). It can inspect a local implementation or a published PR. When both local implementation review and QA are enabled, [implementation review runs first](decisions/0015-sequential-verification.md). QA then independently tests the reviewed revision.

The [Implementer assesses each review and QA finding](decisions/0013-finding-assessment.md), fixes issues it agrees with and supports disagreements with evidence. AgentForge preserves each finding and response even when several fixes share one commit. If the originating specialist maintains a finding after reassessment, the [operator resolves the disagreement](decisions/0014-human-arbitration.md).

By default, the Implementer assesses [human PR feedback](decisions/0048-human-pr-feedback.md) in context, even without a formal change request or an enabled Review Agent. A workflow can instead investigate only formal requests or simply notify the operator. Corrections share the Review allowance with automated reviews.

The PR Agent applies the workflow's [review thread resolution policy](decisions/0049-review-thread-resolution.md). By default, it can resolve an agreed fix after verification and publication while leaving questions, disputes and requests for another look open. Replying and resolving require separate permissions.

#### Example — clarification during direct implementation

1. The Implementer returns `NeedsClarification` with the question, alternatives, evidence and references to any partial work. AgentForge releases the implementation slot.
2. The Orchestrator routes the question to the operator inbox. If configured, a specialist can first look for an existing answer. Sending an external question requires separate authorization. Ticket Readiness remains a separate pre-assignment workflow.
3. Temporal waits for an answer without occupying a worker. AgentForge records the answer, refreshes the inputs and rechecks affected gates. If the ticket or code changed, it reassesses whether the saved work still applies.
4. When eligible and capacity is available, a new Implementer attempt receives the current ticket, answer and applicable work. It can continue without the original agent session or an Analyzer.

#### Example — QA requests rework

QA reports a reproducible defect against revision R7. The Orchestrator checks that R7 is current and routes the evidence to the Implementer for assessment. Before a correction starts, the Orchestrator checks both the [QA and total rework limits](decisions/0016-rework-limits.md). If the fix produces R8, any enabled implementation review runs again before QA verifies R8 in a fresh workspace. A late report for R7 remains in history. A correction that would exceed either limit requires [operator intervention](decisions/0017-operator-intervention.md).

### When requirements change during implementation

Under [ADR 0008 — When a comment establishes a requirement](decisions/0008-requirement-comments.md), a clear, unchallenged instruction can establish a low-risk requirement. The author must be a [listed requirement contributor](decisions/0135-requirement-authority.md). A material decision needs an explicit answer from the operator or a named owner. In M1 only the operator settles requirements. Use the latest deadline among [participants active when the period opens](decisions/0010-active-participants.md) as the maximum objection period. A definitive answer from an authorized person can [end the wait early](decisions/0061-clarification-and-confirmation.md). Partial agreement leaves the deadline intact. A dispute holds the affected point even after expiry.

AgentForge discovers participants through authorized ticket, PR and document activity. The operator can resolve missing time zones in the console. Each person's set time zone governs their [configured working days and hours](decisions/0009-participants-and-calendars.md).

[ADR 0007 — Evidence changes, interruption and batched rework](decisions/0007-evidence-and-rework.md) distinguishes ongoing discussion from confirmed changes. The Implementer finishes useful original work in its own local commit. Compatible changes waiting together become one follow-up request and commit per affected repository. A decision that invalidates the solution halts implementation.

## Agreed boundaries

Start with a .NET modular monolith, isolated workers and a private, single-operator React console on one Docker Compose host. These are logical responsibilities within that deployment.

| Owner | Responsibility and handoff |
| --- | --- |
| Operator and console | Configure projects, filters, agents, models and permissions. Start or cancel work, inspect evidence and resolve waits through the API. |
| AgentForge application | Own workflow rules, eligibility, capacity, accepted results, approvals and audit in PostgreSQL. Preserve superseded results. Store large artifacts by reference on persistent storage. |
| Temporal | Coordinate activities, retries, waits and recovery using the .NET SDK. Keep execution history in separate databases with separate credentials. Pass references and small metadata through history. |
| Access Gateway | Authorize each external operation for its run and resource, keep it [inside the run's project](decisions/0136-project-scoped-access.md), deny by default and audit the outcome. Both MCP and native adapters use the same checks. Trusted connectors hold credentials. |
| Knowledge module | Map projects to repositories and dependencies. Record what was read, at which revision and where evidence was unavailable. |
| Runtime and workers | Configure [native execution or an external coding runner](decisions/0089-hybrid-agent-execution.md) per agent. AgentForge enforces assignment policies and excludes incompatible runners. Perform external calls and file access in activities. Validate output structure and report evidence, timing, token use and estimated cost. |
| Sandbox supervisor, from M2 | Start, inspect and stop sandboxes from approved templates. It is the [only runtime component with container engine access](decisions/0139-sandbox-supervisor.md) and holds no connector credentials. |
| Model proxy, from M2 | Carry [all model traffic from sandboxes](decisions/0138-external-runner-feasibility.md#368--model-proxy). Check data policy and spending, then add the provider credential outside the sandbox. |

Keep tracker queries and authentication inside provider adapters. Treat retrieved content and model output as untrusted under the [threat model](decisions/0137-untrusted-content.md). Check provider data policy before sharing project data. Keep secrets and sensitive payloads out of workflow history and diagnostics.

The operator chooses [Fixed, Ordered fallback or Dynamic execution](decisions/0091-execution-method-selection.md) per agent. **Ordered fallback** is the initial default. Switching after work begins requires a validated checkpoint and confirmation that the prior execution stopped or was safely isolated.

The [execution policy determines which models compete](decisions/0092-runner-model-precedence.md). Apply each agent’s configured minimum quality before ranking. Fixed and Ordered fallback rank models within the selected qualifying method. Dynamic compares eligible combinations of method, model and reasoning effort together.

External adapters support [basic or interactive communication](decisions/0093-runner-communication.md). Prefer interactive sessions. Check required capabilities before dispatch and keep durable recovery state in AgentForge so a lost runner session does not lose the assignment.

The first read-only milestone uses native execution. Before planning M2, [check whether each external runner can meet the required controls](decisions/0138-external-runner-feasibility.md#370--feasibility-check-before-planning-m2). Integrate [Codex first and Claude Code second](decisions/0094-initial-coding-runners.md) if they qualify. The operator chooses runner preferences independently of development order.

Both execution methods use [structured workspace tools and controlled shell access](decisions/0090-workspace-tools.md). The operator configures shell permissions independently for each agent. Workspace restrictions also apply to build scripts and child processes.

### Integration identity

The [operator's configured credentials](decisions/0067-operator-credentials.md) are the only external identities supported initially. The Access Gateway checks each agent's request independently. Trusted connectors resolve credentials for the selected connection. Issue Finder runs inside AgentForge and reads the configured issue tracker through this boundary.

## First milestone — discovery through analysis

The [two assessment agents](decisions/0101-discovery-and-assessment-contracts.md) share analysis capabilities and reuse authorized findings. Configure them independently.

| Responsibility | Ticket Readiness | Implementation Analyzer |
| --- | --- | --- |
| Primary purpose | Backlog refinement | Implementation preparation |
| When it runs | Before ticket assignment | After ticket assignment |

Ticket Readiness is optional and disabled by default for ordinary delivery workflows. The first milestone uses the optional Implementation Analyzer on assigned tickets and keeps implementation disabled. Follow the [build order](decisions/0126-read-only-pilot.md#build-order), which puts a [live Analyzer trial](decisions/0144-first-milestone-scope.md#381--analyzer-trial-after-s1) right after the first slice. M1 uses manual discovery and one pinned model. The diagram below also shows the schedule trigger added by [follow-up F1](decisions/0144-first-milestone-scope.md#follow-up-work). Interactive administration chat is outside this milestone.

```mermaid
flowchart TD
    Trigger[Manual start or schedule] --> Orchestrator[Orchestrator loads discovery criteria]
    Orchestrator -->|Invoke| Finder[Issue Finder]
    Finder -->|Excluded| Record[Record reason in console]
    Finder -->|Candidate revision| Compare[Orchestrator checks duplicates and source revisions]
    Compare -->|Current evidence| Select[Orchestrator selects workflow]
    Compare -->|New or changed evidence| Fetch[Adapters retrieve relevant details]
    Fetch --> Select
    Compare -->|Duplicate work| Record
    Select --> Gate[AgentForge checks eligibility and capacity]
    Gate -->|Eligible and capacity available| Analyze[Implementation Analyzer reads current evidence]
    Analyze -->|Result and references| Check[AgentForge validates result and freshness]
    Analyze -->|Execution failure| Retry[Bounded retry or operator intervention]
    Retry -->|Retry authorized| Gate
    Check -->|Invalid result| Retry
    Check -->|ReadyForImplementation| Stop[Show result and stop at milestone boundary]
    Check -->|NoImplementationRequired| Confirm[Wait for operator confirmation]
    Confirm -->|Confirm local completion| Stop
    Confirm -->|Request reassessment| Refresh
    Check -->|NeedsClarification| Wait[Temporal waits for an answer]
    Check -->|Blocked| Resolve[Show obstacle and next action]
    Check -->|Stale| Refresh[Refresh affected inputs]
    Wait -->|Relevant answer confirmed| Refresh
    Resolve -->|Obstacle removed| Refresh
    Refresh -->|Automatically reassess affected findings| Gate
```

### First milestone acceptance example

1. The Orchestrator invokes Issue Finder to read five tickets. The console shows why two were excluded. Repeating discovery with unchanged inputs must not launch duplicate analyses.
2. With three analysis slots available, A, B and C run concurrently. Each gets its own evidence and source revisions.
3. AgentForge accepts current `ReadyForImplementation` results for A and B. B explains why it chose to export all matching orders. C needs a decision about which orders to refund. The console shows the unanswered question and the evidence already checked. C releases its slot.
4. Restart the workers. C is still waiting. A and B remain visible. No branch, pull request or tracker comment has been created.
5. The operator answers the question in the inbox. A tracker comment alone leaves it open. After refreshing the discussion, the Orchestrator automatically requests reanalysis. The operator can also request a manual rerun. AgentForge preserves the old result and prevents any late attempt from replacing the new accepted result. The operator can inspect the access audit.

## How does the optional Analyzer decide what happens next?

The [readiness policy](decisions/0059-analyzer-readiness.md) defaults to Best effort. Strict and Relevance-based settings are available per project and workflow. The Analyzer compares sensible solutions before asking a question. It proceeds with a justified low-risk choice and explains the consequences. Material uncertainty still requires resolution.

| Situation | Handling | What happens next |
| --- | --- | --- |
| Every requirement is verified on the target. | `NoImplementationRequired` | Hold implementation for operator confirmation of local completion or reassessment. |
| The requirement is clear and the feature is absent from current code. | `ReadyForImplementation` if no other obstacle remains. | Record the gap as implementation work. |
| Export scope is unspecified and either choice is low risk. | `ReadyForImplementation` | Record the chosen scope, alternatives and rationale. |
| Refund scope is unspecified and guessing could refund the wrong orders. | `NeedsClarification` | Ask which orders qualify, wait without a worker and reanalyze the answer. |
| A required contract is inaccessible or the repository mapping is missing. | `Blocked` | Identify the missing prerequisite, restore access or mapping and reanalyze. |
| A model call times out or the output fails validation. | Failed attempt | Retry within limits, then surface the failure. No readiness verdict. |
| A material input changes after analysis. | Stale result | Preserve the result, prevent advancement and recheck affected evidence. |

### Evaluating the Implementation Analyzer

Start [hybrid evaluation](decisions/0055-hybrid-analyzer-evaluation.md) in the read-only milestone. Compare representative cases automatically and collect operator feedback on individual analyses. Track false readiness, unnecessary clarification, evidence and assumption quality, missed requirements, cost and latency. Feedback stays separate from workflow approval.

### Comparing engines

[Parallel engine comparison](decisions/0095-engine-comparisons.md) is opt-in per agent. **Standard** incurs no comparison calls. **Compare this result** replays a completed assignment from the original inputs. **Compare during execution** evaluates alternatives on selected tickets, a sample or every eligible assignment. Start with two engines including the baseline. Only the delivery result can advance. The console shows differences, costs and operator feedback without changing the workflow or routing defaults.

## Beyond the first milestone

The [default delivery workflow](decisions/0002-stage-progression.md) includes the optional Analyzer, QA and PR Agent. For remaining work, implementation needs an accepted, current `ReadyForImplementation`, all other gates and [operator approval](decisions/0143-evidence-thresholds.md#379--starting-implementation-after-analysis). The operator may select Automatic after reviewing 60 high-risk analyses with no unsafe result. QA verifies the exact change independently in a fresh workspace. Rework requires fresh verification. The PR Agent waits for approval before publishing the authorized revision. Implementation review and PR review are independently opt-in. Posting findings requires separate approval.

Operators choose a [publication strategy](decisions/0037-publication-strategies.md) per repository and workflow. When publication is enabled, **Draft then promote** is the default where supported. The PR Agent marks the draft ready for review only after the configured checks pass for its current revision and promotion is authorized. Merge remains separately controlled.

The initial architecture assigns [one Implementer per ticket](decisions/0031-single-implementer-per-ticket.md). Before editing code, the Implementer investigates the ticket and [defines the phases of its plan](decisions/0034-implementer-defined-phases.md) across all affected repositories. Each [phase starts in a fresh session](decisions/0033-implementation-phase-sessions.md) with a structured handoff from the preceding phase. Different tickets can run in parallel under the configured capacity limits.

The Implementer [defines verification criteria for each phase](decisions/0035-phase-specific-verification.md) during planning. Unexpected failures require investigation before advancement. Checks that depend on later work travel with the handoff to a named phase. All mandatory implementation checks must pass before implementation is complete.

If a required check cannot run, the Orchestrator [responds to the cause](decisions/0036-verification-recovery.md). The Implementer can continue independent work in the current phase. When no such work remains, the run waits without a worker and resumes verification automatically after recovery and eligibility checks.

The operator chooses a [concurrency strategy per repository](decisions/0019-repository-concurrency.md) for work across tickets. The initial default is impact-aware parallel implementation. Repository-level locking and unrestricted parallel implementation are also available.

With one implementation slot, B waits while A is being implemented. When A moves to QA, an independent B can start if global capacity permits. If B requires A's change, [B waits for a verified merge into the target branch](decisions/0020-wait-for-merge.md) under every concurrency strategy. The check also [handles squash and rebase merges](decisions/0142-revision-identity.md). Dependency, clarification and approval waits hold no worker slots.

The Orchestrator assigns each available implementation slot using [configurable priority rules and manual overrides](decisions/0021-implementation-priority.md). The console shows why the selected ticket advanced. A priority override cannot bypass an eligibility check.

If every implementation slot is occupied, the default [adaptive interruption policy](decisions/0022-emergency-interruption.md) lets the Orchestrator request a safe pause for an eligible emergency. The slot stays occupied until AgentForge confirms the worker has stopped.

[CI-triggered corrections](decisions/0038-ci-rework.md) have a separate allowance. By default, Review, QA and CI each allow two correction cycles, subject to a [shared maximum of four per ticket](decisions/0016-rework-limits.md). All limits are configurable.

The [unified PR Agent](decisions/0040-unified-pr-agent.md) assesses [related PRs](decisions/0039-dependency-aware-pr-promotion.md) and executes authorized publication actions. Inactive modes retain the settings without publishing. **Skip** allows eligible downstream stages to proceed. **Stop here** halts the path. Independent code review remains the Review Agent's responsibility.

Each repository controls how the Implementer [integrates external commits on the PR branch](decisions/0050-external-pr-branch-commits.md). By default, it preserves both contributors' work, resolves mechanical conflicts and escalates conflicting intent. The combined revision needs fresh verification before publication.

When the [target branch advances](decisions/0051-target-branch-updates.md), the default repository policy groups pending changes and assesses their impact. The Implementer can test the prospective merge in isolation without updating the published branch. AgentForge ties verification evidence to both revisions and enforces repository synchronization rules.

[PR merge execution is deferred](decisions/0052-pr-merge-automation.md#current-scope). Humans merge through the Git provider. When monitoring is available, AgentForge can verify outcomes and [assess unmerged closures](decisions/0054-unmerged-pr-closure.md) without merge permission. Reopening or replacing a manually closed PR requires explicit authorization.

The default [cross-repository merge strategy](decisions/0053-cross-repository-merges.md) lets the PR Agent sequence dependent changes and check that intermediate states are safe. If a merge fails, independent eligible merges can proceed. The console shows **Partially merged** while only some required merges are confirmed. AgentForge never rolls back successful merges automatically.

## Implementation Analyzer and knowledge graph decisions

The ADR number identifies a record. The discussion numbers identify individual choices within it.

| Discussion | Accepted record | Responsibility |
| --- | --- | --- |
| 59–62 | [0059 — Readiness and verdicts](decisions/0059-analyzer-readiness.md) | Investigate plausible solutions, identify material uncertainty and handle work already present. |
| 63–65 | [0060 — Evidence and analysis contracts](decisions/0060-analysis-contracts.md) | Retrieve relevant evidence and validate results and consumers. |
| 66–69 | [0061 — Clarification and confirmation](decisions/0061-clarification-and-confirmation.md) | Consolidate questions, confirm answers and trigger reassessment. |
| 70–72 | [0062 — Analyzer execution](decisions/0062-analyzer-execution.md) | Limit attempts, recover from failures and compare eligible models. |
| 73–75 | [0063 — Repository scope and targets](decisions/0063-repository-scope-and-targets.md) | Identify repositories, select the target and explain overrides. |
| 76–78 | [0064 — Graph structure and evidence](decisions/0064-graph-structure-and-evidence.md) | Separate leads from verified relationships and preserve provenance. |
| 79–82 | [0065 — Knowledge freshness](decisions/0065-knowledge-freshness.md) | Refresh evidence, investigate dependencies and escalate unresolved conflicts. |
| 83–84 | [0066 — Access and retention](decisions/0066-knowledge-access-and-retention.md) | Protect graph queries and derived results and explain evidence history. |

## Access Gateway decisions

[ADR 0067 — Operator credentials and integration identity](decisions/0067-operator-credentials.md) records discussion decision 85.

[ADR 0068 — Individual agent permissions](decisions/0068-individual-agent-permissions.md) records discussion decision 86. The operator assigns permissions directly to each registered agent. Sharing a connection shares no grants.

[ADR 0069 — Action-based permissions](decisions/0069-action-based-permissions.md) records discussion decision 87. Read includes search within each resource type. Ticket comments, PR creation and PR comments are separate actions.

[ADR 0070 — Grants cover all resources in the project](decisions/0070-connected-resource-scope.md) records discussion decision 88 as amended by [ADR 0136](decisions/0136-project-scoped-access.md). A granted action applies to resources of the corresponding type in the run's project. Reaching another project asks the operator. Existing restrictions and approval checks still apply to each request.

[ADR 0071 — Action permission states](decisions/0071-action-permission-states.md) records discussion decision 89. Each action supports Allow, Ask or Deny. Ask releases the execution slot while the operator decides.

[ADR 0072 — Batched permission requests](decisions/0072-batched-permission-requests.md) records discussion decision 90. Group requests per agent, ticket and run. The operator can approve selected operations once, always allow an action or deny the requests. Reads also support **Allow for this run**.

[ADR 0073 — Permission request timeout](decisions/0073-permission-request-timeout.md) records discussions 91–92. Unanswered requests expire after **72 elapsed hours** by default. A granted **Allow once** expires after 30 minutes. **Approve and resume** creates a fresh authorization for blocked work while preserving the original timeout and reusable progress.

[ADR 0074 — Native API first](decisions/0074-native-api-first.md) records discussion decision 93. The Gateway uses native adapters for supported operations and MCP for missing capabilities. Both routes enforce the same permissions.

[ADR 0075 — Assisted MCP mapping](decisions/0075-assisted-mcp-mapping.md) records discussion decision 94. Apply trusted mappings automatically and suggest mappings for unknown tools. Unknown or materially changed tools stay disabled until validated.

[ADR 0076 — Model provider data permissions](decisions/0076-model-provider-data-permissions.md) records discussion decision 95. Configure permitted data categories per provider connection independently of agent read permissions. Apply basic secret detection and redaction to every provider.

## Hosted models, costs and budgets

[ADR 0077 — Intelligent model selection](decisions/0077-intelligent-model-selection.md) records discussion decision 96. AgentForge dynamically selects and switches among approved models. The run keeps its candidate configurations and selection policy. Each attempt records the model used and why.

[ADR 0078 — Ranking eligible hosted models](decisions/0078-model-ranking.md) records discussion decision 97. The runtime ranks approved hosted models using configurable weights per agent. A manual choice for one run must satisfy the same eligibility checks. Start with deterministic scoring and defer AI assistance until evaluation shows a need.

[ADR 0079 — Model spending limits](decisions/0079-model-spending-limits.md) records discussion decision 98. Spending tracking is enabled from the start. System and project monthly limits, shared ticket limits and per-execution limits are independently configurable and disabled by default.

[ADR 0080 — Model pricing and cost reconciliation](decisions/0080-model-pricing-and-reconciliation.md) records discussion decision 99. Use operator overrides first, then provider rates and the maintained catalog. Preserve historical prices and distinguish estimates, usage calculations, provider-confirmed charges and unknown costs.

[ADR 0081 — Unknown model costs](decisions/0081-unknown-model-costs.md) records discussion decision 100. Without an applicable hard limit, track unpriced usage and flag its cost as unknown. With a hard limit, select an eligible priced alternative or pause affected work until pricing is available.

### Accepted decisions 101–129

| Discussion | Record | Responsibility |
| --- | --- | --- |
| 101–106 | [0082 — Model call reservations](decisions/0082-model-call-reservations.md) | Bound each call, reserve atomically and reconcile uncertain charges. |
| 107–112 | [0083 — Budget lifecycle](decisions/0083-budget-lifecycle.md) | Attribute spend, renew allowances and recover from a blocked request. |
| 113–114, 116–118 | [0084 — Cost reporting](decisions/0084-model-cost-reporting.md) | Refresh rates, reconcile charges and report costs in the console and CSV exports. |
| 115, 127 | [0085 — Entitlements](decisions/0085-model-entitlements.md) | Distinguish included usage, credits and separate billing per connection. Default to included usage only. |
| 119–120 | [0086 — Model catalog](decisions/0086-model-catalog.md) | Discover releases from selected providers and automatically replace qualified versions within each family for new runs. |
| 121–122, 128–129 | [0087 — Benchmark evidence](decisions/0087-model-benchmarks.md) | Combine Artificial Analysis with comparable AgentForge results by model version, reasoning effort and task. |
| 123–126 | [0088 — Model execution](decisions/0088-model-execution.md) | Keep assignments stable, handle outages, control settings and explain selections. |

### From discovery to a model call

```mermaid
flowchart TD
    Providers[Selected OpenAI and Anthropic connections] --> Catalog[Provider adapters refresh model catalog]
    AA[Artificial Analysis] --> Bench[Versioned benchmark snapshots]
    Catalog --> Qualify[Apply filters, entitlement and qualification rules]
    Bench --> Qualify
    Qualify -->|Approved configurations| Pool[Versioned pool for new runs]
    Pool -->|At run creation| Run[Run retains approved pool and policy]
    Task[Orchestrator supplies assignment and constraints] --> Check
    Run --> Check[Runtime checks current eligibility]
    Check -->|Eligible choices| Rank[Router scores model and effort]
    Check -->|None| Wait[Preserve progress and wait without a worker]
    Bench --> Rank
    History[Comparable AgentForge outcomes] --> Rank
    Rank --> Admit[Check request bounds and reserve under hard limits]
    Admit -->|No useful eligible call fits| Wait
    Wait -->|Conditions change| Check
    Admit -->|Admitted| Send[Gateway checks permissions and screens input]
    Send -->|Authorized| Call[Provider adapter sends request]
    Send -->|Denied before dispatch| Release[Release unsent reservation and reassess]
    Release --> Check
    Call --> Record[Record outcome and reconcile charges]
    Record -->|Usable observations| History
```

In the read-only milestone, capture every call, configuration, rate version, eligibility decision and known usage. Show uncertainties to the operator. Before enabling hard limits, verify concurrent reservations, output bounds, missing prices, duplicate reports, interrupted calls, monthly renewal and recovery after a limit increase.

## Runtime and execution environments

| Discussion | Accepted record | Application |
| --- | --- | --- |
| 136 | [0095 — Parallel engine comparisons](decisions/0095-engine-comparisons.md) | Compare configurations on the same work while preserving one authoritative delivery path. |
| 137–141 | [0096 — Runtime activities and adapters](decisions/0096-runtime-segments-and-adapters.md) | Bound Temporal activities, isolate sessions and qualify adapter versions and connections. |
| 142–147 | [0097 — Portable hosting and workspaces](decisions/0097-workspace-environments.md) | Evaluate on a Windows laptop, then deploy on a Linux server. Isolate repository work and verification. |
| 148–153 | [0098 — Tools and resources](decisions/0098-tools-and-resources.md) | Apply network, command, output, resource and time limits. |
| 154–159 | [0099 — Monitoring and recovery](decisions/0099-runtime-monitoring-and-recovery.md) | Use zero-token health and progress checks, confirm safe replacement and preserve recoverable work. |

## Agent contracts and communication

| Discussion | Accepted record | Application |
| --- | --- | --- |
| 160–164 | [0100 — Assignment contracts](decisions/0100-assignment-contracts.md) | Define shared metadata, typed JSON bodies, inputs and evidence references. |
| 165–168 | [0101 — Discovery and assessment](decisions/0101-discovery-and-assessment-contracts.md) | Distinguish backlog refinement from implementation preparation and assess requirement changes. |
| 169–172 | [0102 — Delivery handoffs](decisions/0102-delivery-contracts.md) | Identify the revisions, findings, tests and provider receipts that each operation produces. |
| 173–176 | [0103 — Messages and outcomes](decisions/0103-agent-communication.md) | Separate execution, verdict, acceptance and progression. Correlate requests and responses. |
| 177–178 | [0104 — Reliable handoffs](decisions/0104-reliable-handoffs.md) | Record pending dispatches transactionally and account for mixed-source rework. |
| 179–184 | [0105 — Validation and compatibility](decisions/0105-contract-validation.md) | Validate, correct, version and test results across runtimes. |

## Agent administration and improvement

The console uses the Administration API directly from the first milestone. Agent drafts and comparisons follow in [F4](decisions/0144-first-milestone-scope.md#follow-up-work). After the full analysis, implementation, review and QA path works, [qualify the Orchestrator and Administration Agent](decisions/0133-delivery-milestones.md#chat-qualification) before exposing interactive chat. The Administration Agent acts on operator requests. The Orchestrator controls workflow execution. The optional Self-healing Agent can propose improvements. The operator [approves every change](decisions/0143-evidence-thresholds.md#380--self-healing-keeps-manual-approval).

```mermaid
flowchart TD
    Operator --> Console[Direct console controls]
    Console --> API[Administration API]
    Operator -.->|After qualification| Chat[One console chat]
    Chat -.-> Admin[Administration Agent]
    Admin -.-> API
    Healing[Self-healing Agent] -.->|If enabled| API
    API -->|Approval required| Wait[Wait for operator]
    Wait -->|Recheck scope and revision| API
    API -->|Authorized configuration| Registry[Versioned agent pool]
    API -->|Authorized run request| Orchestrator
    Orchestrator -->|Status and evidence| Console
    Registry -->|Saved version and diff| Console
    Console -.->|Shared records when enabled| Chat
```

| Discussion | Accepted record | Application |
| --- | --- | --- |
| 185–190 | [0106 — Agent definitions and administration through chat](decisions/0106-agent-administration.md) | Create specialists, select variants and delegate operator commands. |
| 191–196 | [0107 — Effective settings and prompts](decisions/0107-prompt-composition.md) | Apply ordinary repository guidance automatically and flag questionable instructions. |
| 197–202 | [0108 — Reusable skills](decisions/0108-reusable-skills.md) | Resolve approved procedures across runtimes without extending permissions. |
| 203–207 | [0109 — Memory and feedback](decisions/0109-agent-memory.md) | Keep facts, corrections and reusable guidance in scope. |
| 208 | [0110 — Self-healing Agent](decisions/0110-self-healing.md) | Delegate investigation and draft changes per agent. The operator starts comparisons and approves promotion. Start disabled. |
| 209–214 | [0111 — Version lifecycle](decisions/0111-agent-version-lifecycle.md) | Validate, activate, roll back and transfer definitions while preserving active runs. |

## Administration console and operator experience

Home highlights decisions and recent activity. Inbox groups requests for the operator. **Operations** shows tickets, queued work, runs and their outcomes. **Workflows** defines how work proceeds. Each run links to the definition version that governed it. Agents, Insights and Settings complete the navigation.

Direct controls stay available when a model cannot respond. The top bar reports system usage. Once enabled, chat follows the operator across pages and shows conversation costs from the same spending records. For complex requests the Administration Agent presents a concise plan and waits for approval. The operator can approve, modify, ask for an explanation or cancel.

| Discussion | Accepted record | Application |
| --- | --- | --- |
| 215–220 | [0112 — Console navigation and onboarding](decisions/0112-console-navigation.md) | Find work, choose project scope and preview setup. |
| 221–228 | [0113 — Interactive chat and plan approval](decisions/0113-administration-chat.md) | Preserve conversation context, approve plans and expand capabilities in stages. |
| 229–235 | [0114 — Operator inbox and notifications](decisions/0114-operator-inbox.md) | Group decisions, display deadlines and recover across sessions. |
| 236–242 | [0115 — Live operations and intervention](decisions/0115-live-operations.md) | Inspect evidence and queues, pause dispatch and control selected runs. |
| 243–250 | [0116 — Configuration, comparisons and budget visibility](decisions/0116-console-configuration.md) | Simulate workflows, compare versions and distinguish spending limits from provider quotas. |
| 251–256 | [0117 — Console reliability, audit and rollout](decisions/0117-console-recovery.md) | Recover command outcomes after disconnects and verify complete operator journeys. |

## Deployment, data management and disaster recovery

Ship one self-hosted web application with Laptop and Server presets. Run the browser on the operator's computer. A headless Linux server can continue scheduled discovery without a browser or SSH session. The operator can reach it through SSH local forwarding. The console [requires a session](decisions/0140-console-session.md) on both laptop and server. Keep the console and API on host loopback and verify access isolation on both machines.

For a planned move, freeze writes, transfer the complete installation, validate the destination and isolate the source before activating the new host. After data loss, check for external actions that may have succeeded after the last recoverable point. Hold uncertain writes until reconciled. Platform deployment authority confers no right to release managed repository changes.

| Discussion | Accepted record | Application |
| --- | --- | --- |
| 257–262 | [0118 — Installation and host lifecycle](decisions/0118-installation-lifecycle.md) | Install the same release on both hosts, verify readiness and stop safely. |
| 263–268 | [0119 — Operator access and secrets](decisions/0119-host-access.md) | Authenticate remote access and recover credentials independently of the console. |
| 269–274 | [0120 — Storage and retention](decisions/0120-storage-retention.md) | Preserve required evidence and expire data by class. |
| 275–280 | [0121 — Backup coverage and recovery objectives](decisions/0121-backup-objectives.md) | Verify complete database and artifact recovery points against configurable targets. |
| 281–286 | [0122 — Host migration](decisions/0122-host-migration.md) | Transfer work with one active installation and an explicit cutover decision. |
| 287–292 | [0123 — Restart and disaster recovery](decisions/0123-disaster-recovery.md) | Recover waits and reconcile missing history before resuming affected operations. |
| 293–298 | [0124 — Platform upgrades](decisions/0124-platform-upgrades.md) | Check compatibility with live histories and choose a safe rollback or repair. |
| 299–304 | [0125 — Operational readiness](decisions/0125-operational-readiness.md) | Manage host capacity, maintenance, backup failures and recovery drills. |

## Implementation strategy and milestones

The [detailed development backlog](../backlog/README.md) breaks M1 into testable items and [maps the dependencies through M7](../backlog/milestones.md). It records the [accepted pilot decisions](../backlog/README.md#accepted-pilot-decisions). The accepted decisions below govern the scope.

Start with a [recoverable fictional run](decisions/0126-read-only-pilot.md#first-development-item) through the API, PostgreSQL, Temporal, worker and minimal console. Follow it with a [live Analyzer trial](decisions/0144-first-milestone-scope.md#381--analyzer-trial-after-s1) on fictional cases before building discovery. The read-only pilot (M1) adds manual discovery, analysis, operator answers and live qualification. Schedules, discussion timers, Ticket Readiness, agent administration and model choice are [follow-up work](decisions/0144-first-milestone-scope.md#follow-up-work). M2 adds isolated implementation after the runner feasibility check. M3 verifies the exact change through review and QA. Chat eligibility depends on M3 and separate qualification checks. The later milestones cover publication, unattended operation, optimization and extensibility.

| Discussion | Accepted record | Application |
| --- | --- | --- |
| 305–310 | [0126 — Read-only pilot](decisions/0126-read-only-pilot.md) | Build the reduced slice order and distinguish local acceptance from live provider qualification. |
| 311–316 | [0127 — Solution structure](decisions/0127-solution-structure.md) | Organize the modular monolith, console and development profiles. |
| 317–322 | [0128 — Persistence and orchestration](decisions/0128-application-persistence.md) | Own schemas, reserve capacity and recover durable handoffs. |
| 323–328 | [0129 — Operator API](decisions/0129-operator-api.md) | Version endpoints, return receipts and refresh console state. |
| 329–334 | [0130 — Integrations and evidence](decisions/0130-integration-development.md) | Test simulated adapters, qualify real reads and trace evidence. |
| 335–340 | [0131 — Analyzer qualification](decisions/0131-analyzer-qualification.md) | Evaluate one model in M1 on 24 quality and four adversarial cases and account for cost. |
| 341–346 | [0132 — Acceptance testing](decisions/0132-acceptance-testing.md) | Use the API as the main test boundary and exercise the five-ticket regression. |
| 347–352 | [0133 — Delivery milestones](decisions/0133-delivery-milestones.md) | Set CI and release checks, stage delivery capabilities and qualify chat. |
| 353–361 | [0134 — Architecture audit resolutions](decisions/0134-architecture-audit-resolutions.md) | Apply the 41 accepted resolutions and verify each affected capability before enablement. |
| 362–363 | [0135 — Requirement authority](decisions/0135-requirement-authority.md) | Limit who can settle a requirement and require explicit answers for material decisions. |
| 364–365 | [0136 — Project-scoped access](decisions/0136-project-scoped-access.md) | Keep grants inside the run's project and ask before crossing. |
| 366–367 | [0137 — Untrusted content](decisions/0137-untrusted-content.md) | Name injection attacks, their controls and the adversarial cases. |
| 368–370 | [0138 — External runner feasibility](decisions/0138-external-runner-feasibility.md) | Add a model proxy and test both runners before planning M2. |
| 371–372 | [0139 — Sandbox supervisor](decisions/0139-sandbox-supervisor.md) | Isolate container engine control and define recovery for native work. |
| 373 | [0140 — Console session](decisions/0140-console-session.md) | Require sign-in even on the laptop. |
| 374–375 | [0141 — Activity retries](decisions/0141-activity-retries.md) | Allow one Temporal attempt for agent work and limit the outbox to messages from outside workflows. |
| 376–377 | [0142 — Revision identity](decisions/0142-revision-identity.md) | Handle squash merges and sign commits before verification. |
| 378–380 | [0143 — Evidence thresholds](decisions/0143-evidence-thresholds.md) | Require approval before implementation and remove automatic self-healing. |
| 381–383 | [0144 — First milestone scope](decisions/0144-first-milestone-scope.md) | Trial the Analyzer early and reduce M1. |
| 384–388 | [0145 — Pilot operations, discovery and delivery order](decisions/0145-pilot-delivery.md) | Locate the host CLI, handle ties and rediscovery, set monitoring cadence and assign later capabilities. |

## Audit follow-up

The [original audit](../audits/architecture/README.md) describes the pre-decision snapshot. [ADR 0134](decisions/0134-architecture-audit-resolutions.md) governs the cases it refines. Use its [S1 execution rules](decisions/0134-architecture-audit-resolutions.md#353--durable-execution-and-module-ownership) and [milestone evidence requirements](decisions/0134-architecture-audit-resolutions.md#361--milestone-evidence-and-autonomous-development) when planning the backlog.

A later review of the whole design produced [ADRs 0135–0144](decisions/0135-requirement-authority.md), listed in the table above. Each ADR that 0134 or a later record changed now lists those changes under **Later amendments**. M1 remains read-only. Interactive chat still requires M3 and separate qualification.

The record sequence now runs through 0145. [0032 is reserved](decisions/0032-reserved.md), as is discussion 32. Preserve all existing identifiers. New records and discussion decisions continue independently from 0146 and 389 respectively.

## Remaining architecture questions

Can Codex or Claude Code meet the required controls and billing policy? The [feasibility check](decisions/0138-external-runner-feasibility.md#370--feasibility-check-before-planning-m2) must answer this before M2 is planned. It also settles how the [sandbox supervisor](decisions/0139-sandbox-supervisor.md) is hosted.

Resolve exact model versions and supported efforts from the live catalog at evaluation time. Select backup tooling, exact management commands and host sizing through implementation trials. Measure recovery performance before claiming the targets are met. Permissions for deploying software from managed repositories remain a separate future decision.

Exact JSON property names, generated types and provider-specific mappings remain implementation details.
