# AgentForge — An Agentic Workflow Platform

This document records the architecture direction for AgentForge. It describes planned capabilities and open design decisions.

## Product and design goals

AgentForge helps developers and software teams coordinate engineering agents across projects, inspect the evidence behind results and control what agents can access. The delivery workflow spans backlog refinement, issue selection, implementation, testing, pull requests, review and release-related work.

Teams should be able to adopt AgentForge by configuring their projects, repositories, issue tracker, Git host, CI system, identity provider, workflow stages and approval policies. Use provider-neutral contracts and adapters so supported integrations require configuration only. Keep provider-specific filters and authentication inside adapters. Additional providers should be supported by adding adapters without changing core workflows or domain rules.

Start with a single operator using a private local console isolated from untrusted processes, including agent sandboxes. Remote access or additional users require an authenticated boundary. Agent authentication, authorization and auditing are foundational.

Support manual execution first, then scheduled discovery and unattended execution stage by stage. Keep manual controls available and make new agents easy to add using the same runtime, integrations and monitoring.


## Architecture baseline

Use one repository, a modular monolith and isolated workers. Keep clear module boundaries, use vertical slices for features and separate domain rules from infrastructure. Modules are logical responsibilities. We don't need a service per module or an OS process per agent.

| Component | Owns |
|---|---|
| AgentForge Console | Administration, configuration, live status, evidence, approvals and intervention |
| ASP.NET Core API and application modules | Agent registry, workflow definitions, business rules, accepted artifacts, approvals, policies, project catalog and audit records |
| Temporal | Durable workflow execution, schedules, task queues, timers, waits, signals, retries, cancellation and recovery |
| AgentForge Runtime | Support [native execution and external coding runners](docs/architecture/decisions/0089-hybrid-agent-execution.md) through a common contract. Configure [execution method selection](docs/architecture/decisions/0091-execution-method-selection.md) per agent. Default to Ordered fallback and exclude runners that cannot enforce required policies. Prefer [interactive communication](docs/architecture/decisions/0093-runner-communication.md) and keep durable recovery state in AgentForge. Send model traffic from sandboxes through a [model proxy](docs/architecture/decisions/0138-external-runner-feasibility.md). Manage agent versions, prompts, context, model adapters, tools, limits, output validation and telemetry. |
| AgentForge Access Gateway | Execution identity checks, scoped authorization, approval enforcement, credential use, external operations and access audit |
| Knowledge module | Projects, repositories, relationships, source revisions, retrieval and evidence freshness |
| Isolated workspaces | Use [structured tools and controlled shell access](docs/architecture/decisions/0090-workspace-tools.md) for both execution methods. Configure shell permissions independently per agent. Isolate commands, builds and tests. From M2 a separate [sandbox supervisor](docs/architecture/decisions/0139-sandbox-supervisor.md) starts and stops them. |
| Storage | PostgreSQL for structured business state and graph data, separate Temporal-owned databases, artifact storage for larger outputs |

**AgentForge owns coordination.** The [Orchestrator controls discovery](docs/architecture/decisions/0028-centralized-orchestration.md) across multiple independently configurable schedules per project. It invokes Issue Finder, requests configured assessments, selects a workflow for each eligible ticket and coordinates execution using [the workflow's routing settings](docs/architecture/decisions/0004-workflow-orchestration.md). Dynamic routing is optional. AgentForge enforces eligibility, permissions and capacity deterministically. Temporal runs the approved workflow. Manual, scheduled and later event-driven triggers use the same contracts and checks.

Use the Temporal .NET SDK from the first real workflow. This supersedes the earlier idea of building our own PostgreSQL job queue. Keep workflow logic deterministic. Put model calls, filesystem work, shell commands and external API calls in activities. Pass artifact identifiers and small metadata through workflow history. Keep secrets and large or sensitive payloads out of it.

Design for retries and interrupted work. The Access Gateway records writes in the [External Operation Ledger](docs/architecture/decisions/0042-external-operation-ledger.md). Provider adapters reconcile ambiguous outcomes before a retry can issue a duplicate PR or comment. AgentForge [records acceptance and progression atomically](docs/architecture/decisions/0041-controlled-result-acceptance.md). Preserve the difference between an agent finishing successfully and its result authorizing the next stage.

## Agent pool and handoffs

The [minimum delivery workflow](docs/architecture/decisions/0003-core-delivery-agents.md) has two core agents, Issue Finder and Implementer. Teams can add optional stages or run standalone analysis or review.

| Role | Responsibility and handoff |
|---|---|
| Issue Finder — core | When invoked by the Orchestrator, query the tracker through its adapter. Return [lightweight candidate records](docs/architecture/decisions/0045-incremental-discovery.md) with revision information and selection or exclusion reasons. The Orchestrator checks [exclusions after cancellation](docs/architecture/decisions/0025-rediscovery-after-cancellation.md) and requests selective evidence refreshes. |
| Ticket Readiness Agent — optional | Refine the backlog before ticket assignment. Cite existing answers and highlight unanswered questions. Disabled by default for ordinary delivery workflows. |
| Implementation Analyzer — optional gate | Prepare for implementation after ticket assignment. Return `ReadyForImplementation`, `NoImplementationRequired`, `NeedsClarification` or `Blocked` with reasons, references and next actions. Only a current, accepted `ReadyForImplementation` satisfies this gate. |
| Implementer — core | Consume the selected ticket revision, repository context and any required analysis. Modify an isolated checkout, add and run unit tests, and return local feature-branch commits, baseline revisions, change summary and test evidence. Stop there. |
| QA — optional | [Run after implementation review](docs/architecture/decisions/0015-sequential-verification.md) when both stages are enabled. Independently verify the exact change in a fresh workspace against requirements, regression risks, negative cases and relevant integration or browser tests. Produce a report with evidence, failures and untested areas. Route failed work back for bounded rework. |
| [PR Agent](docs/architecture/decisions/0040-unified-pr-agent.md) — optional | Apply the [publication strategy](docs/architecture/decisions/0037-publication-strategies.md), assess [related PRs](docs/architecture/decisions/0039-dependency-aware-pr-promotion.md) and execute authorized Git operations. Return decisions, evidence, remote identifiers, revisions and outcomes to the Orchestrator. |
| Review Agent — optional | Review a local implementation or the actual published PR revision using [two review modes](docs/architecture/decisions/0012-delegated-review.md). Check conventions, correctness, regressions, security, maintainability and test coverage. Publishing comments requires separate permission. |

Configure [Ticket Readiness and Implementation Analyzer](docs/architecture/decisions/0101-discovery-and-assessment-contracts.md) independently. Share analysis capabilities and reuse current authorized evidence and answers. Avoid duplicating already answered questions. Look at the ticket, acceptance criteria, parent, linked issues, comments, relevant attachments, documentation and applicable repository revisions as available. Cite where each answer came from. Separate missing functionality from missing product decisions. A requirement that has not yet been implemented is ordinarily work to do. Follow [solution-first readiness](docs/architecture/decisions/0059-analyzer-readiness.md). Compare sensible approaches before asking, explain low-risk assumptions and surface unresolved material risk. Hold implementation for operator confirmation when every requirement is already met.

If evidence is missing, contradictory, inaccessible or stale, say so. Do not let a failed lookup masquerade as a confirmed absence. Clarification should pause the affected item. Assess new evidence for impact and recheck affected gates. An ongoing discussion alone creates no rework. Use [one clarification item per ticket](docs/architecture/decisions/0061-clarification-and-confirmation.md). Only [listed contributors](docs/architecture/decisions/0135-requirement-authority.md) can settle a requirement from the discussion, and material decisions need an explicit answer from the operator or a named owner. In M1 only the operator settles requirements. Automatically reassess affected findings after confirmation or recovery.

Possible later specialists include impact analysis, test design, security review, dependency checks, documentation, release notes, release readiness and incident triage. These are candidates. Prefer deterministic operations whenever reasoning adds little value.

## Workflow example with analysis, QA, publication and opt-in PR review

1. A project schedule triggers the Orchestrator, which invokes Issue Finder. Five tickets match the tracker query and three qualify. The console shows why two were excluded.
2. With analyzer concurrency three, A, B and C begin independently. Implementation concurrency is one.
3. A receives `ReadyForImplementation`. The operator [approves the start](docs/architecture/decisions/0143-evidence-thresholds.md#379--starting-implementation-after-analysis) and implementation begins while the other analyses continue.
4. B receives `ReadyForImplementation`. It is independent of A under the [repository concurrency strategy](docs/architecture/decisions/0019-repository-concurrency.md). Once approved, it waits only for the implementation slot. C needs clarification and waits without occupying a worker.
5. A finishes implementation. QA can start on A while implementation begins on B. A failed QA result returns evidence for rework. A changed patch requires fresh QA.
6. After a restart, C is still waiting. An authorized answer arrives. Reanalyze C using the updated evidence and preserve the old result for audit.
7. After QA passes and publication is approved, the PR Agent pushes the feature branch and opens a draft. The Orchestrator supplies CI results to the PR Agent, which assesses related drafts and promotes eligible revisions when authorized. Any configured PR review examines the actual PR revision. A changed revision invalidates evidence and approvals that no longer cover it.
8. The Orchestrator routes [human PR feedback](docs/architecture/decisions/0048-human-pr-feedback.md) to the Implementer for assessment in context by default. Corrections share the Review allowance with automated reviews, even when the optional Review Agent is disabled.
9. The PR Agent uses the Implementer's evidence and the current discussion to [decide which review threads to resolve](docs/architecture/decisions/0049-review-thread-resolution.md). Replying and resolving require separate permissions.

[CI-triggered corrections](docs/architecture/decisions/0038-ci-rework.md) have a separate allowance within the [shared rework limit](docs/architecture/decisions/0016-rework-limits.md) for the ticket. Infrastructure retries consume no correction cycles.

Show who acts, what is produced, who consumes it, where work waits and how it resumes. AgentForge enforces stage and global limits across workers through [shared PostgreSQL reservations](docs/architecture/decisions/0023-capacity-reservations.md). Temporal coordinates execution and preserves waits across restarts.

Delivery workflows describe the nature of the work, such as Standard, Bug or Emergency. When several match a ticket, [workflow priority and exclusivity](docs/architecture/decisions/0026-workflow-exclusivity.md) select one delivery owner. The same run coordinates changes across all affected repositories. For active work, apply the [takeover policy](docs/architecture/decisions/0027-workflow-takeover.md), which defaults to **Safe automatic**.

The Orchestrator assigns [one Implementer per ticket](docs/architecture/decisions/0031-single-implementer-per-ticket.md) across all affected repositories. Independent tickets can use separate slots. A ticket that depends on another ticket's change [waits for merge](docs/architecture/decisions/0020-wait-for-merge.md). The Orchestrator applies [queue priority](docs/architecture/decisions/0021-implementation-priority.md) to eligible tickets. An emergency can trigger [adaptive interruption](docs/architecture/decisions/0022-emergency-interruption.md) and paused work can resume through [checkpoint recovery](docs/architecture/decisions/0018-hybrid-checkpointing.md).

The [Implementer defines the phases](docs/architecture/decisions/0034-implementer-defined-phases.md) and [verification criteria](docs/architecture/decisions/0035-phase-specific-verification.md) after investigating the ticket and before editing code. Each [implementation phase starts in a fresh session](docs/architecture/decisions/0033-implementation-phase-sessions.md). The Orchestrator supplies the next objective and validated handoff, including decisions, repository state, test evidence, deferred checks and outstanding work.

If a required check cannot run, [cause-based recovery](docs/architecture/decisions/0036-verification-recovery.md) lets the Implementer continue independent work in the current phase. When only blocked work remains, release capacity and automatically resume verification once the environment recovers and the run is eligible.

## Artifacts, knowledge and freshness

Use [fully structured agent outputs](docs/architecture/decisions/0044-structured-agent-outputs.md) with versioned, language-independent schemas. Validate the entire result before acceptance and render console reports from its fields. The exact schemas remain open. For each artifact, capture its identity, revision, type and schema version, workflow and producing run, agent and configuration versions, input references, source revisions, evidence, result and acceptance or supersession status. [Preserve originals and assess compatibility per consumer](docs/architecture/decisions/0043-artifact-compatibility.md) before reuse, conversion or regeneration. A late result from an older run must never silently replace a newer accepted result.

Track the issue revision, relevant comments and documents, repository baselines, exact changes and test results. Use [relevance-based monitoring](docs/architecture/decisions/0046-relevance-based-monitoring.md) for active and waiting tickets. Follow [ADR 0007](docs/architecture/decisions/0007-evidence-and-rework.md) for interruption, separate commits and batched rework. The console should explain why each source is monitored, why evidence is stale and what will refresh it.

Configure the [monitoring lifecycle](docs/architecture/decisions/0047-monitoring-lifecycle.md) per workflow. By default, monitor until every PR the run publishes has merged or closed, or until workflow completion if the run publishes no PRs.

Each repository controls how the Implementer handles [external commits on the PR branch](docs/architecture/decisions/0050-external-pr-branch-commits.md). By default, the Implementer integrates compatible changes, resolves straightforward mechanical conflicts and asks the operator about conflicting intent. Preserve contributors' commits and reverify the combined revision.

For [target branch updates](docs/architecture/decisions/0051-target-branch-updates.md), use impact-based synchronization by default. Test the prospective merge in a temporary workspace when needed. Record both revisions and update the published branch only when the change or repository rules require it.

[PR merge execution is deferred](docs/architecture/decisions/0052-pr-merge-automation.md#current-scope). Leave merging to humans and keep merge permissions disabled. Use the accepted defaults for future merge planning. Defer further merge-specific design discussions until the capability is in scope.

Use [cross-repository dependencies](docs/architecture/decisions/0053-cross-repository-merges.md) to advise on merge order and track human merges. Show **Partially merged** while only some required merges are confirmed. Never automatically roll back successful merges. Follow the [closure policy](docs/architecture/decisions/0054-unmerged-pr-closure.md) when a required PR closes without merging.

Build a knowledge graph across configured projects over time. Start with an explicit project and repository catalog, source mappings and PostgreSQL entity and relationship tables. Capture provenance and freshness. Useful relationships include tickets affecting repositories, frontends consuming APIs, generated clients built from API specifications, shared library versions, event publishers and consumers, documentation, PRs and releases. Verify important claims against current source. Allow one ticket to span several repositories, with separate revisions and explicit dependencies or release ordering.

Begin with a [lightweight background scan](docs/architecture/decisions/0057-progressive-repository-discovery.md) of configured repositories. Use deterministic scanners for metadata, manifests and explicit dependencies. Start eligible ticket work while the scan continues and investigate deeper relationships on demand.

Resolve [repository scope and PR targets](docs/architecture/decisions/0063-repository-scope-and-targets.md) from explicit ticket overrides, saved defaults and reliable historical patterns. The administration panel supports **This time only** and **Set as default**.

Use [hybrid repository discovery](docs/architecture/decisions/0056-hybrid-repository-discovery.md) to combine mappings, known relationships and authorized investigation. Classify repositories per ticket and automatically enrich the graph with relationships verified against source evidence.

Keep [revision-aware relationships](docs/architecture/decisions/0058-revision-aware-knowledge.md) in the shared graph. Agents can discover relevant work in progress on other authorized branches. Verify applicability against each target revision and refresh affected knowledge when that target changes.

Use [typed relationships and provenance](docs/architecture/decisions/0064-graph-structure-and-evidence.md). Investigate conflicting evidence and [report unresolved conflicts](docs/architecture/decisions/0065-knowledge-freshness.md) to the operator. Enforce [current permissions and retention rules](docs/architecture/decisions/0066-knowledge-access-and-retention.md) on derived results as well as source material.

Treat the knowledge graph as a capability of AgentForge. Advanced indexing, semantic retrieval and token compression can wait. Preserve source permissions when retrieving evidence or showing stored results.

## Security and access management

The **AgentForge Access Gateway** provides a visible, auditable access matrix. Use [native APIs first](docs/architecture/decisions/0074-native-api-first.md) and MCP for services or capabilities without native support. Authorization belongs to AgentForge and must apply equally through every interface.

Use [assisted MCP mapping](docs/architecture/decisions/0075-assisted-mcp-mapping.md) during connection setup and updates. Apply trusted mappings automatically, support bulk review and custom actions, and keep unknown or materially changed tools disabled until validated.

Configure [permissions directly on each registered agent](docs/architecture/decisions/0068-individual-agent-permissions.md). No permission profiles or inherited grants apply. Existing restrictions and required approvals still govern each operation.

Expose [provider-independent actions](docs/architecture/decisions/0069-action-based-permissions.md) in the console. Read includes search for that resource type. Grant writes such as adding a ticket comment, creating a PR and commenting on a PR independently.

Apply each grant to [all resources of the relevant type in the run's project](docs/architecture/decisions/0136-project-scoped-access.md). Ask the operator before an agent reaches into another project. The operator does not maintain per-agent resource lists. Check the specific operation, resource and revision at execution.

Configure [Allow, Ask or Deny](docs/architecture/decisions/0071-action-permission-states.md) for each agent action. [Batch pending requests](docs/architecture/decisions/0072-batched-permission-requests.md) by agent, ticket and run. Offer **Allow once**, **Always allow** and **Deny** for selected operations, plus **Allow for this run** for read actions only. Release worker capacity while waiting and automatically resume authorized work after rechecking eligibility.

[Automatically deny unanswered requests](docs/architecture/decisions/0073-permission-request-timeout.md) after a configurable timeout of 72 elapsed hours by default. Keep the saved action setting unchanged and let the agent reassess whether it can continue. For blocked work, **Approve and resume** authorizes the current operation afresh and resumes the same run after validation.

- Give each run a scoped identity. Evaluate the agent, run, workflow, action, resource, project or repository, branch or revision, time limits, current policy and any necessary approval. Deny by default. Manual execution must also respect policy.
- Use [operator credentials only](docs/architecture/decisions/0067-operator-credentials.md) for initial integrations. Trusted connectors resolve the selected connection through an extensible credential abstraction. Keep provider secrets out of agents, prompts, logs and workspaces. Issue Finder is an internal agent that reads the external issue tracker through the Access Gateway.
- Let operators inspect effective permissions, grants, denials, approval requests, credential use, revocations and audit history. Bind approval to the exact operation and revision. Define what happens to running work when access is revoked.
- Start with read-only issue tracker access. Finder needs no repository access by default. Analyzers read approved evidence. Implementers write only inside an isolated workspace. QA gets a fresh test environment. Only the PR Agent can request scoped branch and PR creation through the Access Gateway. Reviewers may draft findings. Posting, merging and deployment are distinct permissions. Keep merge and production deployment disabled by default.
- Enforce protected branches. Start feature work from the verified remote target, avoid tracking the target branch and deliver through PRs. Never push feature work directly to target or release branches.
- Treat tickets, comments, documents, repository contents, tool output and model output as untrusted data under the [threat model](docs/architecture/decisions/0137-untrusted-content.md). Restrict filesystem, network and process access so shell commands and builds cannot bypass policy, reach the admin console or obtain platform secrets. Use disposable VMs for workloads needing stronger isolation.
- Configure [permitted data categories per model provider connection](docs/architecture/decisions/0076-model-provider-data-permissions.md) independently of agent read access. Apply basic secret detection and redaction before every model request.
- Use [intelligent model selection](docs/architecture/decisions/0077-intelligent-model-selection.md) within the run's approved pool. Apply the [per-agent quality threshold and execution policy](docs/architecture/decisions/0092-runner-model-precedence.md) before comparing candidates. Record each model choice and switch. Recheck data permissions, quality requirements and remaining budget for each destination.
- Use [hosted models only](docs/architecture/decisions/0078-model-ranking.md). Rank eligible candidates with configurable weights per agent and allow an eligible manual override for a run. Start with deterministic scoring.
- Discover releases on [selected OpenAI and Anthropic connections](docs/architecture/decisions/0086-model-catalog.md). Automatically promote qualified successors within each family for future runs by default. [Included usage only](docs/architecture/decisions/0085-model-entitlements.md) is the default billing policy. Paid API calls require a policy that permits them.
- Score each model version and reasoning effort using [Artificial Analysis and AgentForge evidence](docs/architecture/decisions/0087-model-benchmarks.md). Keep assignments [stable across calls](docs/architecture/decisions/0088-model-execution.md) and explain eligibility, overrides and recovery in the console.

## Administration and observability

Follow the [console and operator experience decisions](docs/architecture/overview.md#administration-console-and-operator-experience). Require a [signed-in session](docs/architecture/decisions/0140-console-session.md) even on the laptop. M1 defines agents in versioned files. Direct controls for drafts, evaluation and activation follow in [F4](docs/architecture/decisions/0144-first-milestone-scope.md#follow-up-work). Defer [interactive chat](docs/architecture/decisions/0113-administration-chat.md) until analysis, implementation, review and QA work together and [the Orchestrator and Administration Agent pass qualification](docs/architecture/decisions/0133-delivery-milestones.md#chat-qualification). Chat then uses the same API and requires plan approval for complex requests. Preserve protected approvals. The Orchestrator remains responsible for running workflows.

The optional [Self-healing Agent](docs/architecture/decisions/0110-self-healing.md) starts disabled. Set delegation per target to suggestions or drafts. The [operator approves every promotion and rollback](docs/architecture/decisions/0143-evidence-thresholds.md#380--self-healing-keeps-manual-approval). Keep evidence, comparisons and decisions visible. Changes follow the [agent version lifecycle](docs/architecture/decisions/0111-agent-version-lifecycle.md).

Offer [engine comparisons](docs/architecture/decisions/0095-engine-comparisons.md) per agent. Default to Standard. Operators can replay a saved assignment or run parallel evaluations during delivery, starting with two engines including the baseline. Keep trials isolated, give delivery priority and support blind feedback. A comparison cannot advance the workflow or change the default engine.

Use **Operations** to inspect tickets, runs, queues and PRs. Use **Workflows** to configure stages, routing and versions. Put decisions in the [operator inbox](docs/architecture/decisions/0114-operator-inbox.md). Provide manual start, [Pause dispatch and scoped interventions](docs/architecture/decisions/0115-live-operations.md), resume, retry, restart, [Cancel and Force cancel](docs/architecture/decisions/0024-run-cancellation.md). Keep [direct controls and operation receipts](docs/architecture/decisions/0117-console-recovery.md) available independently of chat.

Show [system usage](docs/architecture/decisions/0116-console-configuration.md#250--spending-and-usage) in the top bar. When chat is enabled, add conversation usage beside the composer. Both open **Insights → Usage & budgets**. Display provider quotas separately where available.

For each delivery ticket, show the [Orchestrator's suggested pipeline](docs/architecture/decisions/0029-pipeline-recommendations.md) alongside the selected workflow and actual execution. [Generate the suggestion independently](docs/architecture/decisions/0030-independent-recommendations.md) without exposing the selected workflow or its results. The operator compares the plans and retains the decision about whether to change execution policy.

Use [deterministic worker monitoring](docs/architecture/decisions/0099-runtime-monitoring-and-recovery.md) with no model calls or token use. Trace each ticket across runs, agent attempts, tool calls, artifacts, approvals and external effects. Record durations, queue waits, failures, retries, agent and model versions, token consumption and estimated cost from day one. Distinguish durable business history and access audit from diagnostic telemetry. Redact sensitive payloads. Track what was verified, what failed and what remains unknown.

Keep [model spending tracking](docs/architecture/decisions/0079-model-spending-limits.md) enabled and hard limits disabled by default. When limits apply, [reserve the bounded maximum](docs/architecture/decisions/0082-model-call-reservations.md) atomically across all enabled scopes before dispatch. Warn at 80% by default and [preserve progress during budget waits](docs/architecture/decisions/0083-budget-lifecycle.md).

Use [versioned model pricing](docs/architecture/decisions/0080-model-pricing-and-reconciliation.md). Refresh supported prices daily and on demand, honor manual overrides and preserve the rates used for each request. [Reconcile usage and attributable billing](docs/architecture/decisions/0084-model-cost-reporting.md) and flag incomplete totals in the dashboard and CSV exports.

Apply [budget-aware handling of unknown costs](docs/architecture/decisions/0081-unknown-model-costs.md). An unpriced model remains eligible only when no applicable hard spending limit is enabled. Reevaluate paused work automatically when pricing becomes available.

## Technology baseline

Use these choices for planning. If a concrete conflict emerges, explain it and recommend a change before replacing an agreed choice.

| Area | Direction |
|---|---|
| Backend | C# 14, .NET 10 LTS, ASP.NET Core, .NET Worker Services |
| Orchestration | Temporal Server and .NET SDK, self-hosted initially |
| Data | PostgreSQL, EF Core and Npgsql. Separate AgentForge and Temporal-owned databases and credentials on one server initially. Local persistent artifact storage behind an abstraction, object storage when needed |
| Frontend | React, TypeScript, Vite, Tailwind CSS, shadcn/ui, TanStack Query and Table, SignalR. React Flow for workflows, Cytoscape.js for knowledge visualization, Monaco and Recharts when needed |
| AI and tools | Custom lightweight AgentForge runtime, Microsoft.Extensions.AI, provider SDKs, official MCP C# SDK and native adapters. Support OpenAI and Anthropic, with one of them and one pinned model in M1. Add coding runner adapters for [Codex first and Claude Code second](docs/architecture/decisions/0094-initial-coding-runners.md) if they pass the [feasibility check](docs/architecture/decisions/0138-external-runner-feasibility.md#370--feasibility-check-before-planning-m2) |
| Security | ASP.NET Core policy-based authorization with AgentForge policies. OS-protected secret storage initially, a deployment-configured secret manager when needed |
| Observability | OpenTelemetry, structured logs and Aspire Dashboard initially. Consider Grafana, Prometheus, Loki and Tempo later |
| Testing and delivery | xUnit, Testcontainers, Vitest and Playwright. Use each target repository's native build and test commands and configured CI provider |
| Hosting | One Docker Compose release for a Windows laptop with Docker Desktop or a headless Linux server or VM. Use isolated Windows runners where needed. Accept single-host downtime initially. |

C# is the default for platform services and ordinary agents. TypeScript is the console language. Follow the [accepted agent contracts and communication decisions](docs/architecture/overview.md#agent-contracts-and-communication). Keep versioned agent and tool contracts language-independent. Introduce Python or other runtimes only for a concrete specialist need. Avoid a mandatory agent framework. No initial Kubernetes, distributed microservices, separate message broker, Redis, Elasticsearch or dedicated graph database.

## Deployment and recovery

Follow the [deployment, data management and disaster recovery decisions](docs/architecture/overview.md#deployment-data-management-and-disaster-recovery). Operate the web console from the laptop browser. For an isolated single-operator server, [SSH local forwarding](docs/architecture/decisions/0119-host-access.md) provides the connection. The console still requires its own sign-in. The server needs no graphical desktop. Closing the browser or tunnel leaves the services running.

Keep [retention rules](docs/architecture/decisions/0120-storage-retention.md) separate from [backup coverage](docs/architecture/decisions/0121-backup-objectives.md). Verify that the database recovery point and all required artifacts are recoverable together. Treat recovery times and data loss limits as targets until measured.

For a [planned move](docs/architecture/decisions/0122-host-migration.md), validate the new installation and prevent the old host from resuming before activation. For a [disaster restore](docs/architecture/decisions/0123-disaster-recovery.md), reconcile changes that may have reached providers after the backup. Test [upgrades](docs/architecture/decisions/0124-platform-upgrades.md) against existing workflow histories and follow the [operational readiness checks](docs/architecture/decisions/0125-operational-readiness.md) before unattended use.

## Delivery roadmap

Follow the [implementation strategy and milestones](docs/architecture/overview.md#implementation-strategy-and-milestones). The phases below describe capabilities. The [M1–M7 milestones](docs/architecture/decisions/0133-delivery-milestones.md#352--milestone-progression) group them into testable deliveries. Build security and monitoring into each applicable milestone. Start phases 1–5 with the [read-only pilot build order](docs/architecture/decisions/0126-read-only-pilot.md#build-order).

| Phase | Outcome |
|---|---|
| 0. Architecture | Agree on boundaries, terminology, workflow states, trust model, contracts, decision records and first milestone acceptance criteria |
| 1. Foundation | Establish one repository, modules, API, worker, PostgreSQL, Temporal, basic console and a recoverable sample workflow |
| 2. Access and visibility | Establish scoped execution, gateway, policy checks, audit, telemetry and operator controls before using real integrations |
| 3. Discovery | Add read-only tracker access, Orchestrator-controlled manual discovery and duplicate prevention. Multiple independent project schedules [follow M1](docs/architecture/decisions/0144-first-milestone-scope.md#follow-up-work) |
| 4. Knowledge | Add the project catalog, initial cross-repository relationships, evidence retrieval and revision tracking |
| 5. Analysis | Deliver the optional implementation readiness gate and clarification loop. The distinct pre-assignment readiness workflow [follows M1](docs/architecture/decisions/0144-first-milestone-scope.md#follow-up-work) |
| 6. Implementation | Add isolated changes and unit tests, initially on demand. Verify direct implementation from Finder selection and implementation with an Analyzer gate |
| 7. Review and QA | Demonstrate local review, independent QA of the exact change and bounded rework. Qualify the Administration Agent separately before exposing chat. |
| 8. Publication and PR review | Add controlled feature-branch and PR publication, configurable draft status, review of published revisions and approved comments |
| 9. Unattended operation | Expand automation, concurrency management, recovery and intervention across the complete workflow |
| 10. Extensibility | Make it straightforward to register additional agents, models, connectors and external clients, including an AgentForge MCP interface |
| 11. Team and release workflows | Add selected release and wider engineering workflows with explicit authority boundaries. Revisit multi-user access if needed |
| 12. Optional optimization | Only after the complete intended workflow operates reliably, measure and evaluate optimizations |

**First meaningful milestone** — An operator can configure an issue tracker and filters, run the Finder manually, analyze several tickets in parallel, inspect answers and evidence, answer clarification questions, recover after restart, prevent duplicate work and audit access. Operators can configure permissions and intervene in runs. A [live Analyzer trial](docs/architecture/decisions/0144-first-milestone-scope.md#381--analyzer-trial-after-s1) on fictional cases comes right after the first slice. Demonstrate the five-ticket scenario through analysis, with implementation disabled. No autonomous repository modification or external writes in this milestone.

**Analyzer evaluation** — Begin [hybrid evaluation](docs/architecture/decisions/0055-hybrid-analyzer-evaluation.md) in the read-only milestone. Apply the [initial qualification plan](docs/architecture/decisions/0131-analyzer-qualification.md) to one pinned model and effort in M1. Collect quality, cost and latency data from the start. Report [simulated acceptance and live qualification](docs/architecture/decisions/0132-acceptance-testing.md) separately.

**Deferred optimization** — Keep Graphify, Codebase Memory MCP, CodeGraph, GitNexus, Serena, Roslyn, Tree-sitter, pgvector, Neo4j, Headroom, RTK, Context Mode, Caveman, Ponytail and Chisle as candidates only. Evaluate relevant tools against a working baseline for accuracy, missed evidence, latency, tokens, cost and maintenance. None is a prerequisite for the architecture or the first release.

## What remains to settle

Use these topics as a discussion backlog. Recommend a default and make the consequences tangible before asking me to choose.

1. Apply the [accepted audit resolutions](docs/architecture/decisions/0134-architecture-audit-resolutions.md). Follow the [reduced M1 scope and order](docs/architecture/decisions/0144-first-milestone-scope.md). Map M1–M7 dependencies and plan the local backlog, starting with the [recoverable fictional run](docs/architecture/decisions/0126-read-only-pilot.md#first-development-item) and the Analyzer trial. Use the [definition of done](docs/architecture/decisions/0133-delivery-milestones.md#350--definition-of-done) for each item. Keep autonomous execution disabled until its protocol has been rehearsed and authorized.
2. At live qualification, identify the exact permitted model versions and reasoning efforts from the connected catalog.
3. Before planning M2, can Codex or Claude Code [meet the required controls and billing policy](docs/architecture/decisions/0138-external-runner-feasibility.md#370--feasibility-check-before-planning-m2)?
4. Which backup tools, management commands and host resource settings meet the recovery targets in practice?

After the overview, grow the documentation only as decisions warrant it. Suggested topics are domain vocabulary, agent and artifact contracts, workflow lifecycle, access and isolation, knowledge and evidence, deployment and observability, roadmap and architecture decision records. Prefer one authoritative home per decision. Label proposals, assumptions and open questions clearly.

Continue from the [architecture overview](docs/architecture/overview.md). Keep the conversation practical and high-level until the responsibilities and handoffs are clear.
