# ADR 0001 — Best-effort implementation readiness

**Status** — Accepted for workflows using the optional Implementation Analyzer. [ADR 0003](0003-core-delivery-agents.md) defines the direct implementation path.

**Later amendments**

- [0143](0143-evidence-thresholds.md) · A ready verdict waits for operator approval before implementation starts.

## Decision

By default, the Implementation Analyzer makes an informed choice when a requirement leaves room for judgment and a wrong choice would have little impact on the product or business. This includes user-visible behavior. The Analyzer may recommend `ReadyForImplementation` even when relevant evidence is incomplete or another answer could improve the result.

Use available evidence first. Respect explicit requirements, access rules and project policies. Distinguish confirmed facts from assumptions. A failed lookup leaves a gap in the evidence.

For an unresolved choice, explain what is unknown, which option the agent chose, why it preferred that option and what happens if it guessed wrong. Include the explanation with the analysis so the operator and downstream agents can see it. A low-risk assumption requires no separate clarification or sign-off.

## Example

An operator requests an export of filtered orders. The page shows 10 of 50 matches. All 50 are authorized for export. The ticket leaves pagination unspecified.

> **ReadyForImplementation** — I chose all 50 matching orders. The filter describes the requested set, and exporting only the visible 10 would require five exports to collect it. If the user wanted just the current page, the file contains 40 extra authorized rows and the scope is easy to change. Verify that every matching order appears once and no excluded order appears.

If the same ambiguity applies to **refunding** orders, choosing all 50 could move money for 40 unintended orders. If available evidence cannot resolve that decision, return `NeedsClarification` and ask which orders qualify. If the agent cannot determine which orders the user may export because it lacks access to a required policy, return `Blocked` and identify the missing access.

## Consequences

The workflow avoids interrupting people for minor choices. Some assumptions will lead to rework. Recording the alternative and likely impact makes those choices reviewable and gives the next agent a concrete behavior to verify. Reassess the decision when new evidence contradicts an assumption.

The [workflow gates](../overview.md) still apply. A failed analysis produces no verdict. When the Analyzer is a gate, only an accepted, current `ReadyForImplementation` satisfies it. Implementation remains disabled in the first milestone.

## Policy and verdicts

[ADR 0059](0059-analyzer-readiness.md) defines all three readiness policies, how to investigate solutions before asking, verdict precedence and the operator check for already completed work. [Stage progression](0002-stage-progression.md) controls what happens after acceptance.
