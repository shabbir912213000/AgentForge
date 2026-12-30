# ADR 0116 — Configuration, comparisons and budget visibility

**Status** — Accepted. Discussion decisions 243–250.

**Later amendments**

- [0134 A32](0134-architecture-audit-resolutions.md#355--discovery-evidence-and-clarification) · A preview performs authorized reads only. It does not advance cursors, record duplicates or start analysis.
- [0143](0143-evidence-thresholds.md) · Self-healing has no Automatic mode, so promotion history shows operator decisions.

Operators need to see the settings that actually governed an assignment, compare outcomes under equivalent conditions and understand what future changes would affect. Use the same records in the console and [chat](0113-administration-chat.md).

## 243 — Effective settings

Show effective settings first. Label the source of each value, editable scope, override chain, restrictions and reset behavior. Support a preview for a particular project, workflow, ticket and agent.

Explain differences between the saved default, a pending draft and what a running assignment actually used. Keep agent grants independently assigned.

## 244 — Workflow editor and simulation

Use a structured workflow editor with a generated diagram. Start with ordered stages, conditions, modes, limits and a dependency preview. Simulate a saved or fictional ticket against the rules.

Show the first unmet prerequisite, missing evidence and downstream effects of Skip versus Stop here. Label decisions requiring specialist judgment as unresolved in a deterministic preview. Defer free-form graph editing.

Rule simulation makes no model calls. A real agent evaluation is a separate, explicitly requested [isolated trial](0111-agent-version-lifecycle.md).

## 245 — Discovery preview

Preview discovery before enabling it. Show schedule zone, next occurrences, last success, selected and excluded tickets, duplicate matches and routing reasons.

Configure multiple schedules independently per project. Preview uses authorized reads only. Show when a hidden, stale or unavailable source prevents a complete preview.

## 246 — Project and repository inspector

Provide a project and repository inspector. Show included and excluded repositories, evidence, dependencies, branch targets and selection sources. Surface disputed knowledge and missing participant settings with their affected work.

Preserve the two [target override choices](0063-repository-scope-and-targets.md), This time only and Set as default. Preview reanalysis and invalidated approvals. Offer authorized drafts to document unresolved conflicts.

## 247 — Agent pool

Make the agent pool inspectable. Show each registered agent's role, active and draft versions, bindings, effective engine, tools, skills, permissions and recent results. Include a connection health view and permission matrix.

Explain selection, fallback and denials. Show scopes and account references without credentials. Handle secret entry through a protected form even when started from chat.

## 248 — Drafts and activation

Use drafts for versioned edits. Autosave private drafts, compare with the current version, validate, preview affected work and activate explicitly. Offer reviewed migration for existing runs.

Detect concurrent edits from another tab or automation and show the differences before saving over a newer version. Apply access revocations immediately. Keep [rollback](0111-agent-version-lifecycle.md) and migration distinct.

## 249 — Comparison workspace

Use a comparison workspace. Compare the independent pipeline suggestion, chosen workflow and actual execution. Separately compare engines or versions on equivalent inputs with optional blind review.

Show quality, failures, missing evidence, overhead, time and cost. Label hypothetical outcomes. Keep preferences separate from promotions. Show [self-healing](0110-self-healing.md) evidence, thresholds, exclusions, mode, promotion and rollback history.

## 250 — Spending and usage

Show system-wide usage in the top bar from the first milestone. Add conversation usage in chat after [qualification](0133-delivery-milestones.md#chat-qualification). Both open the same Insights → Usage & budgets page with the relevant scope selected.

Use one set of accounting records. Show estimates, commitments, adjustments and unknowns. Drill down by project, ticket, agent, engine and purpose. Keep monitoring and display refresh free of model calls.

| Location | Illustrative display | Detail |
| --- | --- | --- |
| Persistent top bar | **System · $62 of $100 spent · $30 available** | Keep the installation billing period visible across project changes and full-screen chat. Expand to see $8 reserved, next reset, warning status, project breakdown and a link to Usage & budgets. |
| Chat composer | **This chat · $1.20 spent · $4 available for this request** | Show cumulative conversation usage separately from the most restrictive applicable allowance for the next call. Explain the limiting scope. Link to any evaluation or delivery work started from chat and show its costs separately. |
| Provider details | **Session quota · 35% left · resets in 2h** | Show the selected account's quota and reset only when reported. Label shared usage, source and last refresh. Keep token context capacity separate from provider quotas and money. |
| Insights → Usage & budgets | **All activity** | Separate administration, delivery, recommendation, evaluation and self-healing costs. Reconcile charges once per request. Show incomplete or stale totals explicitly. |

Use [recorded spend and reservations](0082-model-call-reservations.md) and [existing spending scopes](0083-budget-lifecycle.md). With no hard limit, show tracked usage and **No limit set**. Indicate unavailable [provider quota](0085-model-entitlements.md) as unknown. A conversation is a reporting view. Starting another thread cannot reset an applicable limit. A displayed balance can change as other agents run. Recheck it at dispatch.

Show input and output token counts, context window use, active runtime and model in chat details. Use the [budget warning threshold](0083-budget-lifecycle.md), initially 80%, and show reservations separately. For example, $62 spent plus $8 reserved against a $100 limit leaves $30 available. An evaluation launched from chat appears as a linked expense without counting it again as conversation spend.
