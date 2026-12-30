# ADR 0019 — Repository concurrency

**Status** — Accepted. [ADR 0020](0020-wait-for-merge.md) governs tickets that depend on another change.

## Decision

The operator can choose a concurrency strategy for each repository. **C — Impact-aware parallel implementation** is the initial default. A team can change the strategy for one repository without changing the others.

| Strategy | When two tickets affect the same repository | Trade-off |
| --- | --- | --- |
| A — Repository-level locking | Allow one active implementation at a time. Queue other implementations for that repository. | Simple to enforce, but independent work waits too. |
| B — Unrestricted parallel implementation | Allow concurrent implementations without checking for potential overlap as a condition of dispatch. | Maximizes parallel work, but conflicting edits may require reconciliation and retesting later. |
| C — Impact-aware parallel implementation | Run independent changes concurrently. Serialize competing changes to the same behavior or contract. Investigate uncertain overlap before dispatching both. | Preserves parallel work in independent areas. Assessments cost time and can miss conflicts or delay compatible changes. |

Every strategy uses isolated checkouts and separate feature branches. Apply each affected repository's strategy, [workflow gates and capacity limits](0005-orchestration-policy.md), permissions and known dependencies across all workers. A consumer that needs a new library contract can have a dependency even when the repositories differ.

## How the Orchestrator applies option C

Use the selected ticket revisions, current repository mappings, code structure, recorded dependencies and any accepted analysis. Two edits in different files can change the same pricing rule. Sharing a repository alone gives insufficient evidence of a conflict.

The Orchestrator applies scheduling rules and records the evidence and reason for starting or waiting. Delegate questions about code behavior to a permitted specialist when needed. The [minimum workflow](0003-core-delivery-agents.md) can use the Implementer's assessment without requiring an Analyzer. If the available evidence cannot resolve a possible conflict, hold the competing work without occupying an implementation slot and surface the reason under the workflow's escalation policy.

Recheck the affected inputs before dispatch and the target revision and dependencies before publication. If the evidence changes, [reassess affected work](0007-evidence-and-rework.md).

## Example — three tickets in one repository

1. The Issue Finder selects three tickets. The Orchestrator dispatches A to change how discounts are calculated.
2. B changes the same discount calculation. The Orchestrator records the overlap with A and queues B even though another implementation slot is free.
3. C changes the account settings page. Current evidence shows it is independent, so the Orchestrator dispatches C in a separate checkout.
4. The Implementer returns A's exact change and test evidence. The Orchestrator reassesses B against the actual change. If B requires A's change, B waits for merge. If the evidence establishes independence, B can proceed when the other gates permit it.
