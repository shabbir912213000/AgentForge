# ADR 0075 — Assisted mapping of MCP tools to actions

**Status** — Accepted. Discussion decision 94 selects Option C.

## Decision

Map tools to [provider-independent actions](0069-action-based-permissions.md) when connecting or updating an MCP server. Reuse the validated mappings across agents using that connection. Each agent retains its own permissions. [Native API first](0074-native-api-first.md) still determines which adapter handles a request.

## Responsibilities and handoff

1. The MCP adapter discovers the server's tools, descriptions and input schemas. Automatically apply trusted predefined mappings that match the server and tool contract. A matching name alone is insufficient.
2. For unknown tools, AgentForge uses the description and schema to suggest the actions and resources involved. Treat the server's metadata as untrusted evidence. Keep the tool disabled while its mapping is pending.
3. The operator can approve, modify or reject suggestions individually or in bulk in the administration console. When no action fits, the operator can define a custom action. New actions follow the existing [default denial rule](0071-action-permission-states.md).
4. Validate each mapping before enabling it. The Gateway must be able to determine the affected resources and enforce every required action. Reject ambiguous or incomplete mappings even in a bulk approval. Keep rejected tools disabled.
5. If a tool changes materially, disable its old mapping until the new contract is validated. Show the operator what changed. Unaffected tools can continue to operate.

At invocation, the Access Gateway checks the actual request against the validated mapping, current agent permissions and required approvals. Mapping approval grants no new agent permissions. The first milestone remains read-only.

## Example and trade-off

A documentation server adds a search tool. AgentForge suggests **Read documents**, which already includes search. After validation, an Analyzer with that grant can use it. If a later version adds an option to publish results, suspend the old mapping. A read grant alone cannot authorize publication.

Trusted mappings reduce setup work for known integrations. Custom tools require review, and a material update can temporarily interrupt dependent work.
