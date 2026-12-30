# ADR 0083 — Budget ownership, renewal and intervention

**Status** — Accepted. Discussion decisions 107–112 extend the [four spending scopes](0079-model-spending-limits.md).

**Later amendments**

- [0134 A26](0134-architecture-audit-resolutions.md#359--spending-controls) · Keep one balance per canonical ticket and apply the strictest enabled limit. Raising a limit is an audited change.
- [0134 A27](0134-architecture-audit-resolutions.md#359--spending-controls) · At the last step before sending, bind the reservation to the request, period, price and policy. Admit stale unsent reservations again.
- [0134 A28](0134-architecture-audit-resolutions.md#359--spending-controls) · With hard limits enabled, recurring trials use only surplus or explicitly allocated funds.
- [0134 A40](0134-architecture-audit-resolutions.md#355--discovery-evidence-and-clarification) · Identify a ticket by tracker instance and immutable ID across connections. Projects keep separate evidence and discovery records.

## 107 — Ticket and execution lifetimes

A ticket retains its spend across agents, repositories, rework, restarts, workflow takeovers and reopening. The operator can explicitly increase its allowance. One agent execution is one logical assignment, including all calls, retries, continuations and model switches. A new assignment gets its own execution allowance and inherits the ticket's remaining balance.

## 108 — Shared activity

Charge project discovery, indexing and project benchmarks to the project and installation. Include a ticket only when the work is attributable to it. Keep installation-wide work separate from project expenses. Count a request once in the installation total even if it appears in several views. Never split common work arbitrarily across tickets.

## 109 — Monthly periods

Use calendar months in one configurable installation billing time zone, initially **UTC**. Assign calls by dispatch time. Start a fresh monthly allowance without rollover. Late reports adjust the original period. Ticket and assignment totals span month boundaries. Recheck affected waits at renewal.

## 110 — Changes to enabled limits

Apply changes immediately to future dispatches. Include prior spend and open reservations in the affected scope and period when enabling or lowering a cap. Resolve material unknown exposure before allowing further calls under that cap. Let sent calls finish. If the new balance is exhausted, pause further affected calls.

## 111 — Shared ticket allowance

All stages draw from the same allowance. Show projected remaining work and warn if a call could leave too little for mandatory verification. Use existing [workflow priority](0021-implementation-priority.md) among eligible requests. Skipped stages tie up no funds. A later required stage may have to wait for more budget and must still pass.

## 112 — Warnings and recovery

1. Notify the operator once per scope and period when spend reaches the configured warning threshold, initially **80%**. Display outstanding commitments separately.
2. If [admission](0082-model-call-reservations.md) fails, show the blocking scope, balance, held amounts and request requirements. Preserve the checkpoint and release worker capacity. Independent work continues.
3. Offer an audited limit increase, a one-time extension for that scope, continued waiting or cancellation. Never allow an automatic overrun.
4. On a relevant change, the Orchestrator rechecks all limits, current evidence, permissions and capacity before resuming. A ticket extension cannot lift a project cap.

For example, a ticket may have funds left when the project exhausts its monthly allowance. At renewal the project balance resets, the ticket keeps its previous charges and the next call needs a fresh admission check.
