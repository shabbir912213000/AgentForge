# ADR 0074 — Native API first

**Status** — Accepted. Discussion decision 93 selects Option B.

## Decision

The Access Gateway uses the native API adapter when it supports the requested operation on the selected connection. Use a configured MCP adapter for a service without native support or for a capability the native adapter lacks. Apply this rule per operation, without a preference setting per connection.

## Responsibilities and failure behavior

1. An agent requests a [provider-independent action](0069-action-based-permissions.md) on a resource. The Gateway resolves the adapter from supported capabilities. Agents need no provider-specific routing logic.
2. Both routes require the same action mapping, scope checks, approvals and [operator credentials](0067-operator-credentials.md). Use [assisted mapping](0075-assisted-mcp-mapping.md) when connecting or updating an MCP server. If neither adapter can safely perform the operation, report the missing capability. Deny unmapped operations.
3. The adapter returns a result under the same action contract. Record the chosen route and outcome in the access audit. A permission denial, expired credential or temporary failure does not establish a missing capability. Handle the failure through the existing recovery rules without silently switching routes.
4. For later milestones with writes enabled, [reconcile an uncertain outcome](0042-external-operation-ledger.md) before retrying. A different adapter cannot turn an uncertain write into a new operation.

## Example and trade-off

Issue Finder searches tickets through the native tracker adapter even when an MCP server offers the same search. The Analyzer needs a linked document from a service with only a mapped MCP integration. The Gateway checks Read documents separately and uses MCP if authorized.

Native adapters give AgentForge control over filtering, pagination and result validation. Each adapter costs development and maintenance time. MCP extends coverage while keeping provider-specific behavior outside the agents.
