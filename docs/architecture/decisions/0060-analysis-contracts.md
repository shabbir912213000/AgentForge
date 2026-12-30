# ADR 0060 — Evidence retrieval and analysis contracts

**Status** — Accepted. Discussion decisions 63–65 define the Analyzer handoff under [structured agent outputs](0044-structured-agent-outputs.md).

## 63 — Collect evidence in stages

1. The Orchestrator supplies the selected ticket revision, policy, [repository baselines](0063-repository-scope-and-targets.md) and prior accepted evidence. The Analyzer starts with the description, acceptance criteria, relevant discussion and linked metadata.
2. Follow relevant parent, child, dependency, document, attachment and code references through [authorized retrieval](0011-agent-context.md). Use supported safe extractors. Never execute attachment content. Record omitted, denied or unreadable sources and their likely impact.
3. Use explicit requirements and confirmed changes to establish intent. Inspect the assigned code revision for current behavior. Investigate discrepancies before [asking for clarification](0059-analyzer-readiness.md) or [escalating a knowledge conflict](0065-knowledge-freshness.md).

Selective retrieval saves reads but can miss evidence. The report must distinguish a confirmed absence from a failed lookup.

## 64 — Validate the structured result

| Required information | Purpose |
| --- | --- |
| Input references and revisions, effective policy and producing configuration | Reproduce what the Analyzer evaluated. |
| Stable finding IDs, requirement assessments, repository roles, evidence references and gaps | Connect each conclusion to current behavior and its supporting sources. |
| Assumptions, options, rationale and consequences | Explain how the Analyzer resolved ambiguity. |
| Questions with IDs, blockers, recovery actions, one [overall verdict](0101-discovery-and-assessment-contracts.md) | Let the Orchestrator route a result without interpreting prose. |
| Remaining changes and verification guidance | Inform the Implementer, who still owns the implementation plan. |

Use a versioned, language-independent schema with explicit empty collections where appropriate. Reject `ReadyForImplementation` without remaining work or with a blocking question, `NeedsClarification` without an actionable question or `Blocked` without a missing prerequisite and recovery action. Reject `NoImplementationRequired` unless every applicable requirement is verified on the target and no unresolved prerequisite or product decision remains. Validate freshness and references before [accepting a result](0041-controlled-result-acceptance.md).

## 65 — Check consumers before dispatch

Each consumer declares supported schema versions, required evidence and supported conversions. Validate required paths when activating a workflow. Reject a configuration that requires a current Analyzer result while disabling its only producer. A [direct implementation workflow](0003-core-delivery-agents.md) needs no Analyzer artifact. Skipped and failed attempts cannot satisfy a gate.

At handoff, reuse compatible artifacts. Test explicit conversions against valid, invalid and missing-field examples. Preserve the original and validate the derived result. If meaning would be lost, [regenerate from authorized evidence](0043-artifact-compatibility.md) or hold the dependent step when regeneration is unavailable.

For example, a legacy report without repository revisions cannot support a current baseline check by inventing those revisions during conversion. Regenerating it costs an extra analysis but preserves the gate's meaning. Exact field names and provider mappings remain implementation details.
