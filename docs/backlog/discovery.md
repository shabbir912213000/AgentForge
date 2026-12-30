# M1 · Manual discovery and evidence

[Development backlog](README.md) · [Previous — First run and access](foundation.md) · [Next — Analysis and intervention](analysis.md)

## S3 · Manual discovery

**Goal** — Explain how five observed tickets became three independent assignments. Apply [incremental discovery](../architecture/decisions/0045-incremental-discovery.md), [Finder contracts](../architecture/decisions/0101-discovery-and-assessment-contracts.md#165--issue-finder) and [A06, A32, A36 and A40](../architecture/decisions/0134-architecture-audit-resolutions.md#355--discovery-evidence-and-clarification).

### S3.1 · Preview the assigned-ticket filter

**Needs** — S2.6 and T.2 with Continue.

- Let the operator edit and preview criteria against a simulated tracker through the Gateway. Version the criteria. Return only authorized candidate fields, stable IDs, revisions, per-ticket reasons, page position and completeness. Keep query syntax and authentication in the adapter.
- **Accept** when five fictional tickets produce A, B and C eligible, D outside the assignment filter and E completed. Show reasons only for observed records. Audit preview reads. Compare before and after to prove no production cursor, deduplication entry, ticket run, analysis or model request.
- **Defer** the live Jira route to S8. Never widen a live query for fixture counts.

### S3.2 · Resume a partially completed manual scan

**Needs** — S3.1.

- Run a short Temporal workflow on an explicit manual command. Invoke Issue Finder deterministically. Commit each validated page or ticket with its revisions, safe cursor and next decisions in one transaction. Return those decisions from the activity. Deliver cross-workflow signals with stable IDs under [ADR 0141](../architecture/decisions/0141-activity-retries.md).
- **Accept** when a malformed page, rate limit, revoked grant or provider outage leaves the parent incomplete with earlier records usable. Crash on both sides of commit and before notification. Resume at the safe cursor, handle duplicates and mark complete only at exhaustion. A failed scan cannot imply an empty result.
- **Defer** scheduled scans, catch-up and webhooks. Exercise the receiving end with a fixture until S3.3.

### S3.3 · Select a workflow and claim each ticket once

**Needs** — S3.2.

- Bind independent ticket runs to a versioned Predefined workflow. Start with Standard. Add Bug and Emergency through configuration, show matching rules, priority and exclusions. Reject an Analyzer prerequisite without a producer. Enforce Stop here at implementation even on an attempted configuration override.
- Apply the [tie rule](../architecture/decisions/0145-pilot-delivery.md#385--equal-workflow-priority) after exclusions. In Operations show one durable hold for tied eligible leaders and a one-time selection control. Race two choices, change a candidate version and rescan after a priority correction. Verify a single owner, rejection of stale choices, no reserved slot during the hold and no displacement of an existing owner.
- Exercise [rediscovery after completion](../architecture/decisions/0145-pilot-delivery.md#386--rediscovery-after-a-ready-stop) with a fixture representing a prior ready stop. Race two scans of the same relevant edit. Claim one linked successor, retain the predecessor and share lifetime spend. S5.6 repeats this with an actual accepted result.
- Use verified tracker instance and immutable ticket ID for exclusive ownership and lifetime cost identity. Keep project-specific discovery and evidence separate. Show why a duplicate was suppressed without exposing the other project.
- **Accept** when two overlapping manual starts, a later unchanged scan and two connections to one instance converge on one active assignment per eligible ticket. Same display key on different instances stays separate. Hold uncertain aliases and unresolved ties for first place. Waiting C cannot block a new scan. No implementation handler is reachable.
- **Defer** [pipeline recommendations](milestones.md#accepted-behavior-without-an-m1-item), active delivery takeover and workflow migrations.

### S3.4 · Recheck eligibility and honor cancellation

**Needs** — S3.3.

- Distinguish entry filters from continuing conditions. Refresh assignment and open status by stable ID by default at affected gates and resume. Show eligibility reason, current owner and actions in Operations. Persist [cancellation exclusions](../architecture/decisions/0025-rediscovery-after-cancellation.md) by workflow and selected release condition. List active exclusions with a control to lift each one.
- **Accept** when a disappearing search result triggers verification, reassignment during a wait holds the run and uncertainty cannot authorize progress. Cancel, restart and rescan. The default exclusion survives until manual re-enable and leaves other workflows' eligibility rules intact. Exercise the date and current-run-only choices. If **Until requirements change** has no confirmed change to verify, keep the exclusion and show what is missing. Late commands cannot revive cancelled work.
- **Defer** active Analyzer termination to S6 and published PR handling to M4.

## S4 · Revision-specific evidence

**Goal** — An operator can trace one requirement through a provider and its consumer, inspect missing evidence and see exactly which conclusions a revision change invalidates. Start with [staged retrieval](../architecture/decisions/0060-analysis-contracts.md#63--collect-evidence-in-stages) and [simulated adapters](../architecture/decisions/0130-integration-development.md).

### S4.1 · Resolve repository scope and exact targets

**Needs** — S3.4.

- Have Projects own mappings by connection and stable repository ID. Show rename aliases and inclusion or exclusion reasons. Enforce [scope and target precedence](../architecture/decisions/0063-repository-scope-and-targets.md). Resolve authorized override, saved default or supported inference from permitted history. Request guidance on ambiguity. Offer This time only and Set as default with impact preview.
- **Accept** when Portal and Orders resolve independently to exact revisions and a one-ticket override leaves the next ticket unchanged. Hold conflicting mappings, forbidden choices and unavailable required branches. A missing history source does not invalidate an explicit usable target. A graph suggestion grants no access.
- **Defer** checkout, execution and branch modification. Use read-only Git and metadata simulators.

### S4.2 · Store evidence without losing it to cleanup

**Needs** — S3.4.

- Implement [portable immutable storage](../architecture/decisions/0120-storage-retention.md) on persistent disk. Stage, pin, verify size and checksum, finalize and adopt references. Serialize acceptance, backup pins and deletion claims in PostgreSQL. Keep file operations outside transactions. Provide a retention preview and audited cleanup.
- **Accept** when publication stalled past the grace period survives concurrent cleanup and backup. Reject adoption after a deletion claim. Crash between finalization and adoption, reconcile pins and reverify. Missing or corrupt payloads block dependent acceptance. Required deletion removes derived copies and records a durable gap.
- **Defer** alternative storage backends. S8 proves recovery of the entire installation.

### S4.3 · Collect and display coverage for one requirement

**Needs** — S4.1 and S4.2.

- Start with ticket fields, criteria, discussion and linked metadata. Follow relevant parents, children, dependencies, documents, attachment metadata and safely extractable content, tests and exact file revisions under current per-source access. Capture retrieval time, revision, locator, scope, producing operation and impact of gaps.
- **Accept** when a reader can open an authorized citation at the recorded revision and distinguish confirmed absence from denied, unavailable, unsupported and omitted sources. Exercise partial responses, malicious markup, an instruction in an attachment and an arbitrary URL. Execute nothing, fetch no unsolicited URL and render inert text. Flag instructions with a protected source and quote under [ADR 0137](../architecture/decisions/0137-untrusted-content.md).
- **Defer** unsupported extractors and bulk ingestion. Report their coverage gaps explicitly.

### S4.4 · Trace a contract from Orders to Portal

**Needs** — S4.3.

- Build the first [typed relationships](../architecture/decisions/0064-graph-structure-and-evidence.md) in PostgreSQL. Use lightweight authorized manifest reads and on-demand investigation. Distinguish declared reference, verified consumption, contract version and release prerequisite. Link each observation to precise evidence and a repository role.
- **Accept** when the operator can trace a ticket to an Orders contract and its Portal consumer, review the release order and distinguish a suggestion from a verified fact. A feature-branch implementation cannot establish target behavior. Prove cached searches, neighbors and summaries observe S2 project and revocation rules.
- **Defer** whole-repository indexing, specialized graph stores and vector search.

### S4.5 · Refresh only the evidence affected by a change

**Needs** — S4.4.

- Track the [sources a run relies on](../architecture/decisions/0046-relevance-based-monitoring.md). Compare independent revisions on refresh, including while waiting. Expose the reason for each relationship and let the operator add a source. Preserve prior observations and mark affected claims and decisions stale before reuse. Reauthorize derived reads and escalate unresolved conflicts with their evidence.
- Check active and waiting tickets periodically under the registered monitoring identity. Run these checks in a short recurring workflow, apart from the discovery schedules in F1. Signal the ticket workflow only on a relevant change and [record unchanged observations outside its history](../architecture/decisions/0134-architecture-audit-resolutions.md#353--durable-execution-and-module-ownership). Follow the [monitoring lifecycle](../architecture/decisions/0047-monitoring-lifecycle.md) and end at workflow completion in M1.
- Apply the [five-minute starting interval](../architecture/decisions/0145-pilot-delivery.md#387--monitoring-cadence) per connection. With a controlled clock, override it, throttle one connection and restart after missed intervals. Expect a single due check per source, no overlapping reads and no delay to unrelated connections. Show last success, delay and next check in Health. A change immediately before a gate still requires a fresh check.
- **Accept** when a changed Orders target or linked document with an unchanged ticket invalidates dependent claims, while an unrelated Portal observation stays current. Detect an edit during a wait without a new scan or a restart. Repeated unchanged checks add nothing to the ticket's workflow history. Handle unknown revisions conservatively. A revoked source disappears from views and derived summaries. Late old data cannot restore freshness. Routine checks use no model calls.
- **Defer** broad background enrichment and scheduled discovery. S5 exercises acceptance racing a source change.
