# ADR 0025 — Rediscovery after cancellation

**Status** — Accepted. Option C lets the operator choose when Issue Finder may reconsider a ticket. **Until manually re-enabled** is the default.

**Later amendments**

- [0134 A29](0134-architecture-audit-resolutions.md#360--recovery-and-artifact-integrity) · Recover cancellations, exclusions and dispatch pauses with revocations. If continuity is uncertain, hold affected work before any dispatch.

## Decision

When the operator selects [Cancel or Force cancel](0024-run-cancellation.md), record the rediscovery choice in AgentForge for the ticket and workflow. Identify the ticket within its tracker connection and use the stable workflow identity across [definition versions](0006-workflow-versioning.md). The exclusion survives a restart. It leaves the tracker and independent workflows unchanged.

| Operator choice | When Issue Finder may reconsider the ticket |
| --- | --- |
| **Until manually re-enabled** | An operator explicitly lifts the exclusion. Ticket edits and new workflow versions leave it in place. |
| Until requirements change | A [confirmed material change](0007-evidence-and-rework.md) alters the requirements recorded at cancellation. Discussion, unrelated edits and a changed timestamp alone do not qualify. |
| Until a specified date | The selected date and time have arrived. |
| Cancel current run only | The next discovery cycle may select the ticket again, even at the same revision. |

Manual and scheduled discovery apply the same exclusion. Show the ticket, workflow, cancelled run, operator, time, reason if supplied and release condition in the console. Record why each matching ticket was excluded and when the exclusion was lifted.

## From cancellation to a new run

Apply the choice as soon as cancellation is requested. Recheck it before starting work so a candidate selected earlier cannot bypass it. The previous run must finish cancellation before a replacement can start. If a release condition cannot be verified, retain the exclusion and show the missing evidence.

Once the condition is met, recheck current filters, duplicate work, permissions and other gates. Reconsideration allows a new run even if the ticket revision is unchanged. Repeated discovery cannot create duplicate runs. The cancelled run stays terminal.

## Example — a ticket still assigned after cancellation

1. The operator cancels delivery and accepts the default. AgentForge records the exclusion without editing the ticket.
2. The scheduled Finder still matches the ticket. It records the exclusion in the console. An independent readiness workflow can still consider the same ticket.
3. The operator re-enables delivery. At the next discovery, Issue Finder checks the current ticket. If it still qualifies, AgentForge can start one new delivery run under the current workflow version.

## Consequences

The default prevents the next scheduled scan from undoing an operator's cancellation. It can also leave a ticket excluded indefinitely, so operators need a visible list of exclusions and a way to lift them.
