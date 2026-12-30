# S2.3 · Simulate a read

[Fixture startup](../fictional-run.md#start-from-a-checkout) · [Project settings](project-settings.md) · [Acceptance criteria](../backlog/foundation.md#s23--authorize-and-audit-a-simulated-read) · [Project boundaries](../architecture/decisions/0136-project-scoped-access.md)

The signed-in operator can test saved permissions against fictional data. No provider, MCP server, worker or model participates. The simulation has no write capabilities. An Ask records a pending request in [Inbox](permissions.md) and waits for an operator decision.

Check [Operations](controls.md) for dispatch pauses or an emergency hold before starting. A matching pause prevents a new simulation. An emergency hold also blocks new reads in a running simulation.

## Operator walkthrough

1. Follow [setup](project-settings.md#set-up-the-fictional-connection). For an upgrade stop the applications, rebuild, run `infra` and `migrate`, then restart. Save a fictional credential, test Storefront and keep the seed mappings.
2. In **Settings → Storefront**, under **Simulate a read**, choose **Implementation Analyzer**, **Read repository** and **Portal**. Choose **Check read access**. The initial Deny makes zero adapter calls. A connection test never grants this reader access.
3. Set **Implementation Analyzer → Read repository contents** to **Allow**. Preview and save. With unsaved edits, save or discard the draft to restore the simulation controls.
4. Repeat the Portal check. Expect **Allow**, one Native call and fictional evidence at `main-v1`. The sample markup appears as plain text. Expand **Audit reference** to find the decision and trace IDs.
5. Select **Ledger**. Expect **Ask**, zero calls and no evidence. Repeat with **Search repository**, **Read cached evidence** and **Follow catalog neighbor**. Change the reader to **Repository scanning** with its original Deny and repeat. Deny still wins.
6. With the Analyzer selected, check **Common** from Storefront, then switch to Finance and repeat with Common. Expect Allow in Storefront and Deny in Finance. Set an in-project read to Ask and check it again. The saved project permission applies independently.
7. To restore the seed policy, preview and save Deny for every modified action in its project. The normal run reset preserves settings and access audit. Use a disposable installation for a clean database.

## API and audit

Use the [session protocol](local-session.md#http-and-live-updates) and [generated contract](../../contracts/v1.json). Under `/api/v1/administration/gateway`, send the matching Origin and `X-AgentForge` token on both POSTs.

1. POST `/simulations` with a new UUID in `Idempotency-Key` and a body containing the current [project scope](project-settings.md#administration-api) and `readerId`, such as `analyzer`. The server validates the saved definition and creates one immutable, session-bound run and attempt. Repeating the same key and body in this session retrieves the assignment. A changed body returns 409 `key_conflict`.
2. POST `/reads` with the following body. Copy the IDs from the returned attempt. The project and reader are assertions checked against that record. Each POST performs one fresh evaluation. A failed request never triggers a fallback route.

```json
{
  "runId": "<run UUID>",
  "attemptId": "<attempt UUID>",
  "projectId": "storefront",
  "readerId": "analyzer",
  "operation": "RepositorySearch",
  "resourceId": "r1"
}
```

| Operation | Resource ID | Action | Simulated source |
| --- | --- | --- | --- |
| Repository | r1–r4 | ReadRepository | Native lookup |
| RepositorySearch | r1–r4 | ReadRepository | MCP search |
| CachedRepository | r1–r4 | ReadRepository | Cached revision |
| GraphNeighbor | r1–r4 | ReadRepository | Neighbor of the connection catalog |
| Ticket | STORE or FIN | ReadTickets | Native lookup |
| TicketSearch | STORE or FIN | ReadTickets | MCP search |

The native simulator supports lookups. Searches use a fixed MCP mapping for this missing capability. Each search returns only the authorized hit from a mixed fixture, without totals or unrelated snippets. Tracker scopes have one sample ticket each. Repository IDs identify Portal, Orders, Ledger and Common in that order. The target follows the run project's current mapping.

HTTP 200 reports the evaluated decision. Only Allow returns evidence. The named ASP.NET Core policy checks the subject, project, action, mapping, definition, settings revision and expiry before credential resolution or adapter dispatch. The simulation expires at session expiry or after ten minutes, whichever comes first. A settings change in either project invalidates existing assignments. Reload Settings for `settings_stale` or `stale_assignment`. Start a fresh simulation for `expired_assignment`. For `evidence_unavailable`, check the protected connector key and the fictional credential. An unregistered action, forged project or unrecognized assignment cannot dispatch.

GET `/decisions/{id}` retrieves a saved decision after restart without replaying the read or returning evidence. PostgreSQL keeps the audit and simulated call record in the same transaction as the local lookup. The audit links the operator, assignment, connection reference, action, resource, revision, route, reason and outcome to a trace ID. The API shows a restricted projection. Search local diagnostics for the decision ID in `gateway.read`. Logs exclude the payload, resource and credential. This short transaction holds the shared settings row stable. External I/O and real provider retries need separate dispatch and revocation checks.

## Reproduce

Use [the disposable suite](../fictional-run.md#reproduce-the-checks) for database privileges, domain checks, both profiles and Chromium. For a focused run after the same locked builds and browser installation, stop the development stack first and run from the repository root.

```powershell
$env:AF_DISPOSABLE = [Guid]::NewGuid().ToString('N')
try {
    pwsh -File deploy/fixture.ps1 build
    pwsh -File tests/startup.ps1
    pwsh -File deploy/fixture.ps1 stop
    pwsh -File tests/accept.ps1 hybrid -GatewayOnly
    pwsh -File tests/accept.ps1 compose -GatewayOnly
} finally {
    pwsh -File deploy/fixture.ps1 down
    $env:AF_DISPOSABLE = $null
}
```

The [acceptance test](../../tests/AgentForge.Tests/Recovery.Gateway.cs) runs the [browser check](../../src/console/browser/gateway.spec.ts) with a known saved policy. It validates simulated call records and redacted traces independently, restarts the API and restores the original mappings and grants. Repeat the isolation checks against actual evidence storage in S4. The fixture establishes no live provider qualification.
