# ADR 0009 — Participant discovery and working calendars

**Status** — Accepted. [ADR 0061](0061-clarification-and-confirmation.md) adopts these defaults and the inheritance order.

**Later amendments**

- [0135](0135-requirement-authority.md) · Discovering a participant never lets that person settle a requirement.

## Decision

AgentForge discovers people through interactions it already has permission to read, including ticket comments, pull request reviews and document edits. The operator can correct or complete their details without pre-registering every participant. Discovery grants no access or approval rights. It does not automatically add someone to every [objection period](0008-requirement-comments.md).

Each person's set time zone is their working time zone. The only schedule settings are working days and daily working hours. Every minute within the configured interval counts on each selected day. Never infer a schedule from geography or posting activity.

### Discovery and resolution

1. An adapter supplies the source account identifier and evidence of the interaction. The Knowledge module reuses an existing entry for that account within the connection. Link accounts across providers only with verified identity evidence or operator confirmation. A matching display name is insufficient.
2. Use a visible profile time zone when available. If the zone is missing or conflicting, raise one inbox item for the operator to set it manually. Subsequent interactions reuse the pending item. Keep the source of each value and preserve a manual override until the operator clears it.
3. The console shows the person's time zone, effective working days and hours, and where the settings came from. Hold only deadlines that require an unresolved zone. A [later participant's reply](0010-active-participants.md#replies-during-an-open-objection-period) can be assessed while their profile is incomplete. Never silently substitute server time or elapsed hours.
4. After resolution, calculate affected waits from the original comment or meaningful edit, including working time already passed. Refresh the discussion before confirmation. Keep the audit of the calendar and deadline used.

### Working calendar defaults

For working days and hours, use installation defaults, then project, team and individual overrides in that order. Inherit each setting unless explicitly changed. Always interpret the resulting hours in the person's own zone.

| Setting | Default | Configurable alternative |
| --- | --- | --- |
| Working days | Monday to Friday | Any weekly pattern |
| Working hours | 09:00–17:00 | A different local start and end time |

### Example

A reviewer in Dhaka uses `Asia/Dhaka` and works Monday to Friday, 14:00–22:00 local time. A colleague in Copenhagen uses `Europe/Copenhagen` and works Monday to Friday, 09:00–17:00 local time. Each person's hours follow their own zone's daylight saving rules. The overlap can change during the year.

## Consequences

Discovery reduces onboarding work. Missing profile data can require operator attention, but it need not stall unrelated tickets. Keep account mappings, individual schedules and overrides in private deployment data.
