# ADR 0109 — Agent memory and feedback

**Status** — Accepted. Discussion decisions 203–207.

**Later amendments**

- [0134 A17](0134-architecture-audit-resolutions.md#358--evaluation-and-promotion) · Give each trial a frozen starting point and isolate its knowledge changes. Verify discoveries again before operational use.

## 203 — Information lifetimes

Keep four kinds of information separate. Current session context, durable ticket handoffs, verified project knowledge and approved behavioral guidance each have different owners and lifetimes.

Use [checkpoint recovery](0018-hybrid-checkpointing.md) inside a phase and [fresh sessions](0033-implementation-phase-sessions.md) across phases. Preserve permitted evidence and decisions. Do not turn raw conversations or private reasoning into permanent memory.

## 204 — Project boundaries

Default to project-local reuse. Share authorized facts within the project, scope behavioral guidance by agent and repository where relevant, and keep ticket-specific exceptions on that ticket.

Every read rechecks current access and provider data permissions. No automatic transfer of ticket content or private examples between projects. Allow explicit publication of sanitized, reusable guidance to the installation library.

## 205 — Verified facts

Allow automatic learning of verified facts. Keep evidence-backed repository relationships, commands verified against a revision and contract dependencies in the existing knowledge graph.

Store sources, revisions and the conditions under which a fact held. Recheck when relevant inputs change. A successful command is evidence about a build and cannot grant permission to run it. Continue automatic enrichment without a human verification queue.

## 206 — Feedback and corrections

Distinguish one-time feedback from a lasting rule. Offer feedback only, apply to this ticket, or propose reusable guidance. Show target scope, proposed wording, supporting examples and affected agents before promotion.

Feedback alone does not change behavior. A ticket correction follows existing reassessment rules. Lasting changes require a version activated by the operator, including those drafted by the [Self-healing Agent](0110-self-healing.md). Never learn a permanent business rule automatically from a single correction.

## 207 — Retrieval and expiry

Retrieve by relevance, freshness and permission. Start with project, repository, operation, path, revision and stable requirement links in PostgreSQL. Record what was used and why.

Expire or supersede stale entries and allow the operator to inspect, correct, disable or remove reusable content subject to retention rules. Preserve permitted audit history. Investigate conflicting facts before escalating unresolved conflicts.
