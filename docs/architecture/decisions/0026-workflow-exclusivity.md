# ADR 0026 — Workflow exclusivity by work scope

**Status** — Accepted. Option C combines configurable exclusivity by work scope with workflow priority.

**Later amendments**

- [0134 A26](0134-architecture-audit-resolutions.md#359--spending-controls) · Keep one balance per canonical ticket and apply the strictest enabled limit. Raising a limit is an audited change.
- [0134 A40](0134-architecture-audit-resolutions.md#355--discovery-evidence-and-clarification) · Identify a ticket by tracker instance and immutable ID across connections. Projects keep separate evidence and discovery records.
- [0145 D385](0145-pilot-delivery.md#385--equal-workflow-priority) · Hold a tie among eligible leaders for an unowned exclusive scope until resolved.

## Decision

A **work scope** identifies the responsibility a workflow takes on for a ticket, such as delivering the requested change or independently assessing readiness. Operators configure exclusivity and priority for workflows that serve these purposes.

**Standard**, **Bug** and **Emergency** are examples of delivery workflows. Each defines how to handle a kind of work. They compete for the same delivery responsibility when their selection criteria match the same ticket. The selected run coordinates the entire change across one or more repositories.

| Mode | Effect |
| --- | --- |
| Exclusive | The highest-priority eligible delivery workflow takes ownership of an unclaimed ticket's implementation across all affected repositories. |
| Non-exclusive | Independent work such as a readiness assessment or security review can proceed alongside the owner. It gains no authority to duplicate the owner's implementation. |

The implementation plan identifies repositories, components, dependencies and changes within the run. Discovering another affected repository updates that plan and triggers the relevant access and dependency checks. It does not select a new workflow. Each repository retains its [concurrency rules](0019-repository-concurrency.md), [merge prerequisites](0020-wait-for-merge.md), permissions and mandatory gates.

## Selection and handoff

1. Issue Finder supplies a ticket revision and matching evidence. The Orchestrator considers matching workflows and applies eligibility rules, including [cancellation exclusions](0025-rediscovery-after-cancellation.md), before comparing priorities.
2. For each contested scope, AgentForge records a single owner atomically across concurrent discovery attempts. If the scope or winner cannot be established, hold the disputed work and show the reason. An operator's choice between tied leaders is valid only for the reviewed candidates and revision. Equal priority cannot displace an existing owner. Independent work can proceed.
3. Record the matches, scopes, priorities, selected owner and reasons for excluding other candidates in the console. The selected workflow follows its configured stages. Releasing worker capacity during a wait leaves ownership intact.
4. If a higher-priority workflow later matches active work, apply the [workflow takeover policy](0027-workflow-takeover.md). Priority alone cannot replace an active run or start a second implementation of the same work.

Workflow priority chooses who owns a scope. [Implementation queue priority](0021-implementation-priority.md) determines which eligible ticket gets the next [available slot](0023-capacity-reservations.md).

## Example — a critical bug affects an API and a dashboard

1. Issue Finder selects a critical bug. Standard, Bug and Emergency all match the ticket. Emergency has the highest configured priority and takes ownership of delivery.
2. The initial investigation identifies an API defect. The Implementer discovers that the dashboard also needs a change and reports the evidence. The Orchestrator checks access and dependencies for the dashboard repository within the same Emergency run.
3. The run tracks each repository's baseline, commits and verification evidence. A separate non-exclusive security assessment can proceed when authorized.

## Consequences

Teams can reuse the same delivery policy for a single-repository fix and a cross-repository change. The run must track progress and dependencies for each affected repository while keeping a single delivery owner.
