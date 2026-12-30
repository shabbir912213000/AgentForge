# ADR 0084 — Pricing refresh, charge reconciliation and cost reporting

**Status** — Accepted. Discussion decisions 113–114 and 116–118 extend [versioned model pricing](0080-model-pricing-and-reconciliation.md). [ADR 0085](0085-model-entitlements.md) covers subscriptions and entitlements.

## 113 — Rate refresh

Refresh supported sources daily and on demand. Validate changes, retain effective dates and flag differences. An operator override specifies scope, units, currency, start date and optional end date. Honor it before provider rates and the maintained catalog. After a failed refresh, flag the last confirmed rate. Use it only while applicable to the request and version. Otherwise try the next valid source, then follow [unknown cost handling](0081-unknown-model-costs.md).

## 114 — Currency and precision

Use one configurable reporting and budget currency per installation. Keep original amounts and currencies alongside the versioned exchange rate effective at execution. Missing conversion rates leave converted costs unknown. Use precise decimal amounts and round only for display or billing requirements. Round reservations upward to accounting precision so tiny charges remain covered.

## 116 — Attributable spending

Apply contracted rates and attributable discounts before checking spend. Show general credits, refunds, taxes and account-wide adjustments separately. A provider correction attributable to one request changes that request by the difference. Retain both usage and invoice views so the operator can explain any divergence.

## 117 — Reconciliation

1. At completion, reconcile usage against the [reservation](0082-model-call-reservations.md). Where supported, reconcile billing daily by connection and provider request ID or another reliable identifier.
2. Apply each adjustment once to the original scopes and dispatch period. Leave unmatched differences at account level until attributable. Preserve estimates, rate versions, calculations, confirmations and corrections.
3. If a correction exhausts or exceeds a live limit, notify the operator and pause new affected calls under the [budget recovery rules](0083-budget-lifecycle.md).

## 118 — Dashboard and CSV export

Filter and compare periods by project, workflow, ticket, run, agent, model, provider and repository where attribution is reliable. Show estimates, reservations, usage calculations, confirmed charges, adjustments, unpriced calls, failed attempts, remaining allowance, projections and average cost per completed ticket. Include cache and reasoning usage where available. Flag incomplete totals and separate shared costs.

For example, a monthly cap of 500.00 with 184.50 recorded and 12.60 reserved leaves 302.90 available. When a held charge settles, replace its reservation with actual usage before recomputing the balance.

Apply the same access restrictions to the dashboard and exports. Exclude source content, prompts and secrets. Follow installation retention rules. An operator can inspect [the routing decision](0088-model-execution.md) behind each charge.
