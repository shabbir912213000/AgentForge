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
| AgentForge Runtime | Agent versions, prompts, context, model adapters, tool discovery, execution, limits, output validation and telemetry |
| AgentForge Access Gateway | Execution identity checks, scoped authorization, approval enforcement, credential use, external operations and access audit |
| Knowledge module | Projects, repositories, relationships, source revisions, retrieval and evidence freshness |
| Isolated runners | Disposable workspaces for code changes, builds and tests |
| Storage | PostgreSQL for structured business state and graph data, separate Temporal-owned databases, artifact storage for larger outputs |

**Coordination is deterministic.** Agents consume accepted, versioned inputs and produce results. They never need to spawn one another, share a conversation or ask a master LLM which agent comes next. AgentForge decides eligibility and capacity. Temporal runs the approved workflow. Manual, scheduled and later event-driven triggers should reuse the same contracts and checks.

Use the Temporal .NET SDK from the first real workflow. This supersedes the earlier idea of building our own PostgreSQL job queue. Keep workflow logic deterministic. Put model calls, filesystem work, shell commands and external API calls in activities. Pass artifact identifiers and small metadata through workflow history. Keep secrets and large or sensitive payloads out of it.

Design for retries and interrupted work. A retried activity must not accidentally publish a duplicate PR or comment. Reconcile ambiguous external outcomes before retrying. Define how accepted artifacts and workflow progress stay consistent across crashes. Preserve the difference between an agent finishing successfully and its result authorizing the next stage.

## Agent pool and handoffs

The target daily delivery workflow has the following roles. Core describes the default end-to-end workflow. A standalone analysis or review should work without enabling every stage.

| Role | Responsibility and handoff |
|---|---|
| Issue Finder — core | Periodically or manually query a configured issue tracker. Start with a configured assignee filter. Apply provider-native queries through the adapter and deterministic filters in the core workflow. Record selection and exclusion reasons. Emit a candidate per qualifying ticket revision. |
| Ticket Readiness Agent — optional pre-assignment workflow | Help developers and backlog owners decide whether a backlog item is ready before assignment. Highlight genuine unanswered questions, show where existing answers were provided and reduce repeated questions and mid-sprint interruptions. It must work independently of an assignee filter. |
| Implementation Analyzer — core gate | Evaluate the selected ticket against relevant evidence and current code. Return Ready, NeedsClarification or Blocked with reasons, references and next actions. Only a current, accepted Ready result may progress to implementation. |
| Implementer — core | Consume the accepted analysis, modify an isolated checkout, add and run unit tests, and produce the exact patch or commit, baseline revisions, change summary and test evidence. Stop there. |
| QA — core | Independently verify the exact change in a fresh workspace against requirements, regression risks, negative cases and relevant integration or browser tests. Produce a report with evidence, failures and untested areas. Route failed work back for bounded rework. |
| PR Publisher — deterministic operation | After required gates and approvals, publish only the authorized change on a feature branch. Open a draft or regular PR according to configuration. Record the remote identifiers and revision. |
| Peer Reviewer — independent, configurable | Review the actual PR revision against team conventions, correctness, regressions, security, maintainability and test coverage. Produce actionable findings. Publishing comments is a separately controlled permission. |

Keep readiness before assignment distinct from implementation analysis after selection. They may reuse evidence retrieval and question resolution. Avoid duplicating already answered questions. Look at the ticket, acceptance criteria, parent, linked issues, comments, relevant attachments, documentation and applicable repository revisions as available. Cite where each answer came from. Separate missing functionality from missing product decisions. A requirement that has not yet been implemented is ordinarily work to do. Resolve evidence-supported engineering choices and document them. Ask humans only for decisions the available evidence cannot resolve.

If evidence is missing, contradictory, inaccessible or stale, say so. Do not let a failed lookup masquerade as a confirmed absence. Clarification should pause the affected item. New evidence should trigger reanalysis before progress. Keep exact readiness criteria and transitions open until they are agreed.

Possible later specialists include impact analysis, test design, security review, dependency checks, documentation, release notes, release readiness and incident triage. These are candidates. Prefer deterministic operations whenever reasoning adds little value.

## Workflow example to validate the design

1. A scheduled Finder run sees five tickets and qualifies three. The console shows why two were excluded.
2. With analyzer concurrency three, A, B and C begin independently. Implementation concurrency is one.
3. A becomes Ready. Implementation begins immediately, while the other analyses continue.
4. B becomes Ready and waits for the implementation slot. C needs clarification and waits without occupying a worker.
5. A finishes implementation. QA can start on A while implementation begins on B. A failed QA result returns evidence for rework. A changed patch requires fresh QA.
6. After a restart, C is still waiting. An answer arrives. Reanalyze C using the updated evidence and preserve the old result for audit.
7. An accepted QA result permits the configured publication step, subject to policy. Independent review follows PR creation. A changed PR revision invalidates approvals or reviews that no longer cover it.

Show who acts, what is produced, who consumes it, where work waits and how it resumes. Per-stage and global limits must remain meaningful across worker replicas. A single worker's concurrency setting alone cannot guarantee a system-wide limit. The exact enforcement mechanism is open.

## Artifacts, knowledge and freshness

Use versioned contracts that agents in different languages can consume. Define schemas and validation before allowing unattended handoffs. Keep the exact schema open. For each artifact, capture its identity, type and schema version, workflow and producing run, agent and configuration versions, input references, source revisions, evidence, result and acceptance or supersession status. Preserve history. A late result from an older run must never silently replace a newer accepted result.

Track the issue revision, relevant comments and documents, repository baselines, exact changes and test results. Decide which changes require reanalysis, retesting or renewed approval. The console should explain why evidence is stale and what will refresh it.

Build a knowledge graph across configured projects over time. Start with an explicit project and repository catalog, source mappings and PostgreSQL entity and relationship tables. Capture provenance and freshness. Useful relationships include tickets affecting repositories, frontends consuming APIs, generated clients built from API specifications, shared library versions, event publishers and consumers, documentation, PRs and releases. Verify important claims against current source. Allow one ticket to span several repositories, with separate revisions and explicit dependencies or release ordering.

Treat the knowledge graph as a capability of AgentForge. Advanced indexing, semantic retrieval and token compression can wait. Preserve source permissions when retrieving evidence or showing stored results.

## Security and access management

The **AgentForge Access Gateway** provides a visible, auditable access matrix. MCP is an interoperability interface alongside native API adapters. Authorization belongs to AgentForge and must apply equally through every interface.

- Give each run a scoped identity. Evaluate the agent, run, workflow, action, resource, project or repository, branch or revision, time limits, current policy and any necessary approval. Deny by default. Manual execution must also respect policy.
- Keep provider credentials in trusted connectors. Use the narrowest supported provider identity, such as a scoped service account, OAuth grant or installation identity. Verify tenant capabilities before implementation. Keep personal passwords and broad tokens out of agents, prompts, logs and workspaces.
- Let operators inspect effective permissions, grants, denials, approval requests, credential use, revocations and audit history. Bind approval to the exact operation and revision. Define what happens to running work when access is revoked.
- Start with read-only issue tracker access. Finder needs no repository access by default. Analyzers read approved evidence. Implementers write only inside an isolated workspace. QA gets a fresh test environment. The publisher alone gets scoped branch and PR creation rights. Reviewers may draft findings. Posting, merging and deployment are distinct permissions. Keep merge and production deployment disabled by default.
- Enforce protected branches. Start feature work from the verified remote target, avoid tracking the target branch and deliver through PRs. Never push feature work directly to target or release branches.
- Treat tickets, comments, documents, repository contents, tool output and model output as untrusted data. Restrict filesystem, network and process access so shell commands and builds cannot bypass policy, reach the admin console or obtain platform secrets. Use disposable VMs for workloads needing stronger isolation. Decide what organizational data may reach each model provider before sending real data.

## Administration and observability

The Console should cover overview, inbox, workflow definitions and runs, schedules, agent registry, model and prompt configuration, knowledge sources, artifacts, integrations, permissions, audit history, operational metrics and settings. Allow manual start, pause, resume, cancellation, retry, limits and enabling or disabling stages. Make blocked work easy to find and resolve.

Trace each ticket across runs, agent attempts, tool calls, artifacts, approvals and external effects. Record durations, queue waits, failures, retries, agent and model versions, token consumption and estimated cost from day one. Distinguish durable business history and access audit from diagnostic telemetry. Redact sensitive payloads. Track what was verified, what failed and what remains unknown.

## Technology baseline

Use these choices for planning. If a concrete conflict emerges, explain it and recommend a change before replacing an agreed choice.

| Area | Direction |
|---|---|
| Backend | C# 14, .NET 10 LTS, ASP.NET Core, .NET Worker Services |
| Orchestration | Temporal Server and .NET SDK, self-hosted initially |
| Data | PostgreSQL, EF Core and Npgsql. Separate AgentForge and Temporal-owned databases and credentials on one server initially. Local persistent artifact storage behind an abstraction, object storage when needed |
| Frontend | React, TypeScript, Vite, Tailwind CSS, shadcn/ui, TanStack Query and Table, SignalR. React Flow for workflows, Cytoscape.js for knowledge visualization, Monaco and Recharts when needed |
| AI and tools | Custom lightweight AgentForge runtime, Microsoft.Extensions.AI, provider SDKs, official MCP C# SDK and native adapters. Start with one model provider. Support per-agent selection and coding runners through adapters |
| Security | ASP.NET Core policy-based authorization with AgentForge policies. OS-protected secret storage initially, a deployment-configured secret manager when needed |
| Observability | OpenTelemetry, structured logs and Aspire Dashboard initially. Consider Grafana, Prometheus, Loki and Tempo later |
| Testing and delivery | xUnit, Testcontainers, Vitest and Playwright. Use each target repository's native build and test commands and configured CI provider |
| Hosting | Docker Compose on one host. Windows with Docker Desktop for development, dedicated Linux host or VM for unattended use, Windows runners where needed. Plan persistent storage, backups and restart recovery. Single-host availability is an accepted initial limitation |

C# is the default for platform services and ordinary agents. TypeScript is the console language. Keep external agents language-independent through versioned contracts. Introduce Python or other runtimes only for a concrete specialist need. Avoid a mandatory agent framework. No initial Kubernetes, distributed microservices, separate message broker, Redis, Elasticsearch or dedicated graph database.

## Delivery roadmap

These are incremental capabilities. Build security and monitoring into every applicable milestone. Core technology choices do not require installing the entire stack up front.

| Phase | Outcome |
|---|---|
| 0. Architecture | Agree on boundaries, terminology, workflow states, trust model, contracts, decision records and first milestone acceptance criteria |
| 1. Foundation | Establish one repository, modules, API, worker, PostgreSQL, Temporal, basic console and a recoverable sample workflow |
| 2. Access and visibility | Establish scoped execution, gateway, policy checks, audit, telemetry and operator controls before using real integrations |
| 3. Discovery | Add read-only issue tracker access, configurable Issue Finder, manual and scheduled runs and duplicate prevention |
| 4. Knowledge | Add the project catalog, initial cross-repository relationships, evidence retrieval and revision tracking |
| 5. Analysis | Deliver the implementation readiness gate and clarification loop. Reuse the evidence capability for the distinct pre-assignment readiness workflow |
| 6. Implementation | Add isolated changes and unit tests, initially on demand |
| 7. QA | Independently verify the exact changes and support bounded rework |
| 8. Publication and review | Add controlled feature-branch and PR publication, configurable draft status, independent review and approved comments |
| 9. Unattended operation | Expand automation, concurrency management, recovery and intervention across the complete workflow |
| 10. Extensibility | Make it straightforward to register additional agents, models, connectors and external clients, including an AgentForge MCP interface |
| 11. Team and release workflows | Add selected release and wider engineering workflows with explicit authority boundaries. Revisit multi-user access if needed |
| 12. Optional optimization | Only after the complete intended workflow operates reliably, measure and evaluate optimizations |

**First meaningful milestone** — An operator can configure an issue tracker and filters, run the Finder manually or on schedule, analyze several tickets in parallel, inspect answers and evidence, resolve clarification waits, recover after restart, prevent duplicate work and audit access. Operators can configure agents, permissions and models and intervene in runs. Demonstrate the five-ticket scenario through analysis, with implementation disabled. No autonomous repository modification or external writes in this milestone.

**Deferred optimization** — Keep Graphify, Codebase Memory MCP, CodeGraph, GitNexus, Serena, Roslyn, Tree-sitter, pgvector, Neo4j, Headroom, RTK, Context Mode, Caveman, Ponytail and Chisle as candidates only. Evaluate relevant tools against a working baseline for accuracy, missed evidence, latency, tokens, cost and maintenance. None is a prerequisite for the architecture or the first release.

## What remains to settle

Use these topics as a discussion backlog. Recommend a default and make the consequences tangible before asking me to choose.

1. What minimum evidence permits Ready, and how do NeedsClarification, Blocked, failed execution and stale results differ?
2. Which capabilities are mandatory for each workflow, and how do manual approval, stage disabling and rework limits affect progress?
3. How do we version artifacts, accept results atomically, deduplicate work and reconcile external effects?
4. How do we enforce capacity across workers, handle competing work on the same repositories and resume safely after cancellation or downtime?
5. Which identities, provider data policies, isolation boundaries and approval rules are appropriate for each deployment?
6. What is the smallest useful repository mapping and evidence model for a multi-project ticket?
7. Which model and coding runner should we start with, and how will we evaluate analyzer quality on representative tickets?
8. What availability, retention, backup and recovery targets make sense for a single operator?

After the overview, grow the documentation only as decisions warrant it. Suggested topics are domain vocabulary, agent and artifact contracts, workflow lifecycle, access and isolation, knowledge and evidence, deployment and observability, roadmap and architecture decision records. Prefer one authoritative home per decision. Label proposals, assumptions and open questions clearly.

Begin with the architecture overview and the readiness decision. Keep the conversation practical and high-level until the responsibilities and handoffs are clear.
