# ADR 0022 — Emergency interruption

**Status** — Accepted. Option C, adaptive interruption, is the default. Interruption policies are configurable. Suggested initial settings are listed separately below.

## Decision

When an explicitly designated emergency is eligible for implementation and no slot is free, the Orchestrator applies the configured interruption policy. A [queue promotion](0021-implementation-priority.md) alone cannot trigger an interruption. Check permissions, dependencies and [repository concurrency](0019-repository-concurrency.md) before asking anyone to pause.

With adaptive interruption, use reported execution state, priority and checkpoint availability to choose the least disruptive eligible attempt to pause. The Orchestrator needs no code inspection or estimate of percentage complete.

| Reported state | Adaptive action |
| --- | --- |
| Work just started or reached a safe milestone | Request a checkpoint and pause. |
| Edits in progress | Request a pause at the next safe checkpoint. |
| Final tests expected to finish shortly | Prefer letting them finish if another suitable attempt can pause or the slot will be free shortly. |
| External action in progress or outcome unknown | Leave the attempt alone until its outcome is confirmed. Reconcile uncertain effects before retrying. |
| Another emergency | Preserve it unless the operator explicitly authorizes interruption. |

A pause request does not free capacity. The worker saves a recoverable checkpoint, stops execution and acknowledges the pause. AgentForge records the pause and releases capacity only after confirmation. Recheck the emergency's eligibility before dispatch. If no safe pause or free slot becomes available within the configured wait, alert the operator and keep the emergency queued. A timeout cannot authorize a forced stop or an extra slot.

An automatically paused ticket can return to the eligible queue when automatic resumption is enabled. Respect subsequent operator holds. Before resuming, recheck inputs, permissions and capacity and follow [hybrid checkpoint recovery](0018-hybrid-checkpointing.md). Record the trigger, selected attempt, reason, checkpoint and outcome.

## Proposed initial settings

| Setting | Proposed value |
| --- | --- |
| Automatic interruption | Explicitly designated emergencies only |
| Wait before escalation | 5 minutes |
| Reserved emergency slots | 0 |
| Automatic resumption | Enabled |
| Operator notification on interruption | Enabled |

Operators could instead require approval before interruption or have emergencies wait for the next available slot. Any reserved emergency capacity counts toward the configured limits.

## Example — two busy Implementers

1. An eligible emergency arrives. A is finishing tests. B has just finished a recoverable edit. The Orchestrator requests a pause from B and leaves A running.
2. B saves its checkpoint and confirms it has stopped. AgentForge releases B's slot, rechecks the emergency and dispatches it. If B fails to acknowledge, the slot remains occupied until AgentForge confirms execution has stopped.
3. A finishes. With automatic resumption enabled, B can resume from its validated checkpoint in the newly available slot if it is next in the queue and still eligible.

## Consequences

An emergency can start sooner without keeping a slot idle. Pausing and restoring work costs time, and an emergency may still wait when no attempt can pause safely.
