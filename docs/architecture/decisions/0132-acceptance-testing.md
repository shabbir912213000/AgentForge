# ADR 0132 — Testing strategy and milestone acceptance

**Status** — Accepted. Discussion decisions 341–346.

**Later amendments**

- [0134 A32](0134-architecture-audit-resolutions.md#355--discovery-evidence-and-clarification) · A preview performs authorized reads only. It does not advance cursors, record duplicates or start analysis.
- [0134 A37](0134-architecture-audit-resolutions.md#361--milestone-evidence-and-autonomous-development) · Also test project isolation, independent Analyzer execution, visible storage health and a portable restore. [ADR 0144](0144-first-milestone-scope.md) moves the rest to follow-up work.

Verify behavior through public application operations and exercise the underlying failure paths with real local dependencies. Record which results use [simulated providers](0130-integration-development.md) and which have been verified live.

## 341 — Primary boundary

Make the API the primary acceptance boundary. Test observable outcomes, receipts, evidence, waits and audit through the same application endpoints used by the operator.

Avoid tests tied to handler call order. Use focused unit tests for domain rules and direct persistence checks where an invariant cannot be observed through the API.

## 342 — Backend dependencies

Use xUnit and Testcontainers with real PostgreSQL and a disposable Temporal environment. Use a controllable application clock and workflow test time for long waits.

Verify transactions, competing reservations, migrations and restart behavior against real dependencies. Test replay separately. Include actual worker process termination in at least one acceptance path.

## 343 — Required regression

Make the five-ticket scenario the required end-to-end regression. Drive it through the API using fixture adapters. Run it from clean state and after a restart.

Check selection, actual overlap of three analyses, two ready results, one durable clarification wait, automatic reanalysis and zero external mutations. The detailed oracle follows below.

## 344 — Failure and race tests

Give failure and concurrency tests equal priority with the happy path. Cover stale inputs, late attempts, denied evidence, expired permissions, duplicate deliveries, unavailable providers, corrupt artifacts and exhausted capacity.

Require at least one negative test with each consequential behavior. Exercise a fourth queued analysis, reallocation of a released slot and recovery after a crash between acceptance and notification.

## 345 — Console interaction tests

Use Vitest for interaction rules and Playwright for a small set of operator journeys. Cover setup, sign-in, inspection, inbox resolution, reconnect and model-unavailable operation. Add direct administration with [follow-up F4](0144-first-milestone-scope.md#follow-up-work). Add interactive plan approval tests with the later [chat qualification](0133-delivery-milestones.md#chat-qualification).

UI tests verify the interface and accessibility. API tests own the full rule matrix. Use fictional browser data and isolate tests from live stores.

## 346 — Observability

Treat observability as part of acceptance. Correlate project, ticket, workflow run, operation, attempt, artifact, command and model request. Check access audit, latency, waiting time, tokens and costs.

Verify redaction and missing-price labels. Demonstrate zero model calls for monitoring. Report simulated behavior, real provider tests and unverified assumptions separately.

## Five-ticket acceptance test

1. Seed five fictional tickets. One is outside the configured assignment filter and one is already completed. Record both exclusion reasons. Repeat discovery with unchanged inputs through a second manual start that overlaps the first.
2. Hold three eligible Analyzer attempts at a test barrier until all three have started. Check independent revisions, three capacity reservations and no duplicates. Release the barrier. This proves concurrency without relying on timing luck.
3. Ticket A has a clear missing change. Ticket B requires a defensible export choice. Both reach accepted ReadyForImplementation. Ticket C has unresolved refund scope and reaches NeedsClarification. Show one grouped question with evidence. Confirm C releases capacity.
4. Restart the worker and reload the console. Preserve both accepted results and the same pending question. Confirm no branch, PR, tracker comment, repository mutation or implementation dispatch occurred.
5. Add a comment with an answer through the simulated tracker. Expect the question to stay open. Then answer as the operator in the inbox, refresh the discussion and automatically reassess only C. Submit the same answer twice and deliver a late old result. Expect one new logical assessment, an unchanged audit trail for the earlier result and no duplicate work.
6. In separate cases prove Blocked holds a missing prerequisite, NoImplementationRequired waits for confirmation or reassessment, and a malformed or interrupted attempt supplies no verdict. Verify a previously saved wait can be restored from a protected local backup in isolation.
