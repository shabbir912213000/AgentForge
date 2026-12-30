# ADR 0065 — Knowledge freshness, traversal and conflict resolution

**Status** — Accepted. Discussion decisions 79–82 extend [progressive enrichment](0057-progressive-repository-discovery.md).

## 79 — Refresh affected facts

Use authorized events, daily incremental catalog reconciliation to catch missed changes and current checks before relying on a material fact. Keep [active ticket monitoring](0046-relevance-based-monitoring.md) responsive between catalog scans. Recheck affected observations when sources change. A failed read leaves freshness unknown. Neither age nor an incomplete scan proves deletion.

## 80 — Discover relevant work in progress

Start with linked tickets, active runs, referenced branches and open PRs touching the same contracts or paths. Supply the source, revision and reason for overlap. Avoid scanning every branch. Potential overlap prompts investigation. Only a verified dependency warrants a [dependency wait](0020-wait-for-merge.md). Remove closed work and deleted branches from active suggestions while preserving permitted historical evidence.

## 81 — Traverse by relevance

Begin with direct neighbors and follow evidence of impact within the applicable time, cost and retrieval limits. Track visited entities and revisions. Stop repeated traversal and report a genuine circular prerequisite to the operator with the affected path. Show skipped sources and gaps when a budget runs out. Hold only decisions that require unavailable evidence.

## 82 — Investigate conflicts before escalation

1. Compare target revisions, scope, contract versions, authority for the claim and freshness. Ask the assigned investigator to recheck the original sources. Different branches may legitimately disagree. Preserve conflicting and superseded observations. Retire a claim from current use only when evidence establishes removal or replacement.
2. If investigation cannot reconcile the evidence, the Orchestrator sends an operator inbox item with the competing claims, sources, affected work, investigation findings and recommended resolution. Hold only dependent conclusions. Continue independent work.
3. The operator can supply a resolution, defer, create a wiki page documenting the conflict, open an issue such as a Jira ticket or ask for clarification through a connected service. Offer external actions only for configured, permitted destinations. Show a draft and require explicit authorization for the selected write through the Access Gateway and [External Operation Ledger](0042-external-operation-ledger.md). The first milestone supports local recording and drafts only.
4. Record any external reference. Creating a page or ticket cannot settle a conflict by itself. When a resolution arrives, refresh evidence, preserve the rationale and [reassess affected work](0007-evidence-and-rework.md).

## Example and trade-off

A specification and the deployed client documentation disagree about a required field. The Analyzer checks that both describe the same version, then inspects the contract. If the mismatch remains, the operator receives both references and can request clarification. Other repositories continue. This targeted investigation adds reads but avoids turning routine discoveries into operator tasks.
