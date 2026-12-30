# ADR 0102 — Implementation, review, QA and PR handoffs

**Status** — Accepted. Discussion decisions 169–172 extend the [assignment contract](0100-assignment-contracts.md). Consumers require specific evidence and revisions. They must work without optional agents when the workflow permits it.

**Later amendments**

- [0134 A15](0134-architecture-audit-resolutions.md#356--delivery-and-ownership) · On a direct path, the Implementer may show that every requirement is already met. The operator confirms or requests reassessment.

## 169 — Implementer

Implementer provides a plan, phase handoffs and a final change manifest. Link requirement IDs to each repository's baseline, branch, commit, parents and tree ID or immutable patch, dependency order, checks, results and explicitly deferred checks with due phases.

One logical Implementer owns the set. A new phase receives the validated handoff. Identify unchanged repositories and remaining work. If the repository requires signed commits, [sign them before Review or QA](0142-revision-identity.md#377--finalize-and-sign-before-verification). A saved patch alone cannot prove the final change passed mandatory tests.

## 170 — Review Agent

Review Agent reports findings against a specific change set. Record local or published review mode, scope inspected, revision, location, severity, impact, evidence, suggested remedy and coverage gaps. Use stable IDs and mark new, repeated or resolved findings.

Route each finding for [Implementer assessment](0013-finding-assessment.md). Distinguish a complete review with no findings from an incomplete review. Publication of review comments remains separately authorized.

## 171 — QA

QA returns a verification matrix. Map requirements and risks to test cases, exact revision set, environment, expected and observed results, evidence and per-check status. Distinguish passed, failed, blocked, skipped and not run.

A reproducible mismatch can trigger defect assessment. Missing prerequisites trigger [environment recovery](0036-verification-recovery.md). Skips require reasons and cannot count as passes. Record retries and inconsistent observations.

## 172 — PR Agent

The unified PR Agent separates proposed actions from confirmed effects. For each repository and PR include exact source and target revisions, dependencies, intended operation, reasons, required gates and a separate receipt with provider identifiers and outcome.

A prepared action cannot appear as published. Reconcile uncertain operations in the [External Operation Ledger](0042-external-operation-ledger.md). Keep replies, thread resolution and promotion distinct. Merge execution stays deferred.

## Example — a failed check

1. The Implementer returns a change manifest covering an API and a dashboard. Each repository has an exact baseline, change revision and test record. AgentForge validates the handoff.
2. When both are configured, the Review Agent examines the manifest first. QA then verifies the same revisions in a fresh workspace. A reproducible incorrect total is a finding. A missing test database is a missing prerequisite.
3. The Orchestrator routes a defect for assessment in a [rework package](0104-reliable-handoffs.md). A changed revision requires fresh verification. The PR Agent receives eligible revisions and applicable approvals before issuing authorized operations.
4. If QA was explicitly skipped and publication permits that, the PR Agent receives the available evidence and the recorded skip. An absent QA report cannot be interpreted as a pass.
