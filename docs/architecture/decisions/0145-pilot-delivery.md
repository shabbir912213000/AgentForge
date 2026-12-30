# ADR 0145 — Pilot operations, discovery and delivery order

**Status** — Accepted. Discussion decisions 384–388. These decisions settle the [development backlog](../../backlog/README.md) choices under the [reduced pilot scope](0144-first-milestone-scope.md).

## 384 — Host management commands

Use `AgentForge.Api` as the entry point for a **separate host process** in management mode. Select the mode before constructing the web host or running its startup checks. Start only the services required for the command, then exit with a recorded outcome. The CLI must be usable when the API and worker are stopped or the application schema needs migration. A diagnostic can report an unavailable database or missing mount without requiring either to start.

Keep orchestration in the entry point, application rules in Modules and host-specific operations in Infrastructure. Package the CLI for the host alongside the Compose bundle. Use the [operator's host identity and explicit approvals](0119-host-access.md#265--host-administration). The API service and worker receive no host management credentials, engine socket or migration authority. Never expose this mode as an HTTP, chat or agent command.

This preserves the four production projects and one migration owner. Sharing the executable requires testing offline startup independently of normal service startup. S1.1 supplies preflight and explicit migration, S2.1 adds sign-in codes and S8.2 exercises recovery. Exact command spelling remains an implementation detail.

## 385 — Equal workflow priority

Apply eligibility and exclusions first. For an unowned exclusive scope, compare the highest eligible priority. A tie creates **one durable selection hold** for that ticket and scope. Show the authorized matches, priorities, versions and reasons in Operations. Do not reserve a worker, pick by arrival order, assign a lower candidate or disclose another project's evidence. Other scopes and tickets continue.

The operator can choose one tied workflow for this occurrence or correct the configuration and rescan. Record a one-time choice against the ticket revision, scope and candidate versions. Recheck eligibility, the candidate set and ownership in the claim transaction. Reject a stale choice and refresh the matches. Concurrent selections can create only one owner. The choice grants no stage approval and changes no default.

If a run already owns the scope, an equal-priority match leaves it in place. A strictly higher match follows [takeover policy](0027-workflow-takeover.md). The cost of a tie is an operator decision. This avoids choosing different gates because two scans arrived in a different order.

## 386 — Rediscovery after a ready stop

In M1 the stop after an accepted `ReadyForImplementation` completes the run and ends its monitoring. A later explicit discovery scan can find a ticket still eligible for analysis. Preview cannot initiate work. Apply the following rules to the latest known state.

| Observation | Action |
| --- | --- |
| The ticket has an active or waiting owner | Refresh affected inputs within that run. Preserve unrelated waits. A later implementation approval wait belongs here. |
| The completed result still applies | Record the observation and reuse current evidence. Timestamp noise, an unrelated edit or repeated discovery creates no new run. |
| A relevant change invalidates the completed result | Mark it stale for future use and retain its original disposition. When eligible, create one successor run linked to that result, using the currently selected workflow version. |
| Required evidence is inaccessible or impact remains uncertain | Show the gap, withhold reliance on the earlier verdict and request the missing evidence or assessment. Leave unrelated work available. |
| The ticket is no longer eligible or has a cancellation exclusion | Record the reason and apply [rediscovery restrictions](0025-rediscovery-after-cancellation.md). |

Compare the actual inputs the verdict relied on, including independently revised dependencies where applicable. Use [impact assessment](0007-evidence-and-rework.md#assess-the-evidence) for ambiguous changes. Discussion may undermine a conclusion without settling a requirement. Never treat a comment as operator confirmation in M1.

Recheck the latest predecessor, current revisions and exclusive ownership at claim time. Commit one successor and its durable handoff atomically for that predecessor and scope across scans and connections. If inputs move again, refresh the active successor. Reject late observations that would roll back a newer baseline. Carry forward permitted evidence and lifetime spend. Recheck grants, limits and gates. No approvals transfer. The extra run preserves the history of the earlier stop without reopening closed Temporal execution.

## 387 — Monitoring cadence

Start S4.5 with a **five-minute target per connection**, configurable by the operator. This is a starting value for the pilot. Measure request volume, available quota, throttling and change detection delay in S8.3 before relying on a live interval. Increase the interval when necessary to leave room for operator reads and checks at decision time.

Use a short recurring workflow to select due sources for active and waiting runs. Stagger reads, combine identical authorized checks only within the same access scope and avoid overlapping polls. Honor provider retry delays and back off on transient failures. A denial waits for an authority change. After downtime check current state once per due source. Never replay missed intervals. Show the last successful check, next due time and any delay or unknown freshness.

Keep unchanged observations outside ticket history. Signal only relevant changes with stable identities. Apply the [monitoring lifecycle](0047-monitoring-lifecycle.md) and check required facts again before consequential decisions even if the next poll is minutes away. A longer interval trades detection speed for fewer provider reads. Monitoring discovers no new tickets and makes no model calls.

## 388 — Delivery order for remaining capabilities

Adopt the [milestone placement table](../../backlog/milestones.md#accepted-behavior-without-an-m1-item) as the delivery order. Keep current access checks, per-call accounting, deterministic gate validation and direct controls in the pilot. Require a deterministic workflow preview before unattended operation. This catches an unintended Skip or Stop here before a scheduled run can act on it.

F4 provides isolated comparisons on request. F5 is needed when models compete or provide fallback. M6 adds comparisons alongside delivery under measured capacity and spending controls. Pipeline recommendations remain advisory even when dynamic routing is available. These placements change no execution authority.
