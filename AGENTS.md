# AgentForge — An Agentic Workflow Platform

AgentForge coordinates independent engineering agents across software projects. The operator controls what runs, what each agent can access and which results may advance. These instructions govern work in this repository. Runtime agents need enforceable policies in code.

## Start each task

- Read applicable instructions, then inspect the relevant files and current Git state. Distinguish implemented behavior from design intent.
- For architecture work, read the current overview and relevant accepted architecture decision records (ADRs) if present. Use `AgentForge-Handoff.md` when supplied for initial context. It is optional once decisions live in the repository. If sources conflict, surface the specific conflict before changing the affected design.
- In a new project, begin with local architecture documentation. Start implementation only when the user requests it. Once implementation is authorized, proceed within scope without repeatedly requesting approval.
- Keep planning local. Discussing or approving a draft does not authorize publishing, tracker changes, commits, pushes or infrastructure provisioning.

## Discuss and document decisions

- Start with responsibilities, handoffs and failure behavior. Discuss one consequential open decision at a time. Recommend a default, explain its cost and identify what it changes. Challenge assumptions when evidence warrants it.
- Use Markdown under `docs/` unless the project establishes another convention. Start with `docs/architecture/overview.md`. Use Mermaid and chronological examples for workflows. Show the actor, input, output, destination, wait condition and next action.
- Label proposals, assumptions, accepted decisions and unresolved questions. Record significant decisions and their rationale in ADRs. Link to one authoritative description. Update affected documentation with behavior changes.
- Preserve agreed choices unless a concrete problem justifies revisiting them. Explain the trade-off before substituting a foundational technology. Keep the [remaining architecture questions](docs/architecture/overview.md#remaining-architecture-questions) open until settled.
- Read the **Later amendments** list at the top of an ADR before applying it. When a new ADR changes an earlier one, correct the earlier text and add an entry there in the same change.

## Public documentation

- Keep public documents, examples, fixtures, PR descriptions and commit messages free of private organization details and personal contact information. Use fictional projects and identifiers for examples. Exclude customer and employee data, internal URLs, repository names and paths, tenant identifiers, credentials and private ticket content.
- Review the staged content and commit metadata before pushing. Use a public-safe author and committer address, such as a GitHub no-reply address. Keep organization-specific mappings, settings and runbooks in private deployment configuration or private documentation.

## Portability

- Design for developers and teams adopting AgentForge into their existing delivery workflows. Keep issue trackers, Git hosts, CI systems, model providers and identity providers behind adapters with provider-neutral contracts. Keep provider-specific filtering and authentication inside the corresponding adapter.
- Configure workflows, project mappings, target branches, gates and permissions per installation or project. Common onboarding should require configuration only. Add adapters for unsupported systems without changing core workflow or domain code.


## Architecture boundaries

| Area | Standing direction |
|---|---|
| Application | One repository, modular monolith, vertical slices, isolated workers. Keep domain rules separate from infrastructure. |
| Backend | C# 14, .NET 10 LTS, ASP.NET Core and .NET Worker Services. |
| Console | React, TypeScript, Vite, Tailwind CSS, shadcn/ui, TanStack Query and Table, SignalR. |
| Persistence | PostgreSQL with EF Core and Npgsql. AgentForge owns business state, accepted artifacts, approvals and audit. Temporal owns execution history in separate databases with separate credentials. Store large artifacts behind a storage abstraction, initially on persistent local disk. |
| Runtime | Lightweight AgentForge runtime with Microsoft.Extensions.AI and provider adapters. Configure models per agent. Prefer deterministic logic for rules and publishing. Keep contracts language-independent. |
| Hosting | Docker Compose on one host initially. Add infrastructure or specialist languages only for demonstrated needs. |

Start the knowledge graph with a project catalog, explicit repository mappings and evidence-backed relationships in PostgreSQL. Track dependencies, contract versions and release order across repositories. Defer specialized indexing, vector search, dedicated graph databases and token compression until the complete workflow works reliably. Measure cost and quality from the start.

## Workflow rules

- Use Temporal's .NET SDK from the first real workflow. Keep workflow decisions deterministic and perform model calls, commands, file access and external requests in activities. Pass artifact references and small metadata through workflow history.
- Agents consume accepted, versioned inputs and produce validated results. AgentForge determines eligibility and capacity. Agents never dispatch each other. Manual, scheduled and unattended runs share gates and policies.
- Enforce stage and global capacity across replicas. Waiting for clarification or approval must release worker capacity. Support cancellation, restart and bounded retries. Set an explicit retry policy on every Temporal activity and allow [one attempt for agent work](docs/architecture/decisions/0141-activity-retries.md). Deduplicate work and reconcile uncertain external outcomes before retrying.
- Record source revisions, evidence, producing run, agent configuration and input references. Preserve superseded results. Prevent late results from replacing newer accepted work. Recheck affected gates when inputs change.

### Delivery stages

Only **Issue Finder** and **Implementer** are core delivery agents. All other agents and PR publication are optional. Follow [ADR 0003](docs/architecture/decisions/0003-core-delivery-agents.md) for direct implementation and conditional gates.

1. **Issue Finder** applies configurable issue tracker filters, initially to assigned tickets. Record selection and exclusion reasons.
2. **Ticket Readiness** handles backlog refinement before ticket assignment. It is optional and disabled by default for ordinary delivery workflows. Cite existing answers and highlight unanswered questions for developers and backlog owners.
3. **Implementation Analyzer**, when included, prepares assigned tickets for implementation and follows [best-effort readiness](docs/architecture/decisions/0001-best-effort-readiness.md). Distinguish missing implementation from unresolved product decisions. Make and explain low-risk choices, disclosing evidence gaps. Only an accepted, current `ReadyForImplementation` satisfies this gate. `NoImplementationRequired` requires operator confirmation or reassessment under [ADR 0101](docs/architecture/decisions/0101-discovery-and-assessment-contracts.md). `NeedsClarification` waits for answers and reanalysis. `Blocked` and execution failures cannot authorize implementation.
4. **Implementer** changes an isolated checkout, runs unit tests and hands off the exact change and evidence. **QA** independently tests that revision in a fresh workspace. Rework requires fresh verification.
5. The [PR Agent](docs/architecture/decisions/0040-unified-pr-agent.md) assesses related PRs and uses deterministic Git operations to publish authorized feature branches, create or update PRs and promote eligible drafts. The [Review Agent](docs/architecture/decisions/0012-delegated-review.md) reviews local changes or the actual published PR revision. Publishing findings requires separate authorization. The [operator resolves persistent disagreements](docs/architecture/decisions/0014-human-arbitration.md).

Keep an accepted `ReadyForImplementation` on **Approval required** before implementation until the [evidence threshold](docs/architecture/decisions/0143-evidence-thresholds.md#379--starting-implementation-after-analysis) is met and the operator selects Automatic. Only [authorized people](docs/architecture/decisions/0135-requirement-authority.md) can settle a requirement.

The first milestone ends at analysis with read-only integrations. Follow its [reduced scope and order](docs/architecture/decisions/0144-first-milestone-scope.md), including the live Analyzer trial right after S1. Verify that five discovered tickets can yield three concurrent analyses, two `ReadyForImplementation` results and one clarification wait that survives restart. Keep implementation disabled. Later, verify that with one implementation slot the second ready ticket waits while unrelated QA can proceed.

## Access and observability

- Initially keep the single-operator console private to the local machine and isolated from runners. Require a [signed-in session](docs/architecture/decisions/0140-console-session.md) for every request. Require an authenticated boundary before remote or multi-user access.
- Route external operations through the AgentForge Access Gateway. Enforce ASP.NET Core authorization policies for both MCP and native adapters. Deny by default. Keep each grant [inside the run's project](docs/architecture/decisions/0136-project-scoped-access.md). Scope identity and approvals to the run, action, resource, revision and validity period. Recheck permissions before acting.
- Keep credentials in trusted connectors and protected secret storage. Restrict sandbox filesystem, process and network access. Use disposable containers or VMs. Give container engine access only to the [sandbox supervisor](docs/architecture/decisions/0139-sandbox-supervisor.md). Treat retrieved tickets, repository content, tool results and model output as untrusted data under the [threat model](docs/architecture/decisions/0137-untrusted-content.md). Verify provider data policy before sending organizational data.
- Keep posting, pushing, merging and deployment separately controlled. Disable merge and production deployment by default.
- Trace runs with OpenTelemetry and structured logs. Record timings, retries, token use and estimated cost. Keep durable access and approval audits separate from diagnostics. Exclude secrets and sensitive payloads from logs and workflow history.

## Issue tracker and Git conventions for contributors

- When given an issue reference, use the configured issue tracker adapter to retrieve the current issue and relevant evidence. Check available parent, subtasks, links, fields, comments and attachment metadata. Report inaccessible evidence. Ask which repository applies if its mapping is unclear. Modify tracker data only on explicit request.
- Before editing or committing, inspect the branch, upstream and local changes. Preserve unrelated work.

### Temporary direct pushes to AgentForge main

Until AgentForge completes its first authorized end-to-end run on a live ticket, work directly on this repository's `main` by default. This repository-specific exception overrides the general requirement for a feature branch and pull request. For authorized delivery, fetch `origin/main`, verify the remote and fast-forward the local branch, run the relevant checks and review the exact changes to publish. Push with `git push origin HEAD:refs/heads/main` from `main` and verify the remote commit. Never force-push. If the remote advances, reconcile and recheck before retrying.

The exception expires when AgentForge discovers a real ticket, collects authorized evidence and records the Analyzer outcome for that ticket, as described in [S8.5](docs/backlog/qualification.md#s85--demonstrate-and-record-the-combined-read-only-pilot). Fictional runs and isolated connector tests do not qualify. Restore the standard PR workflow at that point. The exception applies only to contributors developing AgentForge itself. It grants no runtime permissions or authority to publish changes to managed repositories.

### Standard branch rules

- Outside this exception, treat target and release branches as protected. Never commit feature work on or push directly to them. Fetch and branch from the verified remote target with `git switch --no-track -c <feature-branch> origin/<target>`. Integrate through PRs.
- When using a feature branch, verify it has no upstream before its first authorized push. Use `git push --set-upstream origin HEAD:refs/heads/<feature-branch>` and verify the same-named upstream. Verify later push destinations.

## Verify and report

Use repository-defined checks. Prefer xUnit and Testcontainers for backend work, Vitest and Playwright for frontend work, and each target repository's native test commands. For workflow or access changes, cover relevant failure paths such as stale evidence, duplicate delivery, restart and denied access. For documentation, check links, terminology and consistency with decisions.

Report what changed, what was actually verified, remaining risks and any external actions taken. Distinguish simulated results from live integration evidence.
