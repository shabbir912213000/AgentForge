# S2.4 · Decide a simulated read in Inbox

[Fixture startup](../fictional-run.md#start-from-a-checkout) · [Gateway](gateway.md) · [Acceptance criteria](../backlog/foundation.md#s24--decide-an-ask-once-and-resume-the-correct-operation) · [Grant scope](../architecture/decisions/0072-batched-permission-requests.md) · [Timeouts](../architecture/decisions/0073-permission-request-timeout.md)

A simulation has one registered reader and one fictional ticket from its project. Inbox groups its requests by reader, ticket and run. The original simulation attempt remains session-bound for up to ten minutes. A pending operation survives that attempt, sign-out and restarts. PostgreSQL stores the wait without a worker, workflow or capacity reservation. No live adapter or model participates.

## Operator walkthrough

1. Rebuild, run `infra` and the explicit `migrate` command with both applications stopped, then start the API and sign in. Follow [project setup](project-settings.md#set-up-the-fictional-connection). Keep the seed mappings and save **Ask** for Implementation Analyzer → Read repository contents in Storefront.
2. In **Simulate a read**, select Implementation Analyzer, Read repository and Portal. Choose **Check read access**. Choose Ledger and **Add read to this run**. Both requests report Ask with zero calls.
3. Open **Review this run in Inbox**. Check the project, reader, ticket, run, target revision, expected evidence and denial impact. Select Portal only and choose **Allow once**. Wait for Dispatch Allow. Expand **Permission audit** for the decision and its timestamps. Refresh the page. Ledger remains pending.
4. Select Ledger. **Always allow** is unavailable across the [project boundary](../architecture/decisions/0136-project-scoped-access.md). Choose **Deny** to stop just this read, or **Allow for this run** to cover reads and searches of Ledger for this reader until the run ends. **Revoke run grant** blocks subsequent use. **End simulation** terminates pending requests and run grants. Earlier receipts remain readable.
5. To test a persistent change, start another simulation and request Portal, Orders and Ledger. Select only Portal and choose **Always allow**. Refresh Inbox. All three rows show the current Storefront policy of Allow alongside the original reason for each request. Orders and Ledger still need a decision. Future Storefront runs can read mapped repositories. Ledger still crosses the project boundary. Use Settings to restore Deny or Ask and end any remaining simulations.

Each simulated read treats its selected evidence as required. Denial never schedules another read. A permission decision cannot answer a requirement or enable a write. The fixture returns disposition metadata for resumed work. A separate Gateway check is required to disclose evidence.

## Clocks and recovery

Pending requests expire after 72 elapsed hours. Allow once grants last 30 minutes from approval, including queue time. Configure the API with `AF_ASK_SECONDS` and `AF_ONCE_SECONDS` before starting the host. Both accept 1–2592000 seconds. Stored UTC deadlines survive configuration changes. For a quick rehearsal, start with `AF_ASK_SECONDS=15`, request a read and wait for Expired. **Approve and resume** creates a fresh, single-use intent linked to that timeout. It preserves the denial and the saved Ask setting.

Changing `AF_ONCE_SECONDS` updates the Inbox revision. On refresh, Inbox clears selections so the operator can review the new duration before approving. Existing grants keep their original expiry and committed commands still return their receipts.

A change to project settings invalidates outstanding operations. Review the new scope and start a new simulation. The one exception for pending work is the reviewed Ask → Allow promotion made in Inbox. Older waits keep their individual authorization requirement. A fresh internal attempt uses the current definition, connection, reader, action and target revision. The browser cannot extend an expired attempt. A missing credential produces an evidence-unavailable denial.

The API polls committed intents every two seconds. Decision, expiry, dispatch and settings changes serialize on the fictional connection. For immediate reads the local adapter call record, audit and unique intent disposition commit together. On lost acknowledgement the next dispatch first checks for that disposition. A prior transaction that rolled back left no adapter effect. A retry checks current authority again. A denied or completed disposition ends delivery. This proof applies to the transactional simulator. External effects with independent commit points need provider reconciliation before retry.

Use [Operations](controls.md) to inspect pauses and queued reads. To test revocation during a read, check **Simulate a delayed response** before **Allow once** or **Allow for this run**. The read holds a slot until the simulator records its result or isolates it. The API option is `"deferCompletion": true`.

If **Allow once** expires during a delayed read, the simulator isolates the read, removes its copies and releases the slot. The outcome remains unresolved. Choose **Return late result** in Operations to record the denial. Inbox then offers **Approve and resume** if the run is still eligible. Returning a result never repeats the read.

Revoking a covered read withdraws access to that target under the same run grant. For example, revoking Orders also stops its queued graph lookup and isolates its active cached read. Portal keeps its own access. **Revoke run grant** withdraws coverage for every target under that grant.

When a [Gateway read](gateway.md#api-and-audit) returns evidence with reason `run_grant`, the response includes `runGrantEventId`. The console checks that exact Run event against the current Inbox and follows any revoked target's history through its Covered event to the original Run event. If it cannot confirm coverage, it discards the evidence without repeating the read. A later grant cannot restore that evidence.

To try a replacement, open Inbox in another tab. Grant a Ledger read for the run, then revoke it. In the original simulation choose **Search repository** for Ledger and **Add read to this run**. Approve that request for the run. Choose **Read cached evidence** and add it to the same run. The new grant permits the cached Ledger result. Revoking it removes the result on refresh.

## Administration API

Use the [session protocol](local-session.md#http-and-live-updates) and [generated contract](../../contracts/v1.json). Send the matching Origin and `X-AgentForge` proof on POST. The base path is `/api/v1/administration/gateway/permissions`.

- GET returns the current revision and grouped operations, including deadlines, history and dispatch receipts. A dispatch outcome of `Active` or `Isolated` means the simulated call still awaits a terminal result. Each row reports the reader's `currentPolicy` for the action in the run's project and preserves the original Ask `reason`. Add `?runId=<UUID>` to inspect one simulation. Each request ID is the original Ask decision ID. A repeat of the same operation and resource in that simulation reuses the original Ask. Query Inbox for its current state.
- POST a selection with a new UUID in `Idempotency-Key`. Supply the Inbox revision and each selected operation's current event ID. The revision covers both project settings and the displayed Allow once and Approve and resume lifetime. The receipt records `selectedRequestIds` separately from the resulting `intents`. One run grant can cover both Portal and Orders. The audit field `explicitlySelected` records whether the operator selected each request, even when the grant covers both. A repeat with the same key and payload returns that receipt. A changed payload returns 409 `key_conflict`. Stale submissions return 409 `permission_stale`. An attempted cross-project Always returns 403 `scope_mismatch`.
- POST `/{intent}/dispatch` to deliver or reconcile one authorized intent explicitly. The server resolves every operation detail from storage. Concurrent delivery returns the same disposition, including after restart. An earlier success grants no new read.

```json
{
  "runId": "<run UUID>",
  "expectedRevision": "<inbox revision>",
  "choice": "Once",
  "selected": [
    { "requestId": "<request UUID>", "expectedEvent": "<current event UUID>" }
  ]
}
```

| Choice | Effect |
| --- | --- |
| Once | Only the selected pending operations |
| Run | Also covers other pending and future reads of the same action in this run's project. Outside that project, covers only the named resource |
| Always | Selected in-project requests and the saved action for future runs in that project |
| Deny | Stops only the selected requests |
| Resume | Fresh authority for an expired request or elapsed grant. An unresolved call returns 409 `read_unresolved` |
| Revoke | Withdraws the selected grant, including dependent queued reads. Isolates affected active reads. Change saved permissions in Settings |
| End | Ends the simulation. Send an empty selection |

## Reproduce

Run [the disposable suite](../fictional-run.md#reproduce-the-checks) for both profiles. To isolate this journey after the same locked builds and browser installation, use the [focused Gateway instructions](gateway.md#reproduce) with `-PermissionsOnly` in place of `-GatewayOnly`. The [API check](../../tests/AgentForge.Tests/Recovery.Permissions.cs) starts the [Chromium journey](../../src/console/browser/permissions.spec.ts). Run `dotnet test --no-build --filter Category=Database` for [expiry races and dispatch recovery](../../tests/AgentForge.Tests/DatabaseTests.Permissions.cs) against disposable PostgreSQL.
