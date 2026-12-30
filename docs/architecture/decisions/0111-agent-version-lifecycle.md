# ADR 0111 — Agent versions, evaluation and portability

**Status** — Accepted. Discussion decisions 209–214.

**Later amendments**

- [0134 A18](0134-architecture-audit-resolutions.md#358--evaluation-and-promotion) · A change to the model, effort, prompt, skills, contract or tool policy is behavioral and needs the affected safety cases. Untested combinations stay evaluation-only.
- [0144](0144-first-milestone-scope.md) · M1 defines agents in versioned files. Drafts in the console follow in F4.

## 209 — Version states

Use Draft, Active and Retired versions. Editing creates a draft. Activation seals the version and records its author, change summary and dependencies. A retired version remains available for history.

Keep version lifecycle separate from the workflow's Skip and Stop here settings. Prevent new bindings to retired versions. Explicitly revoke unsafe versions when existing runs must stop using them.

## 210 — Run configuration

Pin the effective configuration for each run. Resolve the agent, prompt fragments, skills, contracts, approved model pool and selection policies with the workflow version. Record the actual per-attempt inputs, engine, evidence and settings.

Publishing a revision affects future runs through updated bindings. Existing runs require [explicit migration](0006-workflow-versioning.md). Recheck live restrictions immediately. A snapshot cannot restore revoked access.

## 211 — Evaluation and replay

Support isolated draft testing and replay. Use fictional fixtures or authorized saved inputs. Compare an active version with a draft against the same evidence, environment and engine settings.

Show structured differences, missed requirements, unsafe verdicts, verification, time and cost. Use the [comparison controls](0095-engine-comparisons.md) and blind assessment where useful. Prevent publication or workflow advancement. Flag trials where conditions differ.

## 212 — Activation checks

Require validation before activation. Check templates, contracts, required capabilities, workflows, skill dependencies, conflicts and relevant regression cases. Show affected projects, expected cost impact and missing evidence.

Block incompatible definitions and mandatory safety failures, including unsafe Analyzer verdicts on designated cases. Let the operator review other measured trade-offs. Record a separate promotion decision by the operator. A comparison preference alone never activates a version. Do not require a large benchmark suite for a new advisory specialist without history.

## 213 — Rollback

Roll back through a new activation. Reuse a previously qualified version after checking current compatibility and restrictions. Display the effective differences and let the operator explicitly migrate eligible active runs.

Keep original runs, approvals, costs and results intact. Never silently revert current access controls or software binaries. Suspending an unsafe version is separate from choosing its replacement.

## 214 — Export and import

Export portable definitions and import them as inactive drafts. Package versioned metadata, Markdown instructions, schemas, skill references and fictional fixtures with a dependency list. Show conflicts and missing capabilities before activation.

Exclude credentials, live grants, approval records, ticket history, private memory and deployment-specific bindings. Preview and sanitize authored content before export. Map connections, tool identities, paths and models explicitly on the destination. A separate [state migration](0097-workspace-environments.md) is needed to continue existing runs.
