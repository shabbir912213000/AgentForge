# ADR 0064 — Knowledge graph structure, trust and provenance

**Status** — Accepted. Discussion decisions 76–78 define the first graph in the Knowledge module.

**Later amendments**

- [0134 A17](0134-architecture-audit-resolutions.md#358--evaluation-and-promotion) · Give each trial a frozen starting point and isolate its knowledge changes. Verify discoveries again before operational use.

## 76 — Represent typed relationships

Use PostgreSQL entity and relationship tables for projects, repositories, packages, services, versioned contracts, tickets and documents. Keep file paths as evidence locators until file-level queries justify a separate entity. Share stable identities and attach [revision-specific evidence](0058-revision-aware-knowledge.md) to claims.

| Directed relationship | Meaning |
| --- | --- |
| Project owns or includes a repository | Catalog membership or responsibility |
| Repository references a package | Declared build dependency |
| Repository provides a service or implements a contract | Provider and applicable contract version |
| Service consumes a contract or calls a service | Runtime dependency supported by evidence |
| Ticket affects a repository or cites a document | Scope or supporting evidence |
| Document defines a contract | Specification and applicable version |
| One component must be released before another | Explicit release prerequisite with its own evidence |

Keep build dependencies, runtime calls and release order distinct. A reference alone cannot establish a release prerequisite.

## 77 — Verify the specific claim

Name matches and model inferences are leads for authorized investigation. A current manifest, resolved reference, contract or corroborating source can verify a claim within its scope. The Knowledge module automatically adds verified relationships without an operator verification queue. A lead alone cannot impose a workflow gate.

## 78 — Preserve evidence per observation

Record both endpoints, direction, relationship kind, project scope, repository revisions, applicable versions, path or source locator, observation time, producer and originating run or scan. Keep stable references and compact evidence where permitted. Store large payloads through artifact storage. Link multiple observations to one fact. Repeating a scan must neither duplicate a relationship nor discard independent support.

## Example and trade-off

1. A scanner finds a portal manifest referencing a client package. It records the declared dependency and manifest revision.
2. The Analyzer verifies a call to a service using the client. It adds separate runtime evidence. A similarly named deployment job remains a lead.
3. Future runs can query either relationship under [current permissions](0066-knowledge-access-and-retention.md). More precise claims require more observations, but avoid false delivery dependencies.
