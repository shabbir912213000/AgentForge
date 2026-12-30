# ADR 0029 — Per-ticket pipeline recommendations

**Status** — Accepted for observation only. The operator retains the decision about any future use of generated pipelines for execution. The review interface and evaluation method below are proposed.

## Decision

For each ticket routed to a delivery workflow, the [Orchestrator](0028-centralized-orchestration.md) selects an existing workflow as usual and also suggests the agent pipeline it considers most effective for that ticket. A pipeline describes the agents, their order, which steps could run together and any conditions for invoking them. The suggestion can match the chosen workflow or describe a different combination of permitted agents.

The selected workflow and its [authorized routing rules](0005-orchestration-policy.md) govern execution. The recommendation has no dispatch authority. It cannot change the workflow, invoke suggested stages, create a second delivery run, bypass a gate or authorize an external action. A recommendation failure leaves the selected workflow free to proceed.

## Handoff and evidence

1. At selection, [prepare independent recommendation inputs](0030-independent-recommendations.md) from the ticket revision, available evidence, agent capabilities and applicable restrictions. Store the selected workflow and version separately for the operator's comparison.
2. The Orchestrator can delegate the assessment to an authorized specialist. Validate the proposed steps against available agents, access, required gates and budgets. Distinguish optional stages from explicit prohibitions. Flag infeasible proposals and missing evidence. Record a reason if no useful recommendation can be produced.
3. Save the proposed pipeline, rationale, assumptions, expected benefits and risks, evidence references and producing configuration. Keep the original recommendation when inputs change. Link any new recommendation to the new decision and revision. Repeated discovery of an unchanged ticket must not multiply comparisons.
4. Record the stages that actually ran, deviations, waits, findings, verification, rework, elapsed time and cost. Track recommendation overhead separately. The operator can compare all three records in the console and revisit earlier judgments.

## Proposed console comparison

An assigned bug changes a shared pricing contract. Discovery and any initial assessment are already complete. The delivery workflow permits an optional local review and requires QA.

| View | Delivery stages |
| --- | --- |
| Selected Bug workflow | Implementation Analyzer → Implementer → QA |
| Suggested pipeline | Implementation Analyzer → Implementer → Local Review → QA |
| Actual execution | Implementation Analyzer → Implementer → QA → Implementer correction → QA |

The recommendation cites two consumers of the contract and suggests reviewing compatibility before QA. QA subsequently finds a broken consumer. The operator can judge whether an earlier review would likely have helped. The observed QA finding cannot establish that the suggested review would have caught it or saved time.

Let the operator mark **Prefer suggestion**, **Prefer configured workflow**, **Equivalent** or **Insufficient evidence**, with an optional note. Show reviewed and unreviewed counts, missing or invalid recommendations, and judgments by workflow, ticket type and time period. Keep equivalent plans visible. Separate measured execution outcomes from estimated outcomes for the unexecuted alternative.

## Consequences and future authority

This comparison adds assessment cost and operator review time. It lets the operator judge which plans fit different kinds of tickets without running competing implementations. A favorable rating, elapsed observation period or aggregate score cannot change execution policy. Retaining, disabling or replacing predefined workflows remains a separate, explicit operator decision. Any future generated execution plan would still need enforceable permissions, gates, limits and a versioned audit record.
