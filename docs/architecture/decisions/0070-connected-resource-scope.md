# ADR 0070 — Grants cover all resources in the project

**Status** — Accepted. Discussion decision 88 selected Option A, all connected resources. [ADR 0136](0136-project-scoped-access.md) limits that reach to the run's project.

## Decision

Each [action granted to an agent](0069-action-based-permissions.md) applies to all resources of the corresponding type mapped to the run's project and available through the operator's configured connections. This applies to reads and writes. The console requires no additional ticket or individual resource selection for a grant. Access outside the project requires an [explicit decision](0136-project-scoped-access.md#365--crossing-into-another-project).

The grant covers newly connected resources of that type once they are mapped to the project. Existing runs retain their [authorization limits](0006-workflow-versioning.md). Disconnecting a resource or revoking access prevents further use through that connection.

## Enforcement

1. The Orchestrator supplies the current task and relevant resources. [Repository selection](0063-repository-scope-and-targets.md) determines which repositories need work. A broad read grant does not require scanning every repository.
2. The Access Gateway checks the agent's action grant, the run's project and the selected connection's access to the requested resource. Apply [current restrictions and approvals](0005-orchestration-policy.md#effective-authority) to the actual run, operation, resource and revision. Protected branches remain protected.
3. If permitted, the connector performs the operation. Record grants and denials in the audit. A denial cannot trigger a silent switch to another account.

## Example and trade-off

The Analyzer has **Read repository contents**. It can follow a dependency into any repository mapped to the project without a new grant. If the dependency belongs only to another project, the Gateway asks the operator. The Analyzer cannot push changes. An agent with **Push feature branch** still needs any approval required for the specific branch and revision.

Operators avoid maintaining resource lists for every agent. Mapping a resource to a project extends the reach of existing grants for future runs there, so show the affected agents before saving a mapping.
