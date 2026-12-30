# ADR 0114 — Operator inbox, approvals and notifications

**Status** — Accepted. Discussion decisions 229–235.

**Later amendments**

- [0134 A04](0134-architecture-audit-resolutions.md#354--authority-and-intervention) · An Allow once approval is claimed once for one unchanged operation and expires 30 minutes after approval by default. Every provider retry is rechecked.

Keep one durable record for each pending decision. The inbox, [chat](0113-administration-chat.md) and alerts point to that record so a response in one place updates every view.

## 229 — Inbox categories

Separate Needs you, Waiting elsewhere and Updates. Default to Needs you. Sort by impact, approaching deadline and age. Show who or what acts next.

External waits move into Needs you only when intervention becomes necessary. Display blocked work and the consequence of inaction. Keep the full event stream in run history.

## 230 — Grouping

Group related decisions without merging their authority. Use one clarification item per ticket with stable questions. Group [permission requests](0072-batched-permission-requests.md) by agent, ticket and run. Group recurring operational incidents by shared cause.

The operator can act on individual questions or operations. New requests are never silently included in a previous selection. Progress and remaining decisions stay visible.

## 231 — Approval scope

Show the scope of every approval. Include actor, action, resource, revision, requested duration, current policy and resulting reach. Default to the narrowest applicable option with no automatic selection.

Distinguish a one-time operation from all resources of an action type in the project. Label a request that [crosses into another project](0136-project-scoped-access.md#365--crossing-into-another-project). Offer run-wide grants only for reads. Show broader permanent grants separately. A denial remains available.

Use the [action permission states](0071-action-permission-states.md). Show **Allow once**, **Allow for this run** for reads, **Always allow** and **Deny** where applicable. Show which resources a broader grant covers before confirmation.

## 232 — Deadlines and recovery

Show the actual clock and recovery path. Display local deadline, remaining time, zone and the rule used. Explain suspensions, early confirmation and unresolved disputes.

[Permission expiry](0073-permission-request-timeout.md) uses 72 elapsed hours by default. [Clarification](0061-clarification-and-confirmation.md) uses the applicable local working hours. Offer Approve and resume only for eligible expired requests.

## 233 — Managing attention

Support read, snooze, follow and resolve where applicable. Offer one hour, tomorrow and a custom reminder. Reopen on material change or urgent escalation.

Snoozing changes presentation only. It cannot extend deadlines, approve work, release a hold or hide critical conditions. Resolve automatically when the authoritative condition clears.

## 234 — Notification channels

Start with durable in-app notifications. Offer opt-in browser alerts with minimal details. Later support authorized delivery adapters and configurable digests.

Keep deep links to the live decision. Recheck access on open. Do not expose private ticket text or actionable approval links on a lock screen. External delivery requires its own authorization.

## 235 — Urgency and reminders

Use three notification levels. Critical incidents alert immediately. Actionable requests enter the inbox immediately with a configurable reminder before expiry. Routine updates stay in history or an optional daily digest.

Deduplicate by event and issue. Respect configured quiet hours for interruptions, with an explicit critical exception. Retain required notices including budget warnings, emergency interruptions, automatic model replacements and safety suspensions.

Default to immediate notifications for required approvals, human arbitration, exhausted rework limits, critical infrastructure failures, emergency interruptions, budget thresholds and safety suspensions. Report automatic model replacements in the console and newly eligible models in the daily summary when enabled. Leave routine successful implementation, QA and knowledge enrichment in activity history.

## Example — a permission wait across browser sessions

```mermaid
sequenceDiagram
    participant O as Operator
    participant C as Chat or Inbox
    participant A as Administration API
    participant W as Orchestrator
    participant G as Access Gateway
    W->>G: Check required document read
    G-->>W: Ask with resource, revision and deadline
    W-->>C: Record one decision and release the slot
    O->>C: Open the request and select Allow once
    C->>A: Submit operation ID and reviewed revision
    A->>G: Recheck authority and scope
    alt Scope or revision changed
        G-->>A: Report changed scope or revision
        A-->>C: Refresh the decision and wait for review
    else Still eligible
        G-->>W: Record authorization
        W-->>C: Queue the same run for available capacity
    end
    O->>C: Reopen the conversation after reconnecting
    C->>A: Retrieve current request and receipt
    A-->>C: Show confirmed outcome without another dispatch
```

The request is available through direct controls from the first access milestone. Chat exposes the identical request once that capability is enabled. A browser disconnect neither pauses execution nor extends the deadline.
