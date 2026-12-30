# ADR 0008 — When a comment establishes a requirement

**Status** — Accepted. [ADR 0061](0061-clarification-and-confirmation.md) defines the maximum objection period, early confirmation and reanalysis.

**Later amendments**

- [0134 A14](0134-architecture-audit-resolutions.md#355--discovery-evidence-and-clarification) · One unsolicited instruction starts the objection clock and is not unanimous agreement by itself. Hold only affected decisions when timing or participation is uncertain.
- [0134 A20](0134-architecture-audit-resolutions.md#357--publication-safety) · Match incoming comments against AgentForge's own writes before treating them as human. Assess later human edits separately.

## Decision

A [listed requirement contributor](0135-requirement-authority.md#362--requirement-contributors) can establish a product requirement through a clear instruction that remains unchallenged. No second endorsement is required for a low-risk change. A [material decision](0135-requirement-authority.md#363--material-decisions-need-an-explicit-answer) needs an explicit answer from the operator or a named owner. A team can settle a change in the discussion before anyone updates the ticket description. In M1 [only the operator settles requirements](0144-first-milestone-scope.md#382--scope-and-order).

Assess each instruction in context. Read the thread alongside the description and acceptance criteria. A clear replacement of an older requirement can supersede it. If the relationship is unclear, investigate the conflict. A suggestion, question or unresolved disagreement does not become a decision through silence.

This authority concerns the behavior the team wants. Comments cannot authorize tool use, grant access, waive QA or approve publication. The [orchestration policy](0005-orchestration-policy.md) still governs those actions.

## Local working hours

Count only the [local working hours](0009-participants-and-calendars.md) of participants active when the objection period opens. [Later replies](0010-active-participants.md#replies-during-an-open-objection-period) can strengthen support or put confirmation on hold without extending the deadline. Outside each original participant's working hours, their clock pauses. Elapsed time is unavailable as a mode or fallback.

### Waiting period and exceptions

Use the [project maximum and early confirmation rules](0061-clarification-and-confirmation.md). Zero means immediate assessment. Operators can configure a shorter or zero delay for particular people, such as project owners, by email address. They must be listed contributors. Resolve the address through the tracker or identity adapter to a verified account. If identity cannot be matched, use the ordinary delay. Keep mappings in private configuration.

1. **Identify the instruction.** Track the specific requirement, source comment revision and evidence for the interpretation. Count from the original posting time or the last edit that changed its meaning. Existing comments can already have satisfied the delay when discovered.
2. **Wait for objections.** Record the calendars used and the resulting deadline in UTC. Temporal preserves the deadline without occupying a worker. Unrelated comments, acknowledgements and duplicate notifications leave it unchanged. Compatible work may continue against its original inputs.
3. **Check for a dispute.** An objection or incompatible instruction from anyone puts the affected requirement in dispute, even for a zero-delay author. A timer cannot settle an active dispute. The operator reviews an objection from an unlisted account. Reassess when an authorized person resolves the dispute. Other requirements can proceed independently.
4. **Confirm against current evidence.** At early confirmation or expiry, refresh the relevant discussion and fields. If the source is unavailable, retry before concluding that nobody objected. If the instruction stands, its author is listed and the decision is not material, apply [impact assessment and batching](0007-evidence-and-rework.md) once. A withdrawn instruction creates no work.
5. **Reopen if necessary.** A later objection triggers reassessment of the affected decision and dependent work. Preserve prior commits and evidence. Hold affected publication when the dispute could invalidate it. A challenge alone does not establish the opposite requirement or request a rollback.

## Example

Assume every person below is a listed contributor and each point is low risk. Assume one calendar open from 09:00 to 17:00 local time, a four-working-hour maximum and an immediate exception for one project owner. Times below use the same local calendar.

| Time | Comment or event | Effect |
| --- | --- | --- |
| 09:00 | A developer writes “Include the timezone in the CSV.” | Pending until 13:00 unless confirmed earlier. |
| 09:30 | Another participant asks about the file name. | The timezone deadline stays at 13:00. |
| 10:00 | A participant writes “Leave the timezone out. Our importer rejects the extra column.” | The timezone decision is disputed. Neither instruction can win by waiting. |
| 10:15 | The configured owner writes “Use UTF-8 for the file.” | The independent encoding instruction can take effect immediately. |
| 13:00 | The original deadline passes. | The timezone dispute remains open. No timezone rework is queued. |

## Trade-off

The team can give directions where it already discusses the work. A longer delay gives people more time to object and can defer useful changes. An immediate exception shortens that wait but increases the chance of revisiting work after a late objection.
