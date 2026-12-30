# ADR 0080 — Model pricing and cost reconciliation

**Status** — Accepted. Discussion decision 99 selects Option C. Track the pricing source, applicable rates and cost history for each model request.

## Price selection and history

Resolve rates for the provider connection, model, billable unit and execution time in this order.

| Priority | Source |
| --- | --- |
| 1 | Operator override, including negotiated rates |
| 2 | Pricing supplied by the provider |
| 3 | AgentForge's maintained model pricing catalog |
| 4 | Unknown price, reported explicitly to the operator |

Refresh provider prices automatically where supported. Record the source, currency, unit, effective period and version of each rate. Treat input, output, cached tokens and additional billable capabilities according to their applicable rates. An automatic refresh cannot overwrite an operator override. Preserve historical versions when rates change. If a refresh fails, report the gap and retain the last observation with its effective dates.

## Request lifecycle

1. **Estimated cost.** Before dispatch, the runtime estimates the request using its input size, output limits and applicable prices. Use expected cost for [model ranking](0078-model-ranking.md) and a [bounded maximum](0082-model-call-reservations.md) for hard limits. Track consumption during execution and keep any reservation associated with the request.
2. **Calculated cost.** Once the adapter reports usage, apply the rates effective when the request ran. Preserve the estimate, usage details and rate versions. Adjust each applicable budget by the difference from the reserved amount.
3. **Provider-confirmed cost.** When billing data can be attributed to the request, reconcile it against the amount already recorded. Preserve the previous values and the reason for the adjustment. An aggregate invoice alone cannot confirm an individual request's cost.
4. **Unknown cost.** If pricing or usage is insufficient, show what is missing. Keep available estimates and known components visible. Never treat an unknown amount as zero or display an incomplete total as final.

The console distinguishes these four states. Only the best supported amount for each request contributes to a given total. Deduplicate repeated usage and billing reports. Keep the original price history even when provider billing corrects a charge. See [cost reporting](0084-model-cost-reporting.md) for refresh timing, currency and adjustments and [subscription eligibility](0085-model-entitlements.md) for included usage and extra charges.

## Example and trade-off

A request reserves 0.30 cost units. Reported usage gives a calculated cost of 0.24, releasing 0.06. Later, the provider confirms 0.22 for that request. AgentForge reduces recorded spend by another 0.02. A new rate published the following month leaves the original calculation intact.

Reconciliation improves attribution but may arrive after later requests have run. Apply [budget-aware handling of unknown costs](0081-unknown-model-costs.md) when no usable estimate is available.
