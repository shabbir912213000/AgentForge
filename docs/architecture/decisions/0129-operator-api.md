# ADR 0129 — Operator API and console integration

**Status** — Accepted. Discussion decisions 323–328.

**Later amendments**

- [0134 A01](0134-architecture-audit-resolutions.md#353--durable-execution-and-module-ownership) · Scope idempotency keys to the installation, actor and operation. Keep the original outcome readable after the workflow history expires.
- [0134 A03](0134-architecture-audit-resolutions.md#354--authority-and-intervention) · Restrict hosts and origins, require antiforgery protection for changes and check WebSocket origins separately.
- [0140](0140-console-session.md) · Every API and live-update request needs a session.
- [0141](0141-activity-retries.md) · The API commits each command with its outbox message.

The [console](0112-console-navigation.md) uses a versioned HTTP API for commands and authoritative state. A user can leave the page after submitting a request and verify the outcome later without repeating the operation.

## 323 — Endpoint organization

Use grouped ASP.NET Core Minimal API endpoints under `/api/v1`. Organize by operator resource or command. Keep endpoint handlers thin.

Command behavior lives in application modules. Expose readable resources for runs, receipts, findings and audit. Additive changes stay on v1. Publish a new major contract for breaking changes.

## 324 — Contract generation

Generate OpenAPI and a typed TypeScript client. Version agent JSON Schemas independently and validate them at the agent boundary.

CI detects accidental API breakage, obsolete generated types and incompatible agent messages. Include documented examples for empty, waiting, denied, stale and failed outcomes.

## 325 — Asynchronous receipts

Return a durable receipt for asynchronous work. Use HTTP 202 after persistence with an operation ID and status link. Use idempotency keys on consequential submissions.

Reusing the same key and payload within scope retrieves the same receipt. A conflicting payload is rejected. Closing a browser cannot cancel work or duplicate a start.

## 326 — Error responses

Use Problem Details and stable machine-readable error codes. Include safe field messages, correlation ID and supported recovery action. Require an expected revision for sensitive edits and approvals.

Distinguish validation, authorization, stale revision and unavailable dependency errors. Reject stale commands and refresh the decision. A valid analysis returning Blocked is a successful analysis result, distinct from HTTP failure.

## 327 — Lists and timestamps

Use cursor pagination and explicit server-side filtering. Start with 50 rows, maximum 200, stable sorting and an ID tie-breaker. Return UTC timestamps and explicit time-zone information where rules require it.

Preserve the reviewed set for bulk operations. Keep private content out of URLs. Avoid mandatory count queries on every large list. Test insertions while paging.

## 328 — Live updates

Use HTTP snapshots and SignalR notifications. TanStack Query owns server data. Use events to invalidate affected views and fetch current authorized state, with polling fallback and reconnect refresh.

Display stale indicators and preserve local form edits. Do not trust a notification as proof of completion. Reuse the command handlers behind direct controls when [chat qualifies](0133-delivery-milestones.md#chat-qualification).
