# ADR 0088 — Model routing during execution and recovery

**Status** — Accepted. Discussion decisions 123–126 extend [intelligent selection and switching](0077-intelligent-model-selection.md).

## 123 — Stable assignments

Rank eligible model and effort configurations at assignment start. Reconsider when the task requirements or eligibility change. A small score change alone does not interrupt an assignment or an in-flight response. Break ties by preferring the current eligible configuration, then stronger quality, lower known cost and a stable identifier. If a manual selection becomes ineligible, show the reason and ask the operator to revise it or restore automatic routing.

## 124 — Outages and rate limits

Respect provider retry timing and temporarily suspend affected candidates. Track availability separately from task quality. If authorized, switch within the run's approved pool and reconstruct context from permitted evidence and accepted checkpoints. Retain retry counts, cost, operation identity and completed work. [Reconcile uncertain submissions](0082-model-call-reservations.md) before resending.

When no eligible configuration remains, the Orchestrator preserves progress, releases capacity and waits for recovery or operator intervention. Recheck gates and capacity before resuming. A provider failure yields no readiness verdict.

## 125 — Output, reasoning and caching

Configure output and reasoning limits per agent and task type. Reasoning can consume the response allowance. Protect the [minimum useful response](0082-model-call-reservations.md). Reuse unchanged authorized evidence and allow provider caching only under approved retention and [data permissions](0076-model-provider-data-permissions.md). Measure actual savings. Never assume a cache hit, omit required evidence or use lossy compression to fit a limit.

## 126 — Audit and evaluation

The runtime records the candidate set, exclusions, model and effort, policy version, scores, [benchmark references](0087-model-benchmarks.md), weights, overrides and reasons for selection or switching. For each request record expected cost, affordable output, reservation if applicable, usage, rate versions and adjustments. Keep durable records in AgentForge and pass references through Temporal. Exclude sensitive payloads and secrets.

Show the operator the selection and [cost history](0084-model-cost-reporting.md) together. Monitor quality, pricing and performance drift. Support [operator-configured engine comparisons](0095-engine-comparisons.md). Defer a separate AI routing agent and automatic weight changes until measured benefits justify their cost.

## Example — a rate limit during analysis

1. The Orchestrator supplies an analysis assignment. The runtime selects an eligible configuration and records why.
2. Its provider rejects a request before execution and gives a retry time. The adapter confirms no charge, so AgentForge releases that reservation. A second authorized configuration can receive the evidence but cannot meet the required context size.
3. The ticket waits without a worker. At the retry time the runtime rechecks availability, permissions, remaining retries and budget. If eligible, it acquires fresh capacity and admits the next request. The console preserves both decisions.
