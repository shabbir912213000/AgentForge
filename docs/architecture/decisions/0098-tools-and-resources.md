# ADR 0098 — Tool access, host resources and execution limits

**Status** — Accepted. Discussion decisions 148–153 extend [workspace tools](0090-workspace-tools.md). Resource, output and time limits are configurable starting values.

## 148 — Network access

Restrict network access by destination and purpose. Default to no direct outbound access. Route authorized requests through the Gateway or controlled connectors, including approved package sources. Send model traffic through the [model proxy](0138-external-runner-feasibility.md#368--model-proxy). Deny direct access to host management interfaces, the [console and API](0140-console-session.md), platform databases and unrelated services. Report the blocked purpose and apply the existing action policy.

## 149 — Dependency management

Prefer locked dependency restores and scoped caches. Use approved registries and key caches by trust scope, platform, toolchain and dependency inputs. Build caches in controlled jobs and isolate writable layers. Permit ordinary restores under existing permissions. Treat new dependencies or lockfile changes as reviewable source changes. A cache miss never broadens network access.

## 150 — Shell authorization

Authorize shell operations by their permitted effects. Start with configured command templates, arguments and working directories. Use Ask for permitted exceptions and Deny for prohibited operations. Show the exact operation and scope before approval. Enforce limits on child processes and scripts. Editing a script cannot expand the approval. Recheck changed inputs before execution.

## 151 — Tool output

Keep tool results bounded and inspectable. Start with a 32 KiB excerpt per invocation, explicit truncation and a reference to the sanitized result where retention permits. Support selective retrieval. Preserve exit status, affected revisions and test counts. Missing output cannot count as successful verification. Apply current access restrictions to stored reports.

## 152 — Host capacity

Schedule against host resources as well as stage slots. Start with 1 CPU and 2 GiB RAM for inspection sandboxes, 2 CPUs and 4 GiB for build and test sandboxes. Set disk and process limits per environment and reserve headroom for platform services. Count test services in the request. Queue work when the host lacks room. Report resource exhaustion and adjust the environment explicitly before repeating identical failures.

## 153 — Active execution limits

Use active execution limits by assignment. Keep the accepted Analyzer limit of 10 active minutes per attempt. Start with 30 for Review and QA, and 60 per implementation phase attempt. Set shorter per-command deadlines within the remaining time. Exclude durable waits. On exhaustion preserve partial work and report an incomplete attempt. Keep existing retry, cost and rework limits across switches.

## Consequences

Host limits can delay an assignment even when a [stage slot](0023-capacity-reservations.md) is available. Include each [comparison](0095-engine-comparisons.md) in admission. Verify resource settings on the intended laptop or server and display which constraint caused a wait.
