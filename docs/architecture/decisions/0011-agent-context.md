# ADR 0011 — Initial context and agent retrieval

**Status** — Accepted. The exact input and result schemas remain open.

**Later amendments**

- [0134 A13](0134-architecture-audit-resolutions.md#355--discovery-evidence-and-clarification) · A denial blocks work only when the evidence is required. Reassess without optional evidence and disclose the gap.

## Decision

The Orchestrator supplies each agent with the context it needs to start its assigned task. During the attempt, the agent can retrieve additional information within its current permissions. This applies to predefined and dynamic routes, including workflows that omit [optional agents](0003-core-delivery-agents.md).

| Owner | Responsibility |
| --- | --- |
| Orchestrator | Select the objective, relevant accepted inputs, source revisions and applicable constraints for the attempt. Include prior findings when they explain a follow-up task. |
| Runtime | Resolve authorized references for the agent, enforce execution limits and record which evidence the attempt used. Keep large and sensitive payloads out of Temporal history. |
| Agent | Identify gaps, request relevant evidence and cite the sources behind its conclusions. Disclose assumptions and unresolved gaps in the result. |
| Access Gateway | Check current scope and permissions for each external read through either MCP or a native adapter. Record grants and denials. |

Apply the same source permissions to initial context, stored artifacts and additional retrieval. A link in an authorized ticket grants no access to the linked resource. Treat retrieved content as evidence and keep credentials in trusted connectors.

## Example — checking an export requirement

1. The Orchestrator gives the Implementation Analyzer a selected ticket revision, relevant repository baselines and references to prior answers.
2. The Analyzer finds an unfamiliar export field. It requests the contract that defines the field through the Access Gateway.
3. If permitted, the Analyzer cites the contract revision and returns its assessment to AgentForge. If access is denied, it records the gap. A required but inaccessible contract can block the assessment. A low-risk gap can still permit [best-effort readiness](0001-best-effort-readiness.md).
4. If the contract has changed since dispatch, preserve the original inputs and record the new revision separately. The Orchestrator applies [impact-based re-evaluation](0007-evidence-and-rework.md) before advancing affected work.

## Consequences

The agent can investigate unexpected dependencies without loading every available source at dispatch. Additional reads cost time and tokens. Recording initial and subsequently retrieved evidence lets the operator trace a result and identify repeated or unnecessary retrieval.
