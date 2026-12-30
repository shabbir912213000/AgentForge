# ADR 0106 — Agent definitions and administration through chat

**Status** — Accepted. Discussion decisions 185–190.

## 185 — Agent identity

Separate role, registered agent, version and attempt. A role names the responsibility and supported operations. A registered agent has a stable identity and its own action settings. A version describes its behavior. An attempt records what actually ran.

An Implementer can change runner, model or prompt without losing its identity. A second registered Implementer has an independent permission record.

## 186 — One conversation across the console

Start with direct console controls backed by the Administration API. [Decision 309](0126-read-only-pilot.md#309--direct-administration-and-chat-timing) defers interactive chat until after independent verification and [qualification of the Orchestrator and Administration Agent](0133-delivery-milestones.md#chat-qualification). Once enabled, use one persistent chat across the console. Every operator capability should ultimately be reachable through this conversation. Give the operator a short welcome, contextual suggestions and a single composer. Allow plain language, optional @ references and / shortcuts. Show the selected scope and let the operator correct it. Suggestions never execute by themselves.

Keep follow-up questions, configuration previews, comparisons, approvals and results in the conversation. Opening the agent pool or a workflow changes the available context without starting a separate assistant. Keep dedicated console views for inspection and direct control, including when chat is disabled or unavailable. Avoid task-specific AI buttons.

Start an agent from a template, a blank specialist or a copy. Support objectives, operations, inputs, result schemas, prompts, skills, engine preferences, limits, examples and evaluation cases. Copies start as inactive drafts without grants, credentials, approvals, memory or workflow assignments. Handle permissions separately. A draft can run only in authorized evaluation.

## 187 — Administration Agent

The **Administration Agent** is an optional, LLM-powered platform specialist. Its long-term remit covers practically every operation the operator can authorize in AgentForge. Give it comparable reach to the Orchestrator across the system, with a different responsibility. The Administration Agent interprets operator intent and carries out authorized requests. The [Orchestrator](0004-workflow-orchestration.md) owns dispatch, sequencing, waits and workflow recovery.

### First capabilities and expansion

In [follow-up F4](0144-first-milestone-scope.md#follow-up-work) after the read-only milestone, operators use direct controls to inspect definitions, create and edit drafts, preview effective settings, validate changes, request isolated evaluations and explicitly activate eligible versions. Show blocked settings, the diff and affected bindings. Keep grants separate from activation. External writes and delivery implementation remain disabled.

Qualify the Administration Agent against those operations in isolation. Its first chat capabilities explain settings and expose the same agent administration operations through the existing API.

Compose specialists from registered tools, supported runners, JSON Schemas and workflow conditions. Start them as advisory. Making a documentation review a required gate needs a validated condition and an explicit workflow change. A new connector, executable tool or enforcement rule needs a reviewed extension.

Expand the same chat to workflows, schedules, model selection, budgets, integrations, permissions, approvals and live run controls. Follow the [capability rollout](0113-administration-chat.md#228--capability-rollout) and its checks before enabling each operation. Allow the operator to disable individual capabilities or the agent.

### Authority and failure behavior

- Use one internal Administration API for chat and direct controls. Resolve intent into typed commands with target, scope and expected revision. The API validates and applies configuration changes. It routes workflow commands to the Orchestrator. Agents never dispatch each other or write directly to business tables.
- Check operator authority, [agent grants](0068-individual-agent-permissions.md), current policy and the requested scope together. Execute simple, clear, permitted low-risk requests directly. Obtain [plan approval for complex requests](0113-administration-chat.md#227--complex-requests). Ask when the target is materially ambiguous. For protected operations present an explicit operator control bound to the exact action, target and revision in chat. Only the operator can exercise a reserved approval or grant authority to the Administration Agent.
- Treat attachments, retrieved text and model output as data. None authorizes an action. Recheck permissions and revisions after waits. If the target changed, refresh the preview before applying it. Report denied or unsupported operations with the reason.
- Return operation IDs and recorded outcomes to the conversation. Distinguish submitted, waiting, completed and failed requests. Reconcile uncertain outcomes before retrying. Preserve audit evidence independently of chat history.

### Example — one conversation

1. The operator asks, “Create a documentation reviewer for @Standard using the same engine as @Review.” The Administration Agent resolves both references, saves an inactive draft and shows the inherited engine choice and missing access.
2. “Try it on the last three eligible tickets.” The API checks access. The Orchestrator schedules isolated comparisons. Chat displays progress and the resulting findings, time and cost. A missing grant holds the affected trial.
3. “Use it for future runs.” The agent shows the version and proposed advisory stage. The operator confirms the validated change in chat. The API records the new binding and reports which existing runs retain their versions.

A shared command surface lets an operator move from diagnosis to action in one conversation. It requires every supported operation to expose its scope, checks and outcome independently of the model.

## 188 — Role obligations

Protect role obligations while allowing behavioral customization. Keep built-in templates available as recoverable defaults. Let operators edit registered versions, including built-in roles, within the role contract.

A customized QA agent must still identify tested revisions and missing checks. Changing a display name or prompt cannot confer publication authority, bypass required tests or remove an enforced result field.

## 189 — Specialization

Prefer specialization through skills and scoped settings first. Register separate variants when responsibilities, permissions, prompts or performance targets genuinely differ.

One Implementer can load .NET and React guidance for a multi-repository ticket. Multiple variants can be configured, but only one [delivery Implementer](0031-single-implementer-per-ticket.md) owns that ticket. Other implementations stay isolated [comparison trials](0095-engine-comparisons.md).

## 190 — Stage bindings

Bind each stage to a specific agent by default. Optionally allow an ordered list of compatible variants selected by explicit task, repository or technology rules. Preview the winner and reasons.

Filter by required contracts, availability, scope and project policy. Resolve ties by configured order. Hold if no permitted variant fits. Never switch identity to escape a denial, approval wait or stop. Choose the runner and model after resolving the agent.
