# ADR 0006 — Workflow versions and selective migration

**Status** — Accepted

**Later amendments**

- [0134 A05](0134-architecture-audit-resolutions.md#354--authority-and-intervention) · On revocation, block new uses, identify dependent sessions and derived data, stop or isolate affected work and hold its slots until safe.
- [0134 A11](0134-architecture-audit-resolutions.md#353--durable-execution-and-module-ownership) · Switch workflow versions only at a quiet boundary, after dispatch stops, earlier messages are rejected and effects settle.
- [0134 A33](0134-architecture-audit-resolutions.md#354--authority-and-intervention) · Provide a persistent emergency hold that blocks new external actions, including reads. It is separate from pausing dispatch.

## Decision

Each [workflow run](../overview.md#what-is-a-workflow) records the definition version in effect when the run starts. Editing a definition creates a new version. Existing runs keep their version through queueing, waits, retries and restarts unless the operator explicitly migrates them. Each attempt records the version it used.

| Change | Effect on existing runs |
| --- | --- |
| Stages, routing, orchestration preset, agent prompts or models | Keep the run's version. New runs use the updated definition. |
| Broader permissions or relaxed approvals | Apply to new runs by default. Existing runs gain no additional authority automatically. |
| Lower concurrency | Apply the new limit immediately to dispatch. Let active attempts finish. Start more work only when usage falls below the limit. |
| Revoked access | Enforce immediately. Deny further use of the revoked permission, including by active attempts. |
| Stricter approval requirements | Recheck before the affected action, even if it was queued under the old rules. |
| Emergency pause | Pause affected runs immediately. Block further dispatch and external actions until resumed. |

The Orchestrator and Access Gateway enforce [current restrictions](0005-orchestration-policy.md#effective-authority) alongside the run's version. A pause or revocation cannot undo an external action already completed. Reconcile uncertain outcomes before retrying.

## Migrate to latest workflow version

1. The operator selects existing runs in the console and previews the impact of moving them to the latest version. Show the source and target versions, changed stages, affected inputs, approvals and proposed next action for each run.
2. The operator confirms which runs to migrate. Unselected runs keep their versions. Migration does not grant approval for a downstream action.
3. AgentForge records the transition and preserves prior attempts and artifacts with their original versions. Recheck affected gates before resuming. A late result from a previous version cannot replace newer accepted work.

**Example** — Runs A and B wait for clarification under version 3. Version 4 changes the Analyzer's approved model pool and requires approval before PR creation. The operator migrates only B. When answers arrive, [dynamic selection](0077-intelligent-model-selection.md) uses the version 3 pool for A and the version 4 pool for B, subject to current restrictions. Both require approval before publication.

## Consequences

The operator can explain which rules governed an earlier attempt while retaining immediate control over access and dispatch. AgentForge must retain older definitions and compare them during migration. The exact handoff for an attempt already executing during migration remains open.
