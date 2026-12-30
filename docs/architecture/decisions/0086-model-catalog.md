# ADR 0086 — Hosted model discovery and replacement

**Status** — Accepted. Discussion decisions 119–120. Support OpenAI and Anthropic through provider-neutral adapters. M1 uses [one provider and one pinned model](0144-first-milestone-scope.md#383--one-pinned-model-in-m1). Discovery of releases, the second provider and automatic replacement follow in F5. Operators can connect either or both and add other supported providers later.

**Later amendments**

- [0134 A02](0134-architecture-audit-resolutions.md#354--authority-and-intervention) · Run this background read under its own registered identity with explicit grants. It never inherits operator access.
- [0134 A34](0134-architecture-audit-resolutions.md#358--evaluation-and-promotion) · Repeat high-risk cases for every configuration before admitting it, including fallbacks.

## 119 — Discover models on selected connections

The console lets the operator select providers and connections, model families, release channels, update policy, [billing policy](0085-model-entitlements.md), reasoning effort and refresh interval. Start with stable releases, previews off, all eligible families within the selected scope, automatic effort and a 24-hour refresh interval. Allow an on-demand refresh.

A scheduled activity asks each selected adapter for available models. Keep provider, connection, model ID, family, version where exposed, release channel, lifecycle, capabilities, supported settings, applicable prices and data policy references. Prefer stable version identifiers. Flag moving aliases and requalify material changes. A failed discovery request leaves the last catalog visible with a warning. Verify current restrictions before dispatch.

Discovery populates the selector. Only candidates within the operator's approved agent and project scope can enter the active pool. Show why excluded or pending models cannot run.

## 120 — Replace within a family

| Policy | Effect on future runs |
| --- | --- |
| Pinned | Keep the chosen version while eligible. Show loss of access or retirement. |
| **Automatic qualified** — default | Promote the latest eligible successor that passes qualification. |
| Manual approval | Present qualified replacements and wait for the operator to approve the change. |

Identify a successor using provider-specific family and release information. If the relationship is unclear, keep the candidate pending. A new flagship in another family cannot displace an economical model solely by being newer.

1. Check release filters, account entitlement, capabilities, context capacity, data policy, applicable prices and spending constraints. Match [benchmark evidence](0087-model-benchmarks.md) to the version and effort. Defer automatic promotion while required evidence is missing.
2. Apply agent-specific qualification. For the Analyzer, compare representative cases at the same evidence revisions under the [existing safety and regression checks](0062-analyzer-execution.md). A higher general score cannot excuse an unsafe result.
3. On promotion publish a new version of the approved pool for future runs. Remove the superseded entry from active selection for that family and scope. Retain the old version, evidence and decisions for audit.
4. Existing runs keep their [versioned selection policy and pool](0077-intelligent-model-selection.md) unless explicitly [migrated](0006-workflow-versioning.md). Apply revocations immediately. If a version disappears, use another eligible member of that run's pool or pause. Never add its successor silently.

## Example

While a run waits for clarification, a provider releases a new version of its standard family. The catalog discovers it, but its measured configuration is missing. The previous eligible version remains active. Once the successor qualifies, new runs use the revised pool. The waiting run retains its original pool, and the provider's economy family remains independently selectable.

Automatic replacement reduces maintenance at the cost of recurring qualification work and a possible delay between release and adoption.
