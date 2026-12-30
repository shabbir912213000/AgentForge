# ADR 0108 — Reusable skills

**Status** — Accepted. Discussion decisions 197–202.

## 197 — Skill definitions

Make a skill a versioned, reusable procedure. Store a name, purpose, applicability, instructions, examples, required tools and expected evidence.

Skills can be shared by agents. They have no independent identity, permission grants, dispatch rights or workflow stage. Use a separate specialist when independent judgment or a separate gate is required.

## 198 — Attachment modes

Support three attachment modes. Required for the assigned scope, conditional on explicit rules, or available on request. Let operators attach approved skills per agent and narrow applicability by project, operation, repository and path.

A conditional skill becomes required when its configured rule matches. Show which rule matched. An on-request skill can be selected from an authorized catalog. No unrestricted discovery of executable extensions.

## 199 — Selective loading

Expose only relevant skills to the model. Load required guidance and short descriptions of eligible optional skills. Retrieve full optional instructions only when requested.

Record skill versions and why they were loaded. Reuse compatible instructions within a phase. Re-evaluate scope when repositories change. Avoid injecting every skill into every prompt.

## 200 — Executable operations

Keep executable operations separate from authored skill text. A skill can reference registered tools, approved scripts or command templates through declared parameters.

Check effective permissions and sandbox limits at use time. A skill cannot install itself, create an action grant, add a tool server, trigger another agent or silently execute an embedded script.

## 201 — Compatibility checks

Validate skill combinations before activation and dispatch. Resolve dependencies to explicit versions and reject cycles, incompatible requirements and unmet mandatory prerequisites.

Show which agent, skill and setting conflict. If a required skill is unavailable, hold only affected work. Disclose skipped optional guidance. Do not silently drop required checks to fit a context or cost limit.

## 202 — Portability across runtimes

Use one AgentForge skill library across runtimes. Translate supported instructions and tool references through the runner adapter. Allow import of supported Markdown skill definitions into inactive drafts.

Show unsupported elements and require an explicit mapping for commands and integrations. A runner that cannot enforce a mandatory skill is ineligible. No separate live installations of the same skill in each runner.
