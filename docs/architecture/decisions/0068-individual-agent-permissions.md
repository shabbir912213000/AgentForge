# ADR 0068 — Individual agent permissions

**Status** — Accepted. Discussion decision 86 selects Option A.

**Later amendments**

- [0134 A02](0134-architecture-audit-resolutions.md#354--authority-and-intervention) · Catalog refresh, repository scanning and monitoring each have a separate registered identity. Explicit connection checks use scoped operator authority.
- [0136](0136-project-scoped-access.md) · A grant reaches only resources in the run's project.

## Decision

The operator configures permissions directly on each registered agent in the administration console. Agents have no reusable permission profiles or inherited grants. Changing one agent's permissions leaves every other agent's configuration unchanged, even when they use the same [operator connection](0067-operator-credentials.md).

## Enforcement

1. The Orchestrator identifies the registered agent, run and attempt. The agent requests an operation on a resource.
2. The Access Gateway checks the agent's [Allow, Ask or Deny setting](0071-action-permission-states.md). Unconfigured actions are denied. A grant remains subject to [existing restrictions and approvals](0005-orchestration-policy.md#effective-authority), including any repository restrictions. These checks cannot add permissions to the agent.
3. Record the outcome and reason in the access audit. Only an authorized request reaches the connector. Apply the same checks to manual and scheduled runs through native and MCP adapters.

## Example and trade-off

Issue Finder and the Implementation Analyzer use the same tracker connection. Both can read tickets. Only the Analyzer has been granted repository read access. If Issue Finder follows a link to a repository, the Gateway denies the read. The Analyzer can request it within its own authorized scope.

Operators can see and change an agent's grants in one place. Giving several agents the same capability requires updating each agent separately.
