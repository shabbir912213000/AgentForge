# ADR 0141 — Temporal retries and the outbox boundary

**Status** — Accepted. Discussion decisions 374–375 refine [retry policy](0099-runtime-monitoring-and-recovery.md#157--retry-policy) and [reliable handoffs](0104-reliable-handoffs.md).

## 374 — One attempt per agent activity

Temporal [retries a failed activity without a limit by default](https://docs.temporal.io/encyclopedia/retry-policies), and a missed heartbeat counts as a failure. That would start a second attempt while the first might still be running, which [safe replacement](0099-runtime-monitoring-and-recovery.md#155--safe-replacement) forbids. Set a retry policy on every activity. Never rely on the default.

| Activity | Temporal attempts | Who decides what happens next |
| --- | --- | --- |
| Agent work, model calls, commands, sandbox work and external writes | **One** | The Orchestrator, using the shared retry allowance in PostgreSQL |
| Repeatable reads and database operations with a stable operation ID | A small explicit limit | Temporal, then the Orchestrator |

After a failed or timed-out agent activity, the workflow asks AgentForge for the recorded outcome first. The work may have finished before the acknowledgement was lost. If there is no result, confirm that the old attempt [stopped or was fenced](0139-sandbox-supervisor.md), charge the allowance and create a new attempt with new ownership. A timeout alone never proves that the attempt stopped.

Reads inside an agent activity use the same shared allowance. Do not add a second retry layer in an adapter or runner.

## 375 — What the outbox carries

Use the [transactional outbox](0104-reliable-handoffs.md) for messages that start **outside** a workflow. Today those are API commands such as start, answer, approve and cancel. The API commits the command and its message together. A sender then delivers the message to Temporal.

A handoff inside a workflow does not need the outbox. The activity commits the accepted result and progression decision in one transaction under a stable operation ID, then returns the decision. If the reply is lost, repeating the activity returns the same recorded decision. The workflow then schedules the next step, which Temporal records durably.

When one workflow has to notify another, it sends a Temporal signal with a stable message ID after its activity returns. The receiver deduplicates it.

## Example

1. The Analyzer finishes and its activity records an accepted verdict. The worker dies before replying.
2. Temporal reports a timeout and starts no second analysis. The workflow looks up the operation and finds the accepted verdict.
3. The workflow moves to its clarification wait. No second model call or outbox message was created.
4. The operator answers in the console. The API commits the answer with an outbox message, which reaches the waiting workflow once.

## Verification

Check in a test that every registered activity has an explicit retry policy and that agent activities allow one attempt. Stop heartbeats while an attempt is still running and confirm that no second attempt starts.

## Trade-off

The Orchestrator has to handle recovery that Temporal could have retried automatically. Each retry becomes visible, counted and safe.
