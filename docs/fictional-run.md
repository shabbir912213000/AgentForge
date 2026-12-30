# S1.1 through S2.6 · Recoverable fictional run

[Backlog and acceptance script](backlog/foundation.md#s11--start-inspect-and-resume-a-fictional-run-once) · [Execution decisions](architecture/decisions/0134-architecture-audit-resolutions.md#353--durable-execution-and-module-ownership) · [Retry policy](architecture/decisions/0141-activity-retries.md) · [Host CLI](architecture/decisions/0145-pilot-delivery.md#384--host-management-commands)

This local fixture accepts a label and a wait revision. One [signed-in host operator](s2/local-session.md) can start and resume fictional runs. Keep it on an isolated development machine and use fictional data only. It has no provider access.

Use [Settings](s2/project-settings.md) to configure Storefront and Finance, check the shared fictional connection and preview reader access with inference offline. The API uses a separate protected connector key. Keep the generated `.local/connector.env` and `.local/fixture.env` private and paired with this installation.

Use [Simulate a read](s2/gateway.md) in Settings to exercise the Access Gateway against the saved settings. The operator can inspect a decision and correlate it with a redacted trace.

Use [Inbox](s2/permissions.md) to decide individual Ask requests, inspect a timeout and authorize a fresh attempt. Permission waits and the access audit survive a fictional run reset.

Use [Operations](s2/controls.md) to pause dispatch, apply an emergency hold and preview a queue before resuming. Revoke an active simulated read in Inbox and check how Operations handles its late result.

Use [Home and Operations](s2/views.md) to reopen a run by receipt, review service health and search the audit history. Follow the recovery drill to distinguish a stopped worker from a lost browser connection.

## Start from a checkout

Use PowerShell 7.4 or newer from the repository root, .NET SDK 10.0.402, Node 24.14.0 with npm and Docker Compose v2 with Linux containers. Allow loopback ports 5080, 55432 and 57233. Use one checkout at a time. The fixture has a dedicated Compose project and persistent PostgreSQL volume. Run the first S2 migration as the intended operator. It enrolls that OS account.

```powershell
dotnet restore --locked-mode
dotnet build --no-restore
npm --prefix src/console ci
npm --prefix src/console run build
./deploy/fixture.ps1 infra
pwsh -File deploy/fixture.ps1 preflight
pwsh -File deploy/fixture.ps1 migrate
./deploy/fixture.ps1 build
./deploy/fixture.ps1 full
pwsh -File deploy/fixture.ps1 sign-in
```

Open [the console](http://127.0.0.1:5080/) and paste the single-use code into **Sign-in code**. Check the installation ID and profile. Choose **Start run** and bookmark the status link. At **Waiting**, the run is at revision 1. Stop and restart the worker, reload the link, then choose **Resume run**. Both receipts remain readable. The completed run is at revision 2. Choose **Sign out** to end the browser session.

```powershell
docker compose --env-file .local/fixture.env -f deploy/compose/compose.yaml --profile full kill worker
docker compose --env-file .local/fixture.env -f deploy/compose/compose.yaml --profile full start worker
```

For hybrid debugging, stop the two application containers with `./deploy/fixture.ps1 stop`. Run each of these commands in its own terminal. Open [the same console](http://127.0.0.1:5080/). Vite rebuilds the private assets on save. Reload the browser to see changes. Both profiles serve assets through the authenticated API.

```powershell
pwsh -File deploy/fixture.ps1 api
pwsh -File deploy/fixture.ps1 worker
npm --prefix src/console run dev
```

### Storage and recovery

- The first infrastructure start or image build generates an installation ID, independent random service, database owner and Temporal passwords, and a connector key in `.local/fixture.env`. Keep this file private, outside version control and paired with its data volume. Both hybrid application launchers read the derived `.local/service.env` containing the installation ID and service password. The hybrid API also reads `.local/connector.env` for the connector key. Rerun `infra` when upgrading an earlier checkout. Use a trusted single-user host for debugging. Processes running under the same operating system account share filesystem access. Only the full application containers isolate the host credential file from service processes. The engine owns separate default and visibility databases. The host CLI uses owner access for migrations, maintenance and session administration. The service role can exchange and validate sessions and end one session. It cannot issue codes or inspect the private tables.
- The API and worker check the fictional marker, installation and migration history before starting. Migration and reset take exclusive database locks against both services. If preflight reports a missing mount, check the checkout and `.local` directory. For a version mismatch, stop services, rebuild and run the explicit migration. For a worker lock error stop the other worker first. A lost database session ends the worker. Start it again after database recovery.
- Use Ctrl+C for hybrid processes. `./deploy/fixture.ps1 down` removes the fixture containers and retains the volume. For an intentional **destructive reset** stop both applications, leave infrastructure up and run `pwsh -File deploy/fixture.ps1 reset` only on disposable data. It checks the marker again inside the reset transaction, refuses queued or waiting runs and foreign commands, then erases **all** business runs and receipts for the matching fictional installation. Old browser links become invalid. It does not purge Temporal histories. Complete pending workflows first. Use a fresh browser context after reset.
- With a running API, refresh the contract and client using `pwsh -File tests/update-contract.ps1`. The command signs in and ends its own session. The [API contract](../contracts/v1.json) drives the typed client.

## Receipt protocol

Use JSON with the headers below and the [session cookies and request token](s2/local-session.md#http-and-live-updates). The examples omit cookies and show a placeholder for the token. Give each new intent a unique key. After a timeout retry with the **same** key and body.

```http
POST /api/v1/runs HTTP/1.1
Host: 127.0.0.1:5080
Content-Type: application/json
Origin: http://127.0.0.1:5080
X-AgentForge: <request-token>
Idempotency-Key: sample-start-1

{"label":"Fictional run"}
```

HTTP 202 returns an operation ID, run ID and receipt URL in both `statusUrl` and `Location`. Read `GET /api/v1/receipts/{operationId}` and `GET /api/v1/runs/{runId}`. Substitute the returned run ID below when the snapshot says Waiting. Use the displayed revision.

```http
POST /api/v1/runs/{runId}/resume HTTP/1.1
Host: 127.0.0.1:5080
Content-Type: application/json
Origin: http://127.0.0.1:5080
X-AgentForge: <request-token>
Idempotency-Key: sample-resume-1

{"expectedRevision":1}
```

A changed payload under an accepted key returns 409 `key_conflict`. An obsolete revision under a new key returns 409 `stale_revision`. A competing resume can return 409 `resume_pending`. Refresh the run before trying another action. Problem Details includes a correlation ID and recovery instruction. The browser keeps the command key until the submission returns its receipt or the operator explicitly [replaces an unconfirmed start after review](s2/views.md#recover-a-missing-start-response).

## What survives a crash

1. The API serializes each installation, actor, action and key in PostgreSQL. The run and pending command commit together. The command doubles as the dispatch record. No transport call runs inside that transaction.
2. The worker starts a Temporal workflow using the run ID. Before the first start RPC the worker records that dispatch has begun. A retry looks up that ID and never starts another execution. If delivery is uncertain and Temporal has no record, the worker rejects the command. This deliberately fails closed even if a crash happened just before the first send. An operator can inspect the failed receipt and issue a new start. A resume signal carries the operation ID. Pending commands are checked again after three seconds even when Temporal acknowledged delivery.
3. A repeatable activity locks the run, commits the module's decision and returns it. Temporal allows up to three attempts for this database operation. A replay reads the original decision. Waiting consumes no activity slot. The workflow deduplicates signals and ends after completion.
4. If a pending command's known execution is closed or missing, the worker rechecks the decision under the run lock. A prior decision wins. An unresolved command is rejected and the run fails. An obsolete command is superseded. The console polls PostgreSQL through the API. It never reconstructs state from Temporal history.

Use the operation ID to correlate API acceptance, outbox delivery, Temporal dispatch and worker activity spans. A local OpenTelemetry processor writes selected span fields to structured logs. Correlate `api.accepted`, `outbox.deliver`, `temporal.dispatch` and `worker.apply` by run and operation ID. No remote collector is configured. Inspect them with `docker logs agentforge-fictional-worker-1`.

## Reproduce the checks

Start with the development stack down and the three loopback ports free. Run the following after the locked restores and builds above. The [verification script](../tests/verify.ps1) builds a separate image, creates a randomly named Compose project with PostgreSQL on temporary storage, and cleans up that project on exit. It measures first startup including migrations, checks the offline CLI and container access, then exercises the same installation in hybrid and full Compose mode. It does not reset the development store. The database test uses an additional disposable Testcontainers instance to exercise migration, session and reset guards. Run the [SSH check](s2/local-session.md#ssh-forwarding) separately.

```powershell
dotnet format --no-restore --verify-no-changes
npm --prefix src/console run lint
Push-Location src/console
npx playwright install chromium --only-shell
Pop-Location
pwsh -File tests/verify.ps1
```

To measure the persistent development installation separately, use `./deploy/fixture.ps1 down` followed by `pwsh -File tests/startup.ps1`. This includes container recreation, health checks, preflight, migration, API readiness and a complete run. It leaves the stack running. Image downloads, compilation and Docker Desktop startup are outside the measurement.
