# ADR 0042 — External Operation Ledger and provider-aware reconciliation

**Status** — Accepted. Option C uses a centralized External Operation Ledger for every external write across agents and integrations.

**Later amendments**

- [0134 A21](0134-architecture-audit-resolutions.md#357--publication-safety) · An operation approved for an exact revision needs an atomic provider precondition or equivalent. Otherwise leave it manual.

## Decision

The Access Gateway records each intended write in AgentForge's PostgreSQL database before sending it to a provider. MCP and native adapters use the same ledger. An agent requests the operation through the gateway. The provider adapter knows how to identify its outcome and whether a retry is safe. The Orchestrator coordinates waits, bounded retries and operator intervention.

Record the stable operation identifier, run, originating agent, connection, action, resource, revision, authorization reference and intended change. Track attempts, status, provider identifiers and reconciliation evidence. Keep secrets out of the ledger and pass only references and small metadata through Temporal history.

Give each distinct write its own identifier. A retry of the same write retains its identifier and original intent. Prevent concurrent dispatch of the same operation. If the intent changes, require a new operation and check authorization for the changed scope.

## Recovery after an uncertain outcome

If a request may have reached the provider, consult the ledger and use authorized provider checks before repeating it. A timeout, worker restart or empty search result alone cannot establish that a write failed.

| Available evidence | Next action |
| --- | --- |
| The provider confirms the original write succeeded | Record the outcome and remote identifier. Return the existing result without repeating the write. |
| The provider confirms the original operation ended without applying the change | Allow a bounded retry after rechecking the run, current revision and authority. |
| The provider guarantees duplicate protection for this exact request and the key remains valid | An authorized retry can reuse the original idempotency key and unchanged request. |
| The provider is temporarily unavailable | Preserve the uncertainty. Wait without a worker and retry the lookup within limits. |
| Several matches are plausible or evidence remains inconclusive | Hold the write and show the operator the original intent, attempts and evidence. |

Recheck current permissions and approvals before every retry. An old grant recorded in the ledger cannot authorize a new attempt. [Cancellation](0024-run-cancellation.md) can require reconciling a write already in flight, but never permits resending the cancelled request. Record confirmed external effects even when the run can no longer advance.

## Example — draft PR creation

1. The PR Agent requests a branch push and a draft PR. The gateway records separate operations. The push succeeds. The connection drops after the Git host receives the create request.
2. On recovery, the gateway reuses the confirmed push result. The Git adapter checks the draft request using the provider's operation reference and the intended repository, branches and revision.
3. The adapter confirms the original PR exists. The gateway records its identifier and the Orchestrator resumes monitoring that PR. If the adapter cannot distinguish two candidates, the operator receives both references and no new PR is created.

## Consequences

The ledger connects local [result acceptance](0041-controlled-result-acceptance.md) to observed external effects. It cannot make a remote write part of the local database transaction. Providers with weaker reconciliation capabilities can require longer waits or manual investigation.
