# S2.2 · Project and reader settings

[Local fixture](../fictional-run.md) · [Operator session](local-session.md) · [Acceptance criteria](../backlog/foundation.md#s22--configure-projects-and-identities-through-direct-controls) · [Project boundaries](../architecture/decisions/0136-project-scoped-access.md)

## Set up the fictional connection

Follow [fixture startup](../fictional-run.md#start-from-a-checkout). For an existing installation stop the applications, update the builds and run `infra`, `migrate` and `build` before restarting. Use a private browser profile with password saving disabled. The console works with inference and the worker offline.

1. Sign in and open **Settings**. Select **Storefront**. The checklist records saved work. Use the project links to switch projects. A reload or navigation drops unsaved edits.
2. Enter a throwaway string beginning with `fictional-` and 8 to 96 ASCII letters or digits in **Fictional secret**. Choose **Save shared credential**. This replaces the credential for both projects and clears both connection checks. A real credential must never be entered here.
3. Choose **Test Storefront connection**. The operator checks only the configured tracker scope. The local adapter resolves the protected value and verifies that scope. The Finance check stays pending. No reader receives a grant.
4. Review the targets, Issue Finder filter and each reader's permissions. Choose **Preview settings**. The preview shows matches among three illustrative tickets and readers affected by changes in repository access. Changing the draft clears the preview. Choose **Save Storefront settings** to apply the exact reviewed values. All permissions may remain Deny.
5. Select **Finance**. Test its connection separately, inspect Common and review the settings. Restart the API and reload. The latest saved settings, revision and checklist return. After a stale submission reload and review the current revision before editing again.

| Project | Tracker scope | Initial mappings |
| --- | --- | --- |
| Storefront | STORE | Portal, Orders, Common |
| Finance | FIN | Ledger, Common |

Both projects share connection `fictional`. Catalog identity uses connection and stable repository ID. Common has its own mapping and target in each project. Choosing **Unmapped** removes that mapping when saved. Targets in this fixture are `main` and `dev`. The preview uses samples only. No search, discovery, schedule, provider operation or inference runs.

## Administration API

Use the [authenticated session and antiforgery protocol](local-session.md#http-and-live-updates) and the [generated contract](../../contracts/v1.json). The prefix is `/api/v1/administration/settings`. Substitute `storefront` or `finance` for `{project}`. Send JSON and a matching Origin and `X-AgentForge` token with each POST or PUT. Committing requests also require a unique UUID in `Idempotency-Key`.

| Method and suffix | Request | Successful result |
| --- | --- | --- |
| GET at the prefix | None | Both projects with saved settings, agent versions, checklist, catalog and opaque credential reference |
| PUT `/{project}/credential` | Scope and fictional secret in a protected request body | Shared credential replaced |
| POST `/{project}/check` | Scope | Scoped check recorded for this credential |
| POST `/{project}/preview` | Scope, mappings, filter and a complete list of reads | Preview token, affected repository readers and sample count |
| PUT `/{project}` | Identical change and preview token | Project mappings, filter and grants saved together |

Use the following shape for the scope. Copy the current revision from GET.

```json
{
  "projectId": "storefront",
  "trackerScope": "STORE",
  "connectionId": "fictional",
  "expectedRevision": "<revision>"
}
```

Each committed change returns HTTP 200 with its resulting revision. A lost response can be recovered by repeating the request with the same key and body. A changed body under that key returns 409 `key_conflict`. The console reloads from the authoritative snapshot after a confirmed change. If delivery is uncertain, reload and inspect the saved state before resubmitting.

The shared connection row serializes changes in PostgreSQL. Its revision and the file definitions digest guard the whole snapshot. An edit in either project can make another draft stale. A stale revision returns 409 `settings_stale`, a mismatched scope returns 403 `scope_mismatch`, and a changed or missing preview returns 409 `preview_required`. A missing or unreadable credential returns 409 `connection_unavailable`. Unknown settings and duplicate or incomplete grants return 400. The setup export is the GET snapshot. Keep browser traces, request bodies and sensitive headers out of diagnostics.

## Identities and storage

[File definitions](../../src/AgentForge.Api/Definitions) load at API startup. Rebuild both profiles after changing them. Each definition has a stable ID, version, display name, kind and supported read actions. A new definition or a changed definition digest defaults to Deny. Read includes listing and searching that resource type. Ask and Allow are saved policy choices. S2.3 adds enforcement at simulated read time.

The [background registry](../../src/AgentForge.Infrastructure/Persistence/BackgroundReaders.cs) binds catalog refresh, repository scanning and monitoring independently to one project, reader version, run and attempt. A trusted dispatcher can register another attempt for the same assignment. It cannot rebind an existing run or attempt. Registration never invokes a reader. The public API accepts no reader identity for an operator check.

The API uses a dedicated random host key. The launcher provisions it in the protected host fixture file and derives an API-only `connector.env` for hybrid use. Compose supplies the key only to the API container. Keep these files and access to the engine private. Host administrators and processes running as the same OS user remain trusted. The local connector stores an authenticated encrypted value in a separate PostgreSQL schema. Settings hold only a reference. The command audit holds a keyed fingerprint, identity, scope, revision and time. No credential enters the worker or Temporal history. A missing or wrong host key requires restoring the matching protected file or replacing the fictional credential and retesting both projects. The run reset leaves project settings in place.

**Shared credential** records that a reference was saved. **Project connection test** shows **Done** only for a successful check of that reference while the local connector can still open it. Reading Settings verifies local storage without calling a provider. If the API restarts with a different key, both tests show **Pending** on reload or after a failed test. Restoring the original key recovers the previous project checks for the same credential. Replacing the credential requires fresh checks.

## Verification

Run [the disposable suite](../fictional-run.md#reproduce-the-checks). The acceptance fixture exercises both profiles, restarts the API, races two edits and checks the response, logs and workflow history for canaries. The [browser test](../../src/console/browser/settings.spec.ts) uses two tabs to exercise stale saves and simulates a failed test in an open tab. The [database test](../../tests/AgentForge.Tests/DatabaseTests.Settings.cs) checks identity conflicts, encrypted storage and checklist recovery after switching back to the original key.

For a focused check after the normal locked builds, use a fresh disposable fixture with the development stack stopped. The command changes only the disposable projects.

```powershell
$env:AF_DISPOSABLE = [Guid]::NewGuid().ToString('N')
try {
    pwsh -File deploy/fixture.ps1 build
    pwsh -File tests/startup.ps1
    pwsh -File deploy/fixture.ps1 stop
    pwsh -File tests/accept.ps1 hybrid -SettingsOnly
    pwsh -File tests/accept.ps1 compose -SettingsOnly
} finally {
    pwsh -File deploy/fixture.ps1 down
    $env:AF_DISPOSABLE = $null
}
```
