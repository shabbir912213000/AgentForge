# S2.6 · Recover authorized views without repeating commands

[Fixture startup](../fictional-run.md#start-from-a-checkout) · [Acceptance criteria](../backlog/foundation.md#s26--recover-authorized-views-without-repeating-commands) · [Console recovery](../architecture/decisions/0117-console-recovery.md) · [Operator API](../architecture/decisions/0129-operator-api.md#327--lists-and-timestamps)

Use **Home** to find recent activity and reopen a run by receipt. Review pending decisions and their history in [Inbox](permissions.md). In **Operations**, inspect health, audit history and [dispatch controls](controls.md). These views work with models disabled.

## Rehearse recovery

1. Start the fictional fixture and [sign in](local-session.md). Stop just the worker using the [fixture instructions](../fictional-run.md#start-from-a-checkout). Leave the API, PostgreSQL and Temporal running.
2. Start one fictional run. Save its receipt link. After the next health sample, expect **Worker** to show **Unavailable** and **Outbox** to show **Delayed**. The API still answers authorized requests. The pending receipt belongs to the original command.
3. Restart the worker. Open the same receipt link and wait for the run to reach **Waiting**. Resume it once and verify both receipts at revision 2.
4. In one tab, begin a safe edit in Settings. In a second tab, change a [project setting](project-settings.md). Review the first tab's draft against the updated revision before saving. If a submission is stale, refresh and review the change again.
5. Interrupt just the live connection. HTTP polling should continue. On a full disconnect or a restored tab, restricted content stays hidden while the console rechecks access. After sign-out, sign in again to inspect a receipt. An interruption never authorizes replaying an approval or another command.

## Recover a missing Start response

If the browser loses the Start response, check **Recent activity** on Home and open the run receipt. Reconnecting and reading a receipt only refresh status. The browser keeps the saved request because a receipt could belong to another start.

- Choose **Retry start** to send the same request with its original key. If the server already accepted it, the same receipt opens.
- After reviewing the outcome, choose **Start another run** on the completed run to return Home. Choose **Start new run** to replace the saved request and send a separate start with a fresh key. The earlier receipt stays available in the audit history.

## Snapshots and notifications

Use the [session protocol](local-session.md#http-and-live-updates) for every request. The WebSocket hub at `/api/v1/updates` sends `Invalidate` with a single argument such as `{"revision":42}`. The API checks committed changes every two seconds. Several changes can produce one notification. A revision conveys no command result or access grant. Refresh authorized HTTP snapshots on a notification, a gap, reconnection or tab restoration. Poll while SignalR is unavailable.

Send `GET /api/v1/operations/activity?project=storefront&source=Gateway&limit=10` for a first page. The endpoint scopes results to the signed-in operator on this installation. Activity includes decision metadata and identifiers. It excludes labels, submitted bodies, fingerprints, credentials and evidence content.

| Optional query fields | Meaning |
| --- | --- |
| `project` | Project ID of the assignment or scoped action. Omit to include installation-wide controls and fictional runs. |
| `source` | `Run`, `Gateway`, `Permission`, `Dispatch`, `Settings` or `Control`. |
| `from`, `until` | Inclusive start and exclusive end. Supply timestamps with offsets, for example `2026-01-01T00:00:00Z`. Returned timestamps use UTC. |
| `limit`, `cursor` | Defaults to 50 rows. Request 1–200. Pass `nextCursor` unchanged with the same filters to continue. A null cursor ends the list. |

The server sorts newest first and breaks ties by ID, source and action. A newly inserted row above the cursor leaves the continuation stable. The unfiltered feed stays live until you page back. Applying filters or paging back fixes the end of the range so that newer entries do not move your place. Apply the filters again for newer activity or choose **Reset** to return to the live feed. For `Run` rows, read `GET /api/v1/receipts/{receiptId}` and [inspect the run](../fictional-run.md#receipt-protocol). Other sources use their own identifiers and resource histories. The [OpenAPI contract](../../contracts/v1.json) describes both snapshot responses.

## Health checks

`GET /api/v1/operations/health` reads the latest sample. The API samples every five seconds independently of browser refreshes. Check its timestamp, each component's last success, affected work and suggested recovery. Most last-success times cover this API process. The connection check history comes from the installation audit.

| Signal | Interpretation |
| --- | --- |
| API and Storage | A browser connection failure can prevent a fresh sample from reaching the console. Missing storage information leaves worker and queue state unknown. |
| Temporal | The local workflow service answered its health probe. |
| Worker | The process holds the installation's PostgreSQL lease. Ownership alone cannot establish progress or authorize replacement. |
| Outbox | Pending run commands are delayed when Temporal or the worker is unavailable, or the oldest command has waited at least five minutes. Check original receipts before acting. |
| Connection | The API checks the local credential and each project's saved check against the current credential. Use Settings to run scoped checks. The sampler never contacts a provider. |
| Models | Disabled in this fixture. Monitoring makes zero inference calls. |

## Reproduce

Use the [disposable suite](../fictional-run.md#reproduce-the-checks) for both profiles. For a focused check, follow the [Gateway setup](gateway.md#reproduce) with `-ViewsOnly` in place of `-GatewayOnly`. The [acceptance test](../../tests/AgentForge.Tests/Recovery.Views.cs) verifies signed-in HTTP and SignalR, prepares the browser with the worker stopped, then restarts the worker and checks receipt recovery. The [database test](../../tests/AgentForge.Tests/OperationsDatabase.cs) covers concurrent insertion, tied keys, actor isolation and worker lease loss. These checks use only fictional data and local services.
