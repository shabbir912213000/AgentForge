# ADR 0036 — Recovering from unavailable verification environments

**Status** — Accepted. Option C uses cause-based recovery, automatic resumption and continued independent work within the current phase. Apply the configurable [runtime retry policy](0099-runtime-monitoring-and-recovery.md) within existing limits.

**Later amendments**

- [0134 A23](0134-architecture-audit-resolutions.md#356--delivery-and-ownership) · Find release prerequisites that block their own publication during planning. Use a local candidate only where the check allows it. Otherwise propose a split.

## Decision

When a required check cannot run, the Implementer records the affected check, revision, missing prerequisite and diagnostic evidence. The Orchestrator applies the recovery policy using that evidence. If the cause needs investigation, delegate it to a permitted agent within the configured limits.

| Cause | Action |
| --- | --- |
| Temporary network failure or unavailable service | Retry with bounded backoff or wait for a recovery signal. |
| Expired credentials | Have the trusted connector attempt authorized renewal. Escalate if renewal is unavailable or fails. |
| Missing permission | Notify the operator immediately. Resume only after access is granted and rechecked. |
| Missing local dependency | Restore it inside the isolated workspace if permitted. Otherwise report the missing prerequisite. |
| Broken environment or exhausted retries | Show the operator the failed check, diagnostic evidence and action needed. Stop repeated attempts until the condition changes. |
| Implementation defect | Return the evidence to the Implementer for correction and fresh verification. |
| Uncertain cause | Investigate within limits, then escalate if unresolved. Preserve the original evidence. |

## Work and waiting

The Implementer may continue independent work in the current phase while a check is blocked. Record the obstacle against the check. Keep the [capacity reservation](0023-capacity-reservations.md) while the Implementer is working. A check due now remains outstanding under [phase-specific verification](0035-phase-specific-verification.md). An outage cannot move it to a later phase or satisfy a gate.

When no independent work remains, save a [checkpoint](0018-hybrid-checkpointing.md) and enter **Waiting for Environment**. Release the worker slot once execution has stopped. Temporal preserves the wait across restarts. Infrastructure failures and retries consume no [correction cycles](0016-rework-limits.md).

On recovery, the Orchestrator automatically rechecks the run state, inputs, permissions and capacity. Respect subsequent cancellation and operator holds. If the Implementer is still active, route the check to that attempt. Otherwise resume from the validated checkpoint when capacity permits. Repeated recovery signals cannot start a second Implementer. Run the pending check against the current revision and repeat any checks invalidated by intervening changes. A healthy environment alone supplies no verification result.

## Example — test database outage

1. The test database is offline when the Implementer attempts an export query test. It records the obstacle and continues with independent formatter tests in the same phase.
2. The database remains unavailable after the formatter tests finish. The Orchestrator records the wait and frees the slot for another ticket.
3. After a recovery signal, AgentForge validates the saved state and reserves capacity. The Implementer reruns the query test. Only current passing evidence satisfies that check.

## Consequences

Independent work can proceed during temporary outages. Reliable recovery requires tracking which checks remain blocked, what they depend on and which revision each result covers.
