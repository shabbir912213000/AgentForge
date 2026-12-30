# ADR 0069 — Action-based permissions

**Status** — Accepted. Discussion decision 87 selects Option A. Read and search share one permission per resource type.

**Later amendments**

- [0136](0136-project-scoped-access.md) · Searches stay inside the run's project.

## Decision

The operator grants provider-independent actions [directly to each agent](0068-individual-agent-permissions.md). The console exposes no separate tool permissions. **Read** includes retrieving, listing and searching the same resource type within the same authorized scope. A search must not expose items, snippets or counts outside that scope.

The table illustrates the action catalog. Each action in the last column is independently grantable. Availability depends on the connected service and enabled capabilities.

| Resource | One permission for reading and searching | Separate actions |
| --- | --- | --- |
| Tickets | Read tickets | Create ticket, edit ticket, transition ticket, add ticket comment |
| Repository contents | Read repository contents | Create feature branch, push feature branch |
| Pull requests | Read PRs | Create PR, update PR, promote draft, comment on PR |
| Review threads | Read review threads | Reply to review thread, resolve review thread |
| Documentation | Read documents | Create document, edit document, comment on document |
| CI | Read checks | Investigate check failure, rerun check |

A PR comment starts a discussion or posts a general comment. [Replying to an existing review thread and resolving it](0049-review-thread-resolution.md) remain separate. Creating a PR grants no authority to push a branch, comment or merge. The first milestone enables read-only integrations. [Merge execution remains deferred](0052-pr-merge-automation.md#current-scope).

## Enforcement and example

1. Trusted adapters map native and MCP operations to their actual actions and resources. The Access Gateway denies an unmapped operation or any request whose effects cannot be scoped. A combined operation must satisfy every required permission.
2. For example, Issue Finder uses **Read tickets** to search a configured project and retrieve a matching ticket. If it requests a comment on that ticket, the Gateway checks **Add ticket comment** independently. A missing grant stops the write before dispatch.
3. The Gateway records the action, agent, resource and outcome. Apply existing [scope and approval rules](0005-orchestration-policy.md#effective-authority) and the [External Operation Ledger](0042-external-operation-ledger.md) for authorized writes.

## Consequences

Operators can configure an agent without learning provider tool names. Adapter maintainers must test that equivalent operations use the same action and that a broad tool cannot bypass a narrower permission.
