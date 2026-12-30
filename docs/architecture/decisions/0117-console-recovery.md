# ADR 0117 — Console reliability, audit and rollout

**Status** — Accepted. Discussion decisions 251–256.

**Later amendments**

- [0134 A05](0134-architecture-audit-resolutions.md#354--authority-and-intervention) · Mask restricted content on full disconnection and purge denied caches. This replaces offline inspection.

Keep commands and their outcomes available across browser interruptions and model outages. AgentForge owns the authoritative state. The browser can always request a fresh view after reconnecting.

## 251 — Live updates

Use server snapshots with live updates. Use SignalR to refresh affected views. Track revisions and reload authoritative state after a gap, reconnect or browser resume. Fall back to periodic reads while disconnected from live updates.

Show last successful refresh and a stale indicator. Preserve focus and selections when events arrive. Keep polling while HTTP works. When fully disconnected or after a tab is restored, mask restricted content until access is reauthorized and keep only safe status visible. Never queue approvals or destructive commands for offline replay.

## 252 — Operation receipts

Give operations durable receipts. Record a command identifier, targets, initiating actor, channel, status and outcome. Reopen work after leaving chat or closing the browser.

Distinguish accepted, in progress, waiting, completed, partially completed, failed and uncertain outcomes. Reuse the same ID after a lost response. Check the [External Operation Ledger](0042-external-operation-ledger.md) before retrying uncertain writes.

## 253 — Audit history

Keep a searchable audit view separate from diagnostics. Link each action to the operator or delegated policy, agent, scope, revision, approvals, before and after, outcome and related receipt.

Filter by project, time and source. Recheck access for views and exports. Offer redacted JSON for structured histories and CSV for tabular reports. Preserve audit independently of thread deletion or diagnostic retention.

## 254 — Health and recovery

Provide an operational health page with recovery actions. Show API, workflow engine, workers, queues, storage, connections, model availability, last successful checks and affected work.

Group symptoms by cause. Distinguish lost browser connectivity from a stalled worker. Offer scoped rechecks and recovery steps. Use [deterministic monitoring](0099-runtime-monitoring-and-recovery.md) even when a fault is detected.

## 255 — Direct administration

Keep direct administration usable without a model. If chat is disabled, unaffordable or unavailable, retain navigation, configuration, approvals, run controls and history through the same API.

Preserve unsent drafts locally within the active view. Do not send them automatically after recovery. If the API itself is unavailable, show stale state and prevent unverified changes.

## 256 — Incremental rollout

Release by complete operator tasks. Keep [external integrations read-only](../overview.md#first-milestone--discovery-through-analysis) through analysis. Start with local setup, sign-in, discovery, analysis, inbox, evidence, access, cost, health and recovery. Add direct controls for agent administration in [follow-up F4](0144-first-milestone-scope.md#follow-up-work). Defer interactive chat until the [later qualification checks](0133-delivery-milestones.md#chat-qualification) pass.

Add delivery controls alongside their respective workflow features. Test the API and essential browser journeys with simulated adapters before qualifying live connections. Defer external notifications, elaborate dashboards and advanced visual editing.

## First acceptance walkthrough

1. The operator previews five discovered tickets. Two exclusions show their reasons. Three analyses start. A repeated discovery does not duplicate them.
2. Two results are ready. The third needs a product decision. The operator opens the grouped questions, sees the evidence and next action, and closes the console.
3. On restart the wait survives. The operator answers in the inbox. The original item updates and the Orchestrator schedules reanalysis. A stale browser action cannot overwrite the new result.
4. The operator checks the run, receipts, access audit and cost. No implementation or external writes occurred.
5. In follow-up F4, using direct controls, the operator creates an advisory draft, changes one field, checks the diff and requests an isolated evaluation. The trial cannot change the delivery result. Switching projects cannot silently retarget the draft.
