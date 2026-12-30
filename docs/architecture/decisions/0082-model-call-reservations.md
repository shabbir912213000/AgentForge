# ADR 0082 — Bounding and reserving model calls

**Status** — Accepted. Discussion decisions 101–106 refine [model spending limits](0079-model-spending-limits.md).

**Later amendments**

- [0134 A27](0134-architecture-audit-resolutions.md#359--spending-controls) · At the last step before sending, bind the reservation to the request, period, price and policy. Admit stale unsent reservations again.

## Before dispatch

### 101 — Reserve the maximum the request can consume

The Model Router ranks candidates by expected cost. With all applicable hard limits off, record estimates and usage without requiring a reservation. Otherwise the runtime computes the smallest balance across enabled scopes after recorded spend and outstanding commitments. Subtract the upper bound for input and other charges. Cap output at the smaller of the configured maximum and what the rest can buy, rounding down to whole tokens. Reserve the resulting upper bound for this call.

### 102 — Protect the minimum useful response

Use benchmarks to set a minimum output allowance by task type. If the cap falls below it, try another eligible configuration, then remove redundant context and recalculate. Preserve required instructions, evidence and quality. For a manual selection, ask the operator to change it or restore automatic routing before switching. If no useful request fits, [pause the affected work](0083-budget-lifecycle.md). Reject incomplete responses even if the request fit.

### 103 — Bound every billable component

Include inputs, outputs, separately billed reasoning, cache reads and writes, images and provider tools where applicable. Avoid counting the same tokens twice. Assume uncached pricing unless a discount is guaranteed. A known unit price is insufficient when the provider cannot enforce a ceiling on usage or extras. Under a hard limit exclude unbounded requests and [unknown costs](0081-unknown-model-costs.md). Otherwise disclose uncertainty.

### 104 — Reserve across all scopes atomically

A Temporal activity supplies a durable request ID. In one AgentForge PostgreSQL transaction, recheck the applicable limits, record the reservation against every enabled scope or reserve nothing. Dispatch only after success. Recover the same reservation by ID after a lost response. If another call holds the balance, release worker capacity and let Temporal wait for reconciliation before retrying admission.

## After dispatch

### 105 — Preserve uncertain charges

For streaming, cancellation or a crash, release a confirmed unsent reservation immediately. For a potentially billed call, apply verified charges once and hold the unresolved remainder until the outcome is established. A partial stream or timeout cannot prove the final amount. Investigate through the adapter. After **24 elapsed hours** send unresolved charges to the operator inbox and keep the hold. Permit an audited adjustment supported by evidence. Releasing a worker slot has no effect on a financial hold.

### 106 — Count each attempt once

Reconcile an ambiguous submission before resending. A distinct retry, continuation or switch receives its own request ID, admission check and any required reservation. Keep failed attempts and their costs. Deduplicate provider reports by request and event identity. Preserve [retry limits](0062-analyzer-execution.md) across recovery. Apply [usage and billing corrections](0084-model-cost-reporting.md) to the original request.

## Example and trade-off

1. The ticket has 5.00 units available. Other limits allow at least that much. Input costs at most 0.50. Expected output costs 1.50 and the configured output maximum would cost 6.00.
2. The router compares an expected cost of 2.00. The runtime lowers the output ceiling to what 4.50 buys and verifies the minimum. At these illustrative rates it reserves 5.00. A second request for the same ticket waits.
3. Final usage costs 2.00. AgentForge replaces the reservation with that charge and releases 3.00. The waiting request can compete for the remaining balance.

Conservative bounds can reduce concurrency. They control dispatch using available information. Later provider corrections can still change the invoice.
