# ADR 0113 — Interactive chat and plan approval

**Status** — Accepted. Discussion decisions 221–228. [Decision 309](0126-read-only-pilot.md#309--direct-administration-and-chat-timing) supersedes the original release timing. These interactions apply after [chat qualification](0133-delivery-milestones.md#chat-qualification).

The [Administration Agent](0106-agent-administration.md) and direct console controls use the same Administration API. One chat interface can host many conversations. Each command has a specific target and follows the same permission checks regardless of how the operator initiates it.

## 221 — Chat layouts

Use one chat in two sizes. Start with a welcome, three or four relevant suggested requests and a single composer. Open as a side panel from any page and expand to a full workspace without losing the thread.

Use the same messages, attachments, selected objects and pending actions in either layout. Generate routine suggestions from available commands and state without a model call.

## 222 — Conversation history

Support multiple named conversations in that interface. Restore the last thread, allow new threads, search, rename, pin and archive.

Keep each thread's working context separate. Show linked operations across threads by ID. Archiving a chat never cancels work or erases an audit record. Apply installation retention and access rules.

## 223 — Visible context

Make references visible. Show the current view as suggested context. Let operators attach or remove specific objects with @ references, selections or approved files. Offer optional / shortcuts.

Keep the target of an unfinished command fixed when navigating. Explicitly identify conflicting targets. Show which sources were actually used and which were unavailable. Never pass an entire page or unrelated thread to a model by default.

## 224 — Operator intent

Separate questions, proposals and commands. “Can we reduce spending?” explains options. “Show me the effect of changing this limit” previews a change. “Set this limit” requests execution.

Resolve references against current records. Answer or prepare a reversible draft when possible. Ask one focused question when acting would require guessing a material target or consequence.

## 225 — Interactive controls

Include interactive controls in the first operator-facing chat release. Show contextual suggestion buttons before and after replies, selectable answers, free text and inline confirmation controls. Reuse console components for diffs, progress, comparisons and receipts.

Suggestions populate the composer or select a proposed answer. Only clearly labeled actions submit commands. Generate options from current permissions and state. Keep historical summaries, disable stale actions and link to the latest decision.

Render selectable answers as single-choice or multiple-choice controls as appropriate. Support free-text responses, inline configuration forms, expandable explanations, data tables, charts and live progress through registered components. Suggestions alone never execute a command.

## 226 — Confirmation rules

Execute simple, clear, permitted low-risk requests directly. Apply decision 227 to complex requests, even when individual steps are low risk. Show protected changes with scope, impact and recovery options.

Combine confirmations covering the same action when the exact target and revision are known. Preserve separate approvals required by policy. A general plan approval cannot confer permissions or substitute for a reserved operator action.

For example, explain a result or save a simple inactive draft immediately. Show the exact change before broadening permissions, altering live automation, raising a hard spending limit, applying a bulk change or force cancelling a run. Explain the consequences before deleting retained data.

## 227 — Complex requests

Get approval for complex requests. Show a short, plain bullet list of intended steps. Explain only on request. Include affected scope, known cost estimates and mandatory waits concisely. Offer Approve and run, Modify, Explain and Cancel.

After approval, follow the agreed plan without routine step-by-step prompts. Report progress and partial outcomes. Recheck prerequisites and stop dependent steps on failure.

Treat a request as complex when it combines distinct operator actions, depends on intermediate decisions or coordinates changes across targets. Internal lookups for a simple question do not require a plan.

For “Create a reviewer using the current Review Agent as a starting point and compare them on five tickets”, show the following.

- Save a new reviewer as an inactive draft without copying grants.
- Compare both versions on five eligible tickets in isolation.
- Show findings, time and cost side by side. Leave the live agent unchanged.

**Approve and run** · **Modify** · **Explain** · **Cancel**

Accept an unambiguous instruction such as “Go ahead” for an ordinary pending plan. A request to explain keeps the plan pending. A modification produces a revised plan for approval. Silence, closing the window or switching projects leaves the plan pending. If scope, effects or the approved cost ceiling need to change, show the difference and request approval for the revision. Respect protected controls even after plan approval. Show the estimated incremental cost of background work separately from the cost of the conversation.

Track the approved revision and its [operation receipt](0117-console-recovery.md#252--operation-receipts). On reconnect, show completed steps and the next action. A repeated approval must not dispatch the same work again. Validate related local edits together and apply atomically where supported. Preserve completed external effects and offer safe continuation after partial failure.

## 228 — Capability rollout

Expand chat authority capability by capability. Begin with the agent pool and evaluations. Next add read-only operational explanations, workflows and schedules, then live interventions, connections, budgets and permission management.

Maintain one command catalog shared by the API, console and chat. Show availability and missing capabilities. Require tests of targeting, denial, stale requests, audit, recovery and direct-control parity before enabling each action. Keep a direct disable control available if chat fails.
