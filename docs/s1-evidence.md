# S1.1 local verification

[Runbook](fictional-run.md) · [Review and corrections](s1-review.md) · [API recovery](../tests/AgentForge.Tests/Recovery.cs) · [Browser journey](../src/console/browser/recover.spec.ts) · [Database safety](../tests/AgentForge.Tests/DatabaseTests.cs)

Local Windows verification on 2026-12-30. Baseline `a1a33c3052d0e5359bf5c593a8028b06fb4919f1`. Run `pwsh -File tests/candidate.ps1` to compare the implementation, dependencies, build configuration and checks, excluding documentation. Reviewed fingerprint `FC9A5CE5BC9131683E24BB015F1E7CB933126CF46F4E2884F3180F55B87DF605`.

The host used PowerShell 7.6.9, Docker 29.6.1 with Linux containers, SDK 10.0.402, Node 24.14.0 and npm 11.19.0. Versions include PostgreSQL 16.10 Alpine, Temporal auto-setup 1.29.1, Temporal .NET 1.23.0, EF Core 10.0.16, Npgsql EF 10.0.4, Testcontainers PostgreSQL 4.17.0 and Playwright 1.66.1 with Chromium. Restore from the project locks.

## Measurements

[The local verification script](../tests/verify.ps1) ran with cached images, fresh containers and an empty temporary database. Startup excludes image pulls, compilation, image build and starting Docker Desktop. Each startup observation is cumulative. These are single samples for this machine.

| Check | Elapsed | Observation |
| --- | ---: | --- |
| Compose infrastructure | 7.98 s | PostgreSQL and Temporal ready |
| API readiness | 16.03 s | Includes preflight and both migrations |
| First durable wait | 17.66 s | Through the API and worker |
| First completion | 18.06 s | Includes resume |
| Hybrid acceptance | 135.52 s | Worker crashes, replay and Chromium |
| Compose acceptance | 155.06 s | Same journey plus trace verification and shutdown |
| Suite | 307.47 s | Backend checks, Vitest and both profiles including browser tests |
| Review and corrections | About 24 min | Elapsed session time including verification |

The initial implementation took about 22 minutes. Its earlier startup measurement with a populated data volume took 21.35 seconds to API readiness and 25.07 seconds to completion. The initial two acceptance runs took 204.95 seconds combined. A first review run while other build checks overlapped reached API readiness in 51.99 seconds but failed the telemetry check. The API inherited unsampled trace flags. The revised suite explicitly sends an unsampled request and checks for the acceptance event. It also adds isolated failures and new coverage. These measurements cannot establish a performance regression or improvement. Elapsed assistant time includes setup and debugging. Human effort and assistant billing were not measured. The fixture made zero model calls.

## Verification and failure traces

- Locked restore, build, format, clean npm install, generated client comparison, strict TypeScript and lint passed. The console checks include browser test sources. The runtime contract matches the checked-in OpenAPI document.
- Four xUnit checks covered domain replay, dependencies, retry limits and Testcontainers PostgreSQL. The disposable upgrade test migrated from the initial schema with an uncertain start. Reset refused unfinished work, a live marker and a different installation ID. Only a matching, completed disposable store was cleared. A second migration was a no-op. The CLI checks covered a missing mount, a service environment, missing owner credentials and a live profile. A Vitest check verified key retention.
- In each profile a start sent before exit 71 was recovered against the existing execution. On a different start, removing history after the same fault produced a rejected command and no second workflow. A race with different resume keys produced one 202 and one 409.
- A separate exit 71 before the database decision left the command pending. Recovery produced one wait at revision 1. The second worker could not obtain the lock. A hard kill preserved the revision. Stale revisions and key conflicts returned 409. Concurrent same-key resumes produced one operation. Losing the activity reply after committing completion left two applied receipts and revision 2. The Temporal history contained two scheduled activities, both with three maximum attempts. Replay passed.
- The harness removed its own closed histories to exercise missing history immediately. It confirmed absence and rechecked original receipts after duplicate delivery. Natural retention expiry was not timed.
- In Chromium, both POST responses were discarded after commit. A real worker restart between the wait and reload preserved the status link. The eventual completed view showed one applied start and one applied resume. The Compose log check found the same run and operation IDs on four telemetry events without the label, key or service password.

## Scope and first estimates

The console uses the S1 fictional operator. Hybrid debugging trusts the local account. No remote CI, merge, release, live integration, sign-in or Analyzer trial was performed. The development data volume was preserved. The runtime logged an optional GSSAPI library warning while password authentication succeeded.

For an initial comparison, allow roughly half to one initial S1.1 session per smaller item reusing the fixture, and one to two for new recovery or access boundaries. This gives 3–6 sessions for S2, 2–4 for S3, 3–5 for S4, 7–14 for S5, 2–3 for S6 and 2–4 for S8 local regression and restore. These are provisional estimates from one slice. Re-estimate after the trial and S2.1. Provider approvals, live trials and qualification remain unmeasured.
