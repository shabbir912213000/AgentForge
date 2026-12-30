# ADR 0067 — Operator credentials and integration identity

**Status** — Accepted. Discussion decision 85 uses the operator's credentials for external integrations and keeps credential resolution extensible.

**Later amendments**

- [0134 A02](0134-architecture-audit-resolutions.md#354--authority-and-intervention) · Catalog refresh, repository scanning and monitoring each have a separate registered identity. Explicit connection checks use scoped operator authority.

## Decision

For the initial single-operator system, every manual or scheduled agent operation uses the operator's configured account for the selected connection. Different services can have different operator credentials. Agents do not require individual provider accounts.

The **Issue Finder** is an internal AgentForge agent. It asks to search the configured external issue tracker. The discovery filter determines whose tickets to select. The connected account determines which tickets the provider lets AgentForge read. Keep the two settings independent.

## Responsibilities and handoff

1. The Orchestrator records the trigger, project, workflow or discovery schedule, agent, run and attempt. The agent requests an action on a resource using a connection reference.
2. The Access Gateway checks [effective authority](0005-orchestration-policy.md#effective-authority) for the operation. An operator's provider permissions never grant an agent unrestricted use of that account. Apply the same checks to MCP and native adapters.
3. A trusted connector resolves the authorized connection through a credential abstraction backed by protected secret storage. Only operator credentials are supported initially. Keep authentication and refresh inside the connector. Agents, workspaces, logs and Temporal history receive no provider secrets.
4. Return the permitted result or a scoped failure. Record the trigger, agent, run, attempt, external account reference, operation, resource and outcome in the access audit. Use the [External Operation Ledger](0042-external-operation-ledger.md) for authorized writes in later milestones.

## Failure behavior

Refresh an expired credential for the same account where supported. If the connection requires reauthorization, show the operator which connection needs attention. Release waiting worker capacity and let independent work continue. Never silently substitute a different account. Recheck current permissions before resuming. Apply [revocation immediately](0006-workflow-versioning.md), including to [cached evidence](0066-knowledge-access-and-retention.md).

## Example — scheduled discovery

1. A project schedule triggers Issue Finder. The Gateway permits a search against the configured tracker using the operator's connection.
2. The Finder returns ticket references. The Orchestrator selects a workflow and dispatches the Analyzer. The Gateway evaluates its repository read separately, even if the same operator owns both connections.
3. The Git connection has expired and cannot refresh. The Analyzer reports the missing prerequisite. After the operator reconnects, the Orchestrator rechecks access and resumes affected analysis. Other tracker scans can continue.

## Consequences

One operator can start without provisioning additional identities. External systems may attribute activity to that person, so the internal audit must identify the actual agent and trigger. Unattended work depends on the operator's grants remaining valid. Future service accounts or application identities can use the same credential boundary without changing agent contracts. Those identity types are outside the initial scope.
