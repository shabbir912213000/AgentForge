# ADR 0038 — CI-triggered rework

**Status** — Accepted. Option B gives CI a separate configurable allowance. [ADR 0016](0016-rework-limits.md) records the current defaults for all sources and the configurable total per ticket.

**Later amendments**

- [0134 A22](0134-architecture-audit-resolutions.md#357--publication-safety) · Tie each check to its trusted producer, job, event, tested head or merge tree, target and attempt. Hold ambiguous evidence.

## Decision

The Orchestrator sends the failing check, tested revision and available diagnostics to the Implementer for assessment. A correction for a defect introduced by the implementation consumes one CI cycle and one shared cycle per batch. Count across all repositories and PRs for the ticket. Group compatible findings awaiting correction together.

| Finding | Action |
| --- | --- |
| Compilation error, failing test or static analysis violation introduced by the change | Check both limits before starting the correction. If either would be exceeded, request [operator intervention](0017-operator-intervention.md). |
| Unavailable runner, expired credential or service outage | Apply [cause-based recovery](0036-verification-recovery.md). Infrastructure recovery consumes no correction cycle. |
| Duplicate notification or retry of the same check without code changes | Reconcile the result and preserve the counters. |
| Unrelated pre-existing failure | Record the evidence and report the blocker without charging a correction cycle. |

Keep failed mandatory checks outstanding regardless of the accounting outcome. After a correction, repeat affected verification and follow the [publication policy](0037-publication-strategies.md) for the current revision. A retry of an existing correction batch preserves its identity and counts.

## Example

1. Two CI jobs report the same missing dependency in a new build configuration. The Implementer confirms the defect and fixes it in one batch. The CI and total counters each increase by one.
2. The next CI run times out during runner provisioning. A retry uses no additional cycle.
3. CI reveals a separate regression. A second correction exhausts the default CI allowance. Any further CI correction needs an operator grant even if the ticket has unused total capacity.

## Consequences

CI can uncover defects in configurations unavailable during local verification. A separate allowance preserves room for these corrections after QA. The shared limit still bounds repeated work across all three sources.
