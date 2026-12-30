# M1 · First run, Analyzer trial and authorized reads

[Development backlog](README.md) · [Next — Discovery and evidence](discovery.md)

## S1 · Recoverable run

**Goal** — An operator who closes the browser or loses a worker can find out what happened and finish the same fictional run. Deliver [the first item](../architecture/decisions/0126-read-only-pilot.md#first-development-item) as one end-to-end change. The steps below share one acceptance test.

### S1.1 · Start, inspect and resume a fictional run once

**Needs** — Fresh checkout and supervised implementation authority. No provider account, paid service or previous database.

**Build in this order**

1. Make a repeatable fictional installation. Pin .NET 10, C# 14, central package versions, locks, Node, npm dependencies and images. Use the [four projects and console](../architecture/decisions/0127-solution-structure.md#repository-layout). Offer full Compose and hybrid debugging against the same migrations and fixtures. Display profile and installation identity. Reject a second worker profile on that installation and any reset against a live store. Run preflight and explicit migrations through the [host-only management mode](../architecture/decisions/0145-pilot-delivery.md#384--host-management-commands) of `AgentForge.Api`. Select it before starting the web host.
2. Give Runs ownership of the business run, command disposition and wait revision in PostgreSQL. Use EF Core and Npgsql with one application context, one explicit migration owner and separate Temporal databases and credentials. Persist the unique command, receipt and outbox intent together. Fail before serving incompatible schemas. Keep network calls outside transactions.
3. Expose start, receipt lookup, run details and resume through [versioned Minimal APIs](../architecture/decisions/0129-operator-api.md). Scope a key to installation, actor and operation. Use a fixed fictional actor only in this fixture. Bind the payload fingerprint and expected wait revision. Return HTTP 202 with operation ID and status link after commit. Return safe Problem Details with a correlation ID and recovery action on conflict.
4. Use Temporal's .NET SDK, one stable workflow ID per business run and deduplicated messages. Let the Orchestrator decide when to wait and complete. Keep I/O in activities. Commit progression under a stable operation ID and return the recorded decision on replay. Apply [explicit retries and outbox boundaries](../architecture/decisions/0141-activity-retries.md). Reconcile accepted commands to applied, rejected or superseded even after transport acknowledgement or history expiry.
5. Generate OpenAPI and a typed client. Give the loopback-only React console a start control, durable status link, wait revision, resume action and outcome history. Trace API, outbox, Temporal and worker events through OpenTelemetry and structured logs without payloads. Add local checks and GitHub Actions for locked builds, formatting, analyzers, strict TypeScript, lint, architecture boundaries and the test below.

**Acceptance script** — Use real PostgreSQL and disposable Temporal. Drive the API and repeat the visible journey in a browser.

| Step | Action or injected fault | Required observation |
| --- | --- | --- |
| 1 | Start twice concurrently with the same key and body. Drop the response after commit. | One receipt and one run. Reopening by receipt works. Same key with a changed body conflicts. |
| 2 | Stop delivery after sending, then before the handler records its decision. Recover each case separately. | Duplicate sends converge on one wait. Transport success alone cannot mark the request applied. |
| 3 | Kill the worker process while waiting. Restart and reload. Send an obsolete wait revision. | Same run and wait. The stale command cannot advance it. |
| 4 | Resume with the current revision. Lose the acknowledgement. Redeliver after closure and query after engine history expiry. | One completion, original dispositions for both keys and no second workflow. A changed resume body conflicts. |
| 5 | Replay history, run the migration against empty and populated stores, register an activity without a retry policy and repeat in both profiles. | Same decisions. The check rejects any activity without an explicit retry policy. No accidental double worker set, schema writes by workers or domain dependency on hosts, Temporal or provider SDKs. |
| 6 | Stop the API and worker. Run preflight with a missing mount, then run an authorized migration against a reachable database twice. | Report the missing mount without starting a listener. Apply the migration once. The service identity cannot migrate or invoke host administration. |

**Handoff** — Keep the request examples, failure traces, clean startup and reset instructions, cold startup time, suite duration and measured development effort. Use those measurements for the first estimates of the remaining slices. See [A01 and A35](../architecture/decisions/0134-architecture-audit-resolutions.md#353--durable-execution-and-module-ownership).

**Defer** — Real evidence, sign-in, permissions, generic workflow editing, connectors, model calls and sandboxes. S1 exposes fictional state only. S2 replaces the fixture identity before adding operational controls.

## Trial · Test the Analyzer assumption

**Goal** — Get an operator decision on model judgment before investing in discovery. Start immediately after S1. Follow [decision 381](../architecture/decisions/0144-first-milestone-scope.md#381--analyzer-trial-after-s1).

### T.1 · Prepare a disposable trial with an explicit cost bound

See the [offline rehearsal and cost fixture](../analyzer-trial.md).

**Needs** — S1.1.

- Draft one prompt and result schema outside product code. Write 8–12 fictional examples with expected decisions, evidence and disqualifying errors. Include the export choice, refund scope, missing prerequisite, already completed work and at least two injection attempts. Keep S8 holdouts separate.
- Prepare a script for three repetitions per case with one model. Record the exact version, effort, billing route, rates, quota, estimated cost and upper bound. Apply [entitlement rules](../architecture/decisions/0085-model-entitlements.md) even for a subscription.
- **Accept** when a dry run produces 24–36 labeled assignments, detects malformed answers and disagreements, and refuses a live call with missing approval, unknown entitlement or insufficient remaining cap. No project data or credentials in the examples.
- **Defer** payment, live results, production integration and qualification.

### T.2 · Run the supervised trial and record the decision

**Needs** — T.1 and separate operator approval of the connection, billing policy and spending cap.

- Run each case three times. Preserve the inputs, verdicts, invalid outputs, disagreements, tokens, time and cost per attempt. Stop before exceeding the approved cap. Report missing results.
- **Accept** a decision record only after the operator reads every result. Sound judgment and structure allow **Continue**. For prompt or schema defects, version the change and repeat within the cap. Persistent unsafe ready decisions after revision mean **Stop** and reconsider the Analyzer’s role. An incomplete trial leaves S3 on hold.
- **Defer** delivery eligibility to S8. Even a successful trial gives no benchmark credit.

## S2 · Authorized read

**Goal** — A signed-in operator can configure two projects on one simulated connection, run a permitted read, inspect an actionable denial and recover an expired request. Use [the Gateway rules](../architecture/decisions/0134-architecture-audit-resolutions.md#354--authority-and-intervention) and [project boundaries](../architecture/decisions/0136-project-scoped-access.md).

### S2.1 · Establish the local operator session

**Needs** — S1.1. Start the trial first. This slice can proceed while its decision is pending.

- Extend the S1.1 CLI with a sign-in command. It issues a single-use code and only the operator's host account can run it. Exchange the code for a script-inaccessible, same-site session cookie. Store hashes only. Apply [session defaults](../architecture/decisions/0140-console-session.md) of five minutes for the code and 12 hours for the session. End the session on sign-out. Provide one operation that ends every session, which S8.2 uses on restore. Create the authenticated SignalR endpoint now. S2.6 adds its events.
- **Accept** when the console, API and SignalR reject expired or missing sessions. Reject reused codes, foreign hosts and origins, forged changes and unauthorized WebSocket origins. Exercise loopback, SSH forwarding and container access through resolvable host addresses. A bare liveness probe may reveal only up/down. Check URLs, logs and history for secrets.
- **Defer** remote browser and multi-user access. The [account recovery](../architecture/decisions/0119-host-access.md#268--operator-account-recovery) procedure follows in M5.

### S2.2 · Configure projects and identities through direct controls

**Needs** — S2.1.

- Seed fictional Storefront and Finance projects on one connection. Map Portal and Orders to Storefront, Ledger to Finance and a shared Common repository to both. Expose a resumable setup checklist, scoped connection test, project mappings, filters and per-agent read settings in Settings and the Administration API. Load versioned agent definitions from files. Show effective settings and their revisions. Before saving a mapping, show which agents it affects.
- Resolve each connection through a credential abstraction backed by a [protected local store](../architecture/decisions/0119-host-access.md#266--credential-storage). Enter a fictional secret through a protected form. Keep only its reference in settings.
- **Accept** when a scoped operator test works without granting an agent access. Register deterministic background readers separately by project, run and attempt. A new agent starts denied. Reject stale edits and mismatched projects. Restore the same settings after restart with inference offline. The secret never appears in API responses, logs, exports or workflow history.
- **Defer** live credentials, agent drafts and activation to the relevant qualification or F4 work.

### S2.3 · Authorize and audit a simulated read

**Needs** — S2.2.

- Route native and MCP requests through one ASP.NET Core authorization policy boundary. Resolve project, subject, attempt and current mapping from trusted records. Implement Allow, Ask and Deny per action. Keep secrets in the connector. Write a durable decision audit linked to redacted OpenTelemetry traces.
- **Accept** when a permitted lookup returns evidence and an explicit denial, unknown action or forged project makes zero adapter calls. A Storefront Allow reaching Ledger becomes Ask. A Deny stays Deny. Cover search, cached data and graph neighbors with fixtures, then repeat with S4. The shared Common repository follows each project's own settings. Verify no foreign content leaks.
- **Defer** real MCP tools and write actions. Register read capabilities only.

### S2.4 · Decide an Ask once and resume the correct operation

**Needs** — S2.3.

- Group [requests](../architecture/decisions/0072-batched-permission-requests.md) by agent, ticket and run in Inbox. Show reason, both projects where relevant, resource, action, revision and duration. Allow selection, denial, Allow once and run-scoped reads. Limit persistent grants to eligible in-project actions. For a request into another project, omit Always allow and limit a run-scoped read to the named resources. Wait durably without a slot.
- **Accept** when two dispatchers racing for one grant claim only one immutable intent. Redelivery returns its disposition. Approve part of a batch and leave the rest pending. Race an approval against its expiry and record one outcome. Change the target, revoke, end the run or pass the 30-minute default once-grant lifetime and refuse reuse. Expire pending requests at 72 elapsed hours by default. Approve and resume creates fresh authority. Recheck on retries and reconcile uncertain outcomes first.
- **Defer** requirement answers to S6. A permission decision settles no requirement.

### S2.5 · Revoke access and control dispatch during an outage

**Needs** — S2.4.

- Provide persisted installation, project and workflow dispatch pauses plus a separate emergency hold. Show active work and affected queues. Stop new assignments on pause. Block all new external operations including reads on emergency hold. Preserve local supervision and unresolved in-flight outcomes.
- **Accept** when a revocation during a read blocks further use and advancement, including derived copies. Stop or isolate affected work before freeing its slot. Restart with overlapping holds, clear one and verify the other still holds. Preview the queue and recheck eligibility on resume. No automatic retry of denied operations.
- **Defer** external write reconciliation and sandbox shutdown. Repeat the in-flight test with real native ownership in S5.

### S2.6 · Recover authorized views without repeating commands

**Needs** — S2.5.

- Show activity, decisions, blockers and audit through Home, Inbox and Operations. Use SignalR invalidations, authoritative HTTP snapshots, TanStack Query and polling fallback. Add a [health view](../architecture/decisions/0117-console-recovery.md#254--health-and-recovery) for the API, Temporal, workers, outbox and connections, with affected work and recovery steps. Filter on the server and paginate stably per [the API contract](../architecture/decisions/0129-operator-api.md#327--lists-and-timestamps).
- **Accept** when losing SignalR preserves HTTP refresh, losing both masks restricted data and a restored tab reauthorizes before displaying it. Purge denied caches. Preserve safe edits, handle stale submissions and reconnect by receipt. Test keyboard focus, labels, inert evidence and pagination during insertions. Stop a worker and show that this differs from a lost browser connection. Monitoring makes zero model calls.
- **Defer** interactive chat, comparison views and the [console features placed later](milestones.md#accepted-behavior-without-an-m1-item). The signed-in operator can complete the whole S2 journey with models disabled.
