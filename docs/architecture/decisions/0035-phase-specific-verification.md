# ADR 0035 — Phase-specific verification

**Status** — Accepted. Option C assigns verification criteria to each implementation phase.

## Decision

The Implementer defines completion criteria and the checks due in each phase when [planning the ticket](0034-implementer-defined-phases.md). It runs the applicable checks and records the results against the revisions tested. AgentForge validates the evidence before the Orchestrator starts the next session.

| Situation | Handoff rule |
| --- | --- |
| Current phase meets its criteria | Carry the results and outstanding later checks into the [next session](0033-implementation-phase-sessions.md). |
| A check depends on work planned for a later phase | Record the check, the missing prerequisite, the reason for deferral and the phase responsible for running it. Keep it outstanding until verified. |
| A check fails unexpectedly | Hold advancement while the Implementer investigates. Record the cause, correct affected work and rerun the checks needed to meet the phase criteria. |
| A required check cannot run | Record the obstacle and follow [cause-based recovery](0036-verification-recovery.md). An unavailable check cannot satisfy a requirement. |
| A later change affects earlier evidence | [Reassess affected results](0007-evidence-and-rework.md) and repeat invalidated checks against the updated revisions. |

Before declaring implementation complete, AgentForge requires current passing evidence for every mandatory implementation check, including those carried forward from earlier phases. The Implementer's checks are separate from [independent review and QA](0015-sequential-verification.md), which run after implementation when configured.

## Example — order export

1. The Implementer builds the export API and runs its unit tests. The browser download check needs the dashboard button planned for phase two. The Implementer records that dependency and assigns the check to phase three.
2. A fresh session adds the button. A dashboard test unexpectedly fails because the client requests the wrong route. The Implementer fixes the route and reruns the test before handing off.
3. The final session verifies the download against both revisions. AgentForge checks that all mandatory evidence is current before advancing the configured workflow.

## Consequences

Targeted checks catch defects before the next session inherits them. Deferring checks that need unfinished components avoids repeatedly running tests that cannot yet succeed. The plan and each handoff must preserve outstanding checks so they cannot be lost between sessions.
