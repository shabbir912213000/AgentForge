# ADR 0130 — Integration development and evidence retrieval

**Status** — Accepted. Discussion decisions 329–334.

**Later amendments**

- [0134 A36](0134-architecture-audit-resolutions.md#355--discovery-evidence-and-clarification) · Accept each validated ticket or page as a complete unit, with its records, cursor and handoffs together.

Use the same [Access Gateway](0074-native-api-first.md) and provider-neutral contracts for fictional scenarios and real connectors. Keep provider-specific filters, authentication and response mapping in adapters. The [read-only pilot](0126-read-only-pilot.md) requires an auditable explanation of every selection and evidence gap.

## 329 — Adapter qualification

Start each adapter with a simulator and a shared contract suite. Follow with a supervised native adapter and explicit qualification. Keep MCP for unsupported capabilities under the same Gateway.

Simulate pagination, unavailable evidence, rate limits, partial responses, revoked access, malformed output and stale revisions. Contract equivalence reduces surprises. Only live checks establish actual access and behavior.

## 330 — First integrations

Use Jira as the first tracker pilot and a read-only Git repository adapter for code evidence. Keep the tracker deployment type and Git host configurable. Qualify the first Git-host metadata adapter against the pilot's actual provider.

Tracker-specific queries and authentication belong in the adapter. Start with exact target revisions and file reads. Add PR history through the provider adapter. Report unavailable history and use configured targets where possible.

## 331 — Access checks

Route reads through the Access Gateway from S2. Use the operator connection with independent per-agent action settings. Enforce resource access and provider data permission before sending evidence to a model.

A permitted read cannot authorize sharing. Test denial, expiry, revocation on resume and restricted derived summaries. Keep credentials in trusted connectors and exclude sensitive content from diagnostic paths.

## 332 — Incremental discovery

Make discovery deterministic and incremental. Start with explicit filters, stable provider IDs, revision checks and manual start. [Follow-up F1](0144-first-milestone-scope.md#follow-up-work) adds overlapping schedules and one catch-up scan per enabled schedule after sleep.

Keep selection and exclusion reasons. Persist progress across partial scans. A changed active ticket causes reassessment of affected evidence. No model calls for routine discovery or monitoring.

## 333 — Initial knowledge graph

Build the Knowledge module around evidence needed by one analysis. Store explicit project mappings, repository relationships, target revisions, contract dependencies, citations and freshness in PostgreSQL.

Exercise a two-repository change, missing mappings, a feature branch ahead of its target and an unreadable source. Follow [scope and target rules](0063-repository-scope-and-targets.md). Defer full indexing and dedicated graph infrastructure.

## 334 — Evidence coverage

Use staged evidence retrieval with a visible coverage report. Start with supplied context and follow relevant authorized comments, links, documents, attachments and code as needed.

Label checked, unavailable, unsupported and omitted sources with reasons. Use safe extractors. Apply ordinary scoped repository guidance and flag problematic instructions. A missing mandatory prerequisite must never turn into a positive verdict.
