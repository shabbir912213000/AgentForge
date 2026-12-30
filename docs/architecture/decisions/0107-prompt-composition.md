# ADR 0107 — Effective settings and prompt composition

**Status** — Accepted. Discussion decisions 191–196.

**Later amendments**

- [0134 A18](0134-architecture-audit-resolutions.md#358--evaluation-and-promotion) · A change to the model, effort, prompt, skills, contract or tool policy is behavioral and needs the affected safety cases. Untested combinations stay evaluation-only.
- [0137](0137-untrusted-content.md) · The threat model lists the attacks this guidance must withstand.

## 191 — Configuration precedence

Use explicit overrides for non-permission settings. Apply installation defaults, registered agent version, project override, workflow stage override and authorized one-run override in that order. Show inherited values and allow reset per field.

More specific settings replace only fields open to override. Repository rules apply locally to matching paths. Hard limits and restrictions always apply together. Grants remain directly assigned to the registered agent.

## 192 — Prompt sections

Assemble prompts from named sections. Include role and objective, operation criteria, scoped guidance, selected skills, authorized evidence, open questions and output requirements. Let operators edit guidance and examples and preview the effective instructions.

AgentForge owns identity, permissions, gate checks and required schema. Enforce those in code. Show which source contributed each section and which content was withheld. Keep protected inputs out of diagnostic logs.

## 193 — Conflicting guidance

Resolve conflicts by type. Enforce policy first. Use confirmed requirements for intended behavior, the applicable role contract for required outputs and the most specific applicable convention for implementation details.

Do not treat a later text fragment as automatically authoritative. For competing peer conventions use the best-supported low-risk choice and explain it. Escalate material ambiguity through existing clarification or configuration channels. Block only the affected action when mandatory rules cannot be met together.

## 194 — Repository instructions

Discover configurable guidance files such as AGENTS.md, CLAUDE.md and project guides. Automatically consider ordinary, applicable instructions without an adoption queue. Resolve root guidance before more specific directory guidance, within each repository. Record source, revision, scope and the instructions applied. Cache by revision and scope and reassess affected guidance on change.

Check scope, policy and conflicts deterministically first. Use authorized, budgeted model assistance only for ambiguous meaning. Flag suspect, contradictory or apparently obsolete instructions with evidence and a diff. Withhold the questionable part while continuing unrelated work. Reject prohibited actions regardless of wording. Keep runner auto-loading subject to the same controls.

The operator can accept, ignore, override, mark obsolete or grant a scoped exception where policy permits. Recheck the decision when relevant content changes. Repository text remains untrusted and cannot grant access, authorize an external operation or override a mandatory rule.

## 195 — Template variables

Provide typed template variables and reusable fragments. Allow only declared inputs such as ticket references, affected paths, target revisions and permitted evidence summaries.

Validate missing required values before dispatch. Treat inserted values as data. Do not evaluate arbitrary code, read environment variables or expose secrets through templates. Preview with fictional or authorized examples.

## 196 — Context limits

Budget context by importance. Reserve room for mandatory instructions, active requirements, blocking issues, output contract and response. Load relevant skill details and evidence on demand.

Trim duplicates and optional examples first. Show omissions and retain evidence references. If required context still cannot fit, use an eligible larger configuration or hold the assignment. Never silently truncate a required constraint.
