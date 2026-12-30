# ADR 0033 — Fresh session per implementation phase

**Status** — Accepted. Option B starts a fresh session for every implementation phase. The [Implementer defines the phases](0034-implementer-defined-phases.md) for each ticket.

## Decision

[One logical Implementer](0031-single-implementer-per-ticket.md) owns a ticket across repositories. A phase is a sequential part of its implementation plan. Each phase starts with a fresh agent session, even when the previous session has context available. The ticket, workflow run, costs and rework counts carry forward.

## Handoff

1. At phase completion, the Implementer records completed work, decisions and their rationale, repository revisions, saved workspace references, test evidence, [deferred checks and their due phases](0035-phase-specific-verification.md), unresolved issues and the next objective. Link this handoff to the plan and ticket revision.
2. AgentForge validates and stores the versioned handoff. The Orchestrator confirms the previous execution has stopped, rechecks inputs, permissions and capacity, then starts the next session. If the handoff is missing or stale, hold advancement and recover or reassess the affected work.
3. The new session receives the objective, accepted requirements, relevant handoff and artifact references. It verifies the working state and can [retrieve additional evidence](0011-agent-context.md) within its permissions. It can proceed without the prior conversation.
4. After the last phase, the Implementer returns the complete change and verification evidence for the configured workflow gates.

An interruption within a phase uses [checkpoint recovery](0018-hybrid-checkpointing.md). A periodic snapshot cannot mark a phase complete. A session change alone creates no delivery commit, new ticket or rework cycle.

## Example

1. One session updates an export API and records the response contract, local commit and unit test results.
2. A fresh session uses that handoff to update the dashboard. If the contract has changed, the Orchestrator reassesses the affected inputs before continuing.
3. A final session verifies the export across both revisions and reports results and gaps. Independent QA still runs if configured.

## Consequences

Each phase begins with focused context and an inspectable account of earlier decisions. Each transition also costs time and tokens to prepare and validate the handoff. Missing details may require the next session to retrieve evidence again.
