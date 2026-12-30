# ADR 0138 — External runners need a model proxy and a feasibility check

**Status** — Accepted. Discussion decisions 368–370 refine [runtime adapters](0096-runtime-segments-and-adapters.md) and the [runner sequence](0094-initial-coding-runners.md). The proxy's exact form depends on the feasibility check.

[Eligibility](0089-hybrid-agent-execution.md#handoff-and-recovery) requires AgentForge to screen data, reserve spending and keep credentials out of the sandbox for every model call. A coding runner makes its own calls from inside that sandbox. Without a controlled path for those calls, neither planned runner can qualify.

## 368 — Model proxy

Route all model traffic from a sandbox through a **model proxy** that belongs to the trusted runtime. The sandbox can reach no other model endpoint.

1. The worker issues a short-lived token bound to one attempt. The runner sends that token instead of a provider credential.
2. The proxy checks the attempt, permitted model, [data policy](0076-model-provider-data-permissions.md) and [spending reservation](0082-model-call-reservations.md). It adds the provider credential only after these pass.
3. It records usage against the attempt and stops accepting the token when the attempt ends or loses ownership.

Anthropic [documents this proxy pattern](https://code.claude.com/docs/en/agent-sdk/secure-deployment) for keeping keys outside an agent's environment. The Codex documentation describes a [custom provider address](https://learn.chatgpt.com/docs/config-file/config-advanced).

## 369 — Where the runner runs

Run the external runner **and its bridge** inside the sandbox. The Claude Agent SDK [starts a separate CLI process](https://code.claude.com/docs/en/agent-sdk/hosting) from wherever the bridge runs. A bridge beside the trusted worker would start that process outside the sandbox and break the [worker boundary](0097-workspace-environments.md#142--worker-boundary).

The worker exchanges contract messages with the bridge through the input and output streams supplied by the [sandbox supervisor](0139-sandbox-supervisor.md). Treat every message from the bridge as untrusted. This applies to both the Codex and Claude adapters.

## 370 — Feasibility check before planning M2

Test both runners in a throwaway environment before writing the M2 backlog. Use a fictional repository, an agreed spending cap and no project data.

| Question | Known on 30 December 2026 |
| --- | --- |
| Which sign-in and billing route is permitted? | Anthropic [does not let third-party products offer claude.ai login or its rate limits](https://code.claude.com/docs/en/agent-sdk/overview) without prior approval. Plan on an API key for Claude Code. The default [Included usage only](0085-model-entitlements.md) policy then excludes it until the operator permits paid usage. |
| Does Codex accept a custom provider address with a ChatGPT login? | Not established. The documentation found shows API keys. Treat the entitlement as **Unknown**. |
| Does any credential remain in the sandbox? | Codex [can cache its login on disk](https://learn.chatgpt.com/docs/auth). A route that needs this inside the sandbox is ineligible. |
| Does all model traffic pass through the proxy? | Untested. Block every other destination and confirm that no other request succeeds. |
| Can a call be refused before it is sent when the reservation fails? | Untested. |
| Do cancellation, approval waits and usage reporting work through the bridge? | Untested. |

Record each runner as eligible, eligible with a paid policy or ineligible, with the evidence. If neither qualifies, M2 needs a native coding Implementer. Estimate that work before committing to M2. Do not relax the eligibility rules to make a runner fit.

## Trade-off

The proxy is another component to secure, and provider updates can break it. It gives both runners and any later one the same data, credential and spending controls.
