# ADR 0100 — Assignment contracts and evidence

**Status** — Accepted. Discussion decisions 160–164 build on [structured outputs](0044-structured-agent-outputs.md) and [authorized context retrieval](0011-agent-context.md).

## 160 — Shared format

Use JSON and JSON Schema as the shared contract. Keep schemas, valid examples and rejection cases in one version-controlled directory. Generate or validate C# and TypeScript representations against it.

Native agents and external adapters use the same schema. Keep business checks in AgentForge. A schema can require a citation field. AgentForge checks the reference and the specialist evaluates whether it supports the claim.

## 161 — Trusted metadata and typed content

Use common metadata and a typed body per operation. AgentForge supplies identity, schema version, project, run, operation, attempt, effective configuration, timestamps and execution purpose. Agents supply their task-specific results.

Include ticket, workflow version, phase and repository details only when applicable. Retries keep the operation ID and get a new attempt ID. The runtime records actual model, usage and tool outcomes. An agent cannot grant itself approval, claim delivery authority or rewrite measured costs.

## 162 — Assignment scope

Assign one explicit objective at a time. Include the requested operation, scope, completion criteria, required checks, constraints, expected result type and permitted resources. Use distinct operations for planning, execution, verification and rework when they have distinct completion criteria.

The same role can support several operations. Keep discovery and pre-selection assessments independent of a delivery workflow. A missing required objective or contract blocks dispatch.

## 163 — Input manifest

Describe inputs by content and revision. Supply an input manifest with required, conditional and optional entries, accepted source references, per-repository baselines and freshness requirements. Send small essentials inline and resolve larger references on demand.

An omitted Analyzer needs no placeholder. If an enabled Analyzer gate requires a current `ReadyForImplementation` verdict and none exists, hold that path. Validate all configured routes, including direct delivery and standalone review, before activation and again at dispatch.

## 164 — Traceability

Give requirements and findings stable identities. Link claims to evidence references with source, revision, precise location when available, retrieval time and access scope. Distinguish observed facts, inferences, assumptions and gaps. Carry IDs across revisions when meaning survives and link replacements when it changes.

Trace a requirement to changes, tests and outstanding findings without copying full documents. Distinguish absent, inaccessible, stale, conflicting and unchecked evidence. An unknown source revision cannot satisfy a gate that requires freshness.

## Example — direct delivery

Issue Finder can receive a project scan assignment before there is a single ticket or delivery workflow. For a selected ticket the Orchestrator can then supply the Implementer with the ticket revision, authorized repository baselines, required checks and expected change manifest. A [direct workflow](0003-core-delivery-agents.md) needs no Analyzer artifact. If the workflow requires analysis, an older verdict for another revision cannot fill the gap.

These contracts make independent agents interchangeable across runtimes. They require maintaining examples, compatibility rules and evidence references as the contract evolves.
