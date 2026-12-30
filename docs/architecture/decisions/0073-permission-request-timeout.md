# ADR 0073 — Automatic denial of unanswered permission requests

**Status** — Accepted. Discussion decision 91 selects automatic denial. Decision 92 sets the configurable default to **72 elapsed hours** and adds **Approve and resume** for blocked work.

**Later amendments**

- [0134 A04](0134-architecture-audit-resolutions.md#354--authority-and-intervention) · An Allow once approval is claimed once for one unchanged operation and expires 30 minutes after approval by default. Every provider retry is rechecked.
- [0134 A13](0134-architecture-audit-resolutions.md#355--discovery-evidence-and-clarification) · A denial blocks work only when the evidence is required. Reassess without optional evidence and disclose the gap.

## Decision

Count continuously from the time each [Ask request](0071-action-permission-states.md) becomes pending, including nights and weekends. Record the deadline in UTC. The [working calendars for requirement confirmation](0061-clarification-and-confirmation.md) do not apply to permission requests.

When a request reaches its deadline without a response, AgentForge automatically denies that request. The agent's saved setting remains **Ask**. Expiry grants no access and cannot trigger the requested operation.

This deadline covers an unanswered request. A granted **Allow once** has its own clock and expires 30 minutes after approval by default.

## Handoff and failure behavior

1. The Orchestrator records a deadline for each pending request. Temporal preserves the wait without holding a worker slot. Restarts and duplicate notifications keep the original deadline.
2. At expiry, apply the denial only if the request is still pending. In a [batch](0072-batched-permission-requests.md), preserve decisions already made and check each remaining request against its own deadline. Record the timeout in the access audit and show the reason in the console.
3. A late response cannot authorize an expired request. Cancellation ends outstanding waits. Replaying a timeout cannot create a second decision or restart a cancelled run.
4. Return the denial to the requesting agent for reassessment. If permitted evidence is sufficient, continue and disclose the gap. If the operation is essential, report the missing prerequisite and hold affected work. Do not automatically resubmit the same unanswered request.

## Approve and resume

Expiry ends the permission request. It does not cancel the run or delete saved results and checkpoints. [Recovery and retention rules](0018-hybrid-checkpointing.md) still apply.

1. If the operation still blocks an active run, the console offers **Approve and resume** on the expired request. Show the current operation, affected resource, applicable revision and any changes since expiry. The operator can act without recreating the request or restarting the workflow.
2. On selection, the Access Gateway rechecks the current scope, revision, permissions and other gates. If the operation has changed since it was shown, refresh the details for review. If access was revoked or another prerequisite is missing, show the blocker. Never restart a [cancelled run](0024-run-cancellation.md).
3. For an eligible operation, record a fresh authorization linked to the original timeout. Preserve the denial in the audit and keep the agent setting unchanged. A repeated submission cannot dispatch duplicate work.
4. The Orchestrator resumes the same run when capacity is available. Reuse current evidence and the latest valid retained checkpoint. Repeat affected work if inputs changed. Reconcile uncertain external writes through the [External Operation Ledger](0042-external-operation-ledger.md) before retrying.

## Example and trade-off

The Analyzer requests two documents on Friday at 15:00 UTC. The operator approves one with **Allow once**. The request for a required contract expires on Monday at 15:00 UTC. The Analyzer returns [Blocked](0059-analyzer-readiness.md). On Tuesday the operator selects **Approve and resume**. After the checks pass, the Analyzer retrieves the contract and reuses the first document if still current.

Automatic denial bounds the wait for a response. A short timeout can leave essential work blocked while the operator is away.
