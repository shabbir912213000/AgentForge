# ADR 0085 — Subscription eligibility and billing choices

**Status** — Accepted. Discussion decisions 115 and 127.

## 115 — Separate access, usage and fees

A provider can list a model that requires extra payment on the connected account. Track the connection and its supported billing route independently of the display name or subscription price. Record fixed subscription fees separately from metered calls. Track included usage, quotas, prepaid balances and overages where exposed. Never allocate a share of a fixed fee to individual tickets.

An explicitly included call can have zero incremental cost while consuming quota. Uncertain overage pricing is [unknown](0081-unknown-model-costs.md). A purchased credit is a payment method and does not establish included usage.

## 127 — Check entitlement per connection

Use officially supported connections. A consumer subscription alone does not establish API access. The provider adapter reports the account's access and billing conditions. Where discovery is incomplete, allow the operator to supply missing configuration, identify its source and flag remaining uncertainty. A provider denial still applies.

| State | Routing consequence |
| --- | --- |
| Included in the subscription | Eligible while included capacity is available and the billing policy can be enforced. |
| Requires extra credits | Requires an authorized credit balance and a policy allowing additional spend. |
| Separately billed API | Requires explicit access to that billing route and a policy allowing it. |
| Unavailable to this account | Exclude and explain the missing access. |
| Quota temporarily exhausted | Withhold the affected route until recovery. Reconsider other authorized routes. |
| Unknown entitlement | Show the gap. Never assume access or included usage. |

| Operator policy | Eligible choices |
| --- | --- |
| **Included usage only** — default | Use verified included usage. Exclude any call that could automatically incur an additional charge. |
| Prefer included usage | Rank qualifying included choices first. Consider authorized paid alternatives when none qualifies. |
| Unrestricted within budget | Rank all authorized choices under the same applicable spending controls. |

Apply the policy before [ranking](0078-model-ranking.md) and recheck before each call, including manual selections. Disabling hard limits does not authorize paid fallback. If no route qualifies, preserve progress and [wait for recovery or intervention](0088-model-execution.md).

For example, a new release appears in the catalog but requires additional credits. Under the default it stays visible with the exclusion reason. The existing qualified release can continue until a successor satisfies the policy. A deployment with only paid API access must explicitly choose a billing policy that permits it. Ask for that choice during onboarding, because native analysis normally uses a separately billed API.

External runners need the same check. Claude Code is expected to need a [separately billed route](0138-external-runner-feasibility.md#370--feasibility-check-before-planning-m2). The Codex route is **Unknown** until tested.
