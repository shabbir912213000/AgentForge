# S2.5 · Control dispatch and revoke a simulated read

[Fixture startup](../fictional-run.md#start-from-a-checkout) · [Inbox](permissions.md) · [Acceptance criteria](../backlog/foundation.md#s25--revoke-access-and-control-dispatch-during-an-outage) · [Pause dispatch](../architecture/decisions/0115-live-operations.md#241--pause-dispatch) · [Revocation and emergency hold](../architecture/decisions/0134-architecture-audit-resolutions.md#354--authority-and-intervention)

Open **Operations** in the signed-in console. The controls apply to the fictional Access Gateway. They survive restarts and sign-out. No model, provider or runner participates. The S1 fictional workflow stays available because it makes no agent assignment or external call.

| Control | What stops | What continues |
| --- | --- | --- |
| Pause dispatch | New assignments within the installation, project or workflow | Active assignments, operator connection checks and local supervision |
| Emergency hold | New external operations across the installation, including reads by active assignments and connection checks | Local supervision, deadlines and recording outstanding results |
| Revoke in Inbox | Further use of the selected grant, including dependent reads and derived copies | Audit and unrelated authorized work |

Each hold needs its own release. An operation already sent may still return. A pause leaves existing permissions and their deadlines in force. Denied operations never retry automatically.

## Rehearse an outage

1. For an upgrade, stop both applications, rebuild and run `infra`, `migrate` and `build` before starting the applications. Follow [project setup](project-settings.md#set-up-the-fictional-connection). Keep the seed mappings and save **Ask** for Implementation Analyzer → Read repository contents in Storefront.
2. In **Simulate a read**, select Implementation Analyzer, Read repository and Portal. Choose **Check read access**, then **Review this run in Inbox**. Select Portal, check **Simulate a delayed response** and choose **Allow for this run**. Under **Operations → Simulated reads**, find the active read by run ID. It reserves a slot, has two available copies and awaits a result.
3. Return to Settings and start a separate simulation with Orders. Leave its Ask pending. In Operations choose **Pause dispatch** for Storefront and Analysis. Open Inbox and **Allow once** for Orders. It queues behind both pauses. Choose **Apply emergency hold** in Operations. The active read still has an unresolved outcome. In Settings, try **Test Storefront connection**. The hold blocks the check.
4. Restart the API. With Compose, use `./deploy/fixture.ps1 stop` followed by `./deploy/fixture.ps1 full`. Reload and sign in again if needed. Check all three controls and the two reads. Choose **Preview release · Storefront**. Confirm Orders will still wait, then **Resume dispatch · Storefront**. The Analysis pause and emergency hold remain.
5. On the active Portal row choose **Review grant in Inbox**, then **Revoke run grant**. Return to Operations. The simulator isolates the read before releasing its slot. Confirm zero available copies and no advancement. Choose **Return late result**. The outcome changes from unresolved to recorded. The read stays isolated.
6. Preview and clear the emergency hold. Orders still waits for Analysis. Preview the Analysis release and inspect the affected queue before resuming. The gateway rechecks eligibility. If the default 30-minute grant has elapsed, [review the timeout in Inbox](permissions.md#clocks-and-recovery). Otherwise check **Completed** and the Inbox audit for Orders.
7. End both simulations in Inbox and restore the original saved permissions. Clear any remaining rehearsal pauses individually.

If a preview becomes stale, review the new state and preview again. If a command response is lost, check the current holds and work before acting. **Return simulated result** and **Return late result** exercise local completion of a delayed read. Neither sends another read.

## Administration API

Use the [session protocol](local-session.md#http-and-live-updates) and [generated contract](../../contracts/v1.json). The controls endpoint is `/api/v1/administration/gateway/controls`.

- GET returns the current revision, control IDs, reserved slots, capacity and work. `?summary=true` omits the work rows. Each read reports its current blockers, slot, available copy count, outcome and advancement status.
- GET with `?preview=project%3Astorefront` previews release of the Storefront pause. Check the affected queued reads and their eligibility. Keep the revision and preview token together.
- POST with the matching Origin, `X-AgentForge` proof and a new UUID in `Idempotency-Key`. Send `action`, `target`, `expectedRevision` and `previewToken`. For `Pause` use a control ID and a null token. For `Resume` use the previewed control ID and token. For `Complete` use the unresolved intent ID and a null token. A stale revision returns 409 `controls_stale`. Repeating a committed key and payload returns the original receipt.
- To simulate a delayed result, add `"deferCompletion": true` to a [permission decision](permissions.md#administration-api) with choice `Once` or `Run`. Use `Revoke` through the same permissions endpoint to withdraw the grant. The controls endpoint reports status and identifiers without returning evidence.

## Reproduce

Use [the disposable suite](../fictional-run.md#reproduce-the-checks) for both profiles. To focus on this journey after the same locked builds and browser installation, follow the [Gateway instructions](gateway.md#reproduce) with `-ControlsOnly` in place of `-GatewayOnly`. The [acceptance test](../../tests/AgentForge.Tests/Recovery.Controls.cs) prepares the two runs for [Chromium](../../src/console/browser/controls.spec.ts). Run `dotnet test --no-build --filter Category=Database` for the [database checks](../../tests/AgentForge.Tests/DatabaseTests.Controls.cs).

The simulator establishes local isolation and late-result handling. S5 must repeat the in-flight test with real native ownership. External write reconciliation and sandbox shutdown remain outside this fixture.
