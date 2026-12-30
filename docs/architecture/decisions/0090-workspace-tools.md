# ADR 0090 — Structured workspace tools and controlled shell access

**Status** — Accepted. Discussion decision 131 selects Option C. Configure shell access independently for each registered agent.

## Decision

Prefer structured tools for common workspace operations. Allow controlled shell commands for specialized work such as repository-specific generators. This keeps routine operations easy to authorize and inspect while supporting projects with unfamiliar tooling. Both paths require enforcement and audit.

| Operation | Preferred mechanism |
| --- | --- |
| Search, list and read files | Structured inspection tools scoped to authorized evidence |
| Create files and apply changes | Structured editing tools in the assigned writable workspace |
| Inspect Git state and diffs | Structured Git tools |
| Build and test | Structured operations with configurable project commands |
| Install dependencies or run specialized scripts | Controlled commands under the agent's permissions |
| Run database migrations | Separate authorization for the operation and destination |
| Access external services | Access Gateway and authorized adapters |
| Push branches or publish PRs | Dedicated operations through the [PR Agent](0040-unified-pr-agent.md) and Gateway |

## Per-agent configuration

The operator configures shell access separately from structured tools and separately for [each registered agent](0068-individual-agent-permissions.md). Apply [Allow, Ask or Deny](0071-action-permission-states.md) and the applicable workspace restrictions. Unconfigured permissions remain denied. These suggested starting settings do not grant access by themselves.

| Agent | Suggested shell scope |
| --- | --- |
| Issue Finder, Ticket Readiness, PR Agent | Disabled |
| Implementation Analyzer | Read-only inspection |
| Review Agent | Restricted inspection and verification |
| Implementer, QA | Enabled inside their respective sandboxes |

The [native runtime](0089-hybrid-agent-execution.md) supplies structured tools and the controlled shell. An external coding runner may use its own tools only if AgentForge can enforce equivalent restrictions. Exclude a runner that cannot comply. The first milestone remains read-only with implementation disabled.

## Handoff and failure behavior

1. The agent requests a workspace operation. Check the action, agent, assignment and target before execution. Apply filesystem, network and process restrictions to commands, builds and their child processes. Shell access cannot bypass a denied action, expose credentials or authorize publication.
2. If approval is required, show the operator the proposed operation and scope. Preserve progress, release capacity once safely paused and recheck authorization before resuming. Return denials to the agent. If no authorized path exists, report the obstacle.
3. Execute the authorized operation in the assigned environment. Return structured status and relevant output to the agent, record the outcome and treat retrieved content as untrusted.

For example, the Implementer uses a structured tool to edit a schema and requests a project-specific generator through the shell. If authorized, the generator can write within the assigned workspace. The Implementer inspects the resulting diff and runs configured tests. Publishing those changes still requires the PR Agent and separate authorization.
