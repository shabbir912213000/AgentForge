# ADR 0096 — Runtime activities, sessions and adapters

**Status** — Accepted. Discussion decisions 137–141 implement the [runner contract](0093-runner-communication.md) and [adapter sequence](0094-initial-coding-runners.md).

## 137 — Bounded execution

Run one bounded segment of an assignment in a Temporal activity. A segment ends at completion, a durable wait, a handoff or a safe time limit. Keep model turns and tool calls inside the runtime with durable operation IDs. Temporal coordinates segments and waits. Keep detailed events in AgentForge. Recover a lost activity from recorded effects and checkpoints before repeating work. Allow [one Temporal attempt](0141-activity-retries.md#374--one-attempt-per-agent-activity) per agent activity.

## 138 — Adapter interfaces

Use a .NET client for Codex App Server over standard input/output and a small TypeScript bridge for the Claude Agent SDK. Both translate into one versioned contract. Run the runner and its bridge [inside the sandbox](0138-external-runner-feasibility.md#369--where-the-runner-runs) and limit the bridge to communication and lifecycle handling. The worker reaches it through the [supervisor](0139-sandbox-supervisor.md). Avoid terminal screen parsing. Test policy enforcement before allowing real project work.

## 139 — Version upgrades

Pin tested runner, adapter and environment versions. Run the common qualification suite on upgrades and require operator promotion. Retain the previous qualified build for recovery where still permitted. Show capabilities per installed version. A new model under the approved model update policy does not silently upgrade the executable. Exclude revoked or incompatible builds.

## 140 — Session isolation

Use one isolated runner session per assignment attempt and implementation phase. Provide only the required evidence and an explicit tool list. Disable runner-created subagents, automatic plugins, repository hooks and extra tool servers by default. A fresh [phase session](0033-implementation-phase-sessions.md) uses the validated handoff. A runner session may resume within a phase only while its authorization and inputs remain valid.

## 141 — Connection qualification

Qualify actual controls on each configured connection. Verify model and effort selection, supported authentication, usage, approvals, data screening and cancellation. Keep credentials in trusted connectors and send model traffic through the [model proxy](0138-external-runner-feasibility.md#368--model-proxy). Run common positive and negative tests against isolated fixtures. Exclude routes where controls cannot be enforced, including unapproved direct model calls or paid fallback. Show the exact failed check.

## Verification

Use the same suite for both external adapters. Exercise denied access, unsupported model settings, exhausted quotas, ambiguous billing, duplicate delivery, lost sessions, interrupted approvals and stale results. The trusted worker holds the policy boundary. Run untrusted runner processes in [isolated workspaces](0097-workspace-environments.md).
