# Autonomous development readiness

[Audit home](README.md) · [Milestone gates](implementation-readiness.md) · [A38](findings.md#a38) · [A39](findings.md#a39)

**At audit time** this protocol had no implementation or rehearsal. [Decision 361](../../architecture/decisions/0134-architecture-audit-resolutions.md#361--milestone-evidence-and-autonomous-development) adopted it for development. See the [local S2 coordinator and rehearsal](../../development-loop.md) and [remaining M1 charter](../../m1-execution.md). The original diagram below shows the serial flow. For remaining M1 work, isolated drafts can start against reviewed interfaces. Consolidation requires accepted prerequisites. Review and QA examine the same frozen group concurrently. Both must pass before verification. Each member retains its own acceptance evidence. The product’s future Temporal runtime cannot be a prerequisite for building its own first slice.

## Minimum inputs before the first autonomous claim

| Proposed local record | Minimum contents and owner |
|---|---|
| Source manifest | Architecture owner records accepted and superseded sources, content fingerprints, precedence, outstanding decisions and authorized snapshot location. Include approved untracked inputs. The coordinator verifies availability before every fresh assignment. |
| Development charter | Operator defines scope, branch and integration rules, allowed commands, resource ceilings, data handling, available credentials, actions requiring separate approval, expiry, pause and emergency stop. A statement of intent grants no execution authority. |
| Dependency and conflict map | Planner names milestone, prerequisites, allowed files and interfaces, shared migrations and lockfiles, expected contract effects, observable acceptance, negative cases and deferred work. Keep one canonical item ID across retries. |
| Reproducible check catalog | Maintainer records pinned versions, working directory, fixture identity and reset, required commands, exit meanings, timeout, environment, evidence format and diagnostics. Distinguish simulated, supervised live and release checks. |
| Milestone manifest | Operator and reviewer freeze required item IDs and versions, integration baseline, mandatory checks, allowed exclusions, qualification scope and measurable exits. Start from the [slice and milestone gates](implementation-readiness.md). A changed requirement invalidates dependent evidence. |

Prepare those records when authorized. Keep task content local by default. A clean clone or new worktree is usable only after the same approved inputs are available. Avoid relying on conversation history or a remote issue tracker for recovery.

## Smallest useful persistent state

Use one local transactional store with uniqueness constraints and a protected evidence directory. A single coordinator is enough initially. Keep append-only transition history and a current projection in the same transaction. Use a restorable backup. Do not rely on an overwritten Markdown checklist for mutual exclusion.

- **Claim** — item ID and version, milestone, prerequisite receipts, source manifest, baseline, work scope, branch or isolated checkout, owner, attempt generation, last heartbeat, authority and state revision.
- **Candidate** — immutable tree or patch with base, dependency versions, changed files, contract changes, decisions, outstanding risks, measured cost and test environment. Record unrelated local edits separately. Never infer ownership from a branch name.
- **Evidence** — check ID and version, exact candidate, environment, reviewer identity and role, input references, command, start/end, exit, counts, exclusions, safe logs and immutable artifact references. Record disagreement and disposition per finding.
- **Progress** — remaining correction and infrastructure allowances, unresolved operations, wait type, next permissible step, wake condition and completion receipt. External operations have separate intent, authorization and confirmed remote outcomes. Keep sensitive data and private reasoning out of handoffs.

## Proposed control flow

```mermaid
flowchart TD
    Load[Verify inputs and reconcile ownership] --> Claim[Atomically claim eligible work]
    Claim --> Build[Fresh implementer prepares candidate and tests]
    Build --> Review[Independent review of fixed candidate]
    Review -->|Review clear| QA[Independent QA in clean environment]
    Review -->|Actionable finding| Limit{Allowance remains}
    QA -->|Defect| Limit
    Limit -->|Yes| Repair[Fresh correction with finding evidence]
    Repair --> Review
    Limit -->|No| Hold[Persist scoped wait and release capacity]
    QA -->|Required checks pass| Verify[Verify receipts and integration baseline]
    Verify -->|Stale| Load
    Verify -->|Current| Record[Commit verified state once]
    Record --> Gate{Integrated scope and milestone gates met}
    Gate -->|More eligible work| Claim
    Gate -->|Approved next scope| Advance[Record next milestone once]
    Advance --> Load
    Gate -->|Missing evidence or authority| Hold
    Hold -->|Condition resolved| Load
```

1. **Reconcile before dispatch.** Compare current source and Git state with the durable manifest. A conditional claim checks the expected revision, satisfied prerequisites, no overlapping writer and remaining authority. Protect shared contracts, generated types, migration history and dependency locks as conflict scopes. Independent items may proceed. Never assign two writers to the same item.
2. **Provide fresh context.** Supply the objective, relevant governing sections, accepted decisions, baseline, constraints, allowed scope, reproduction commands, prior findings and expected outputs. Keep reviewer and QA sessions independent. Give QA the requirements and exact candidate with a clean environment. Do not import the implementer’s confidence as evidence.
3. **Check the change.** Implementer provides revision and unit evidence. Reviewer checks requirements, security, architecture boundaries, failure paths and drift. QA exercises the exact reviewed change through the public boundary, including negative and recovery cases. A verifier reconciles the artifacts and reruns decisive checks. No agent may approve its own work.
4. **Bound remediation.** Suggested initial coordinator policy is two safe infrastructure retries per operation and three correction rounds per item, independent of the product’s delivery counters. Reproduce defects, group compatible fixes, preserve each ID and reassess disagreements once. A changed tree requires fresh review, QA and verification. Repeated identical failures without new evidence, exhausted budgets or unresolved product choices produce a targeted wait. A retry, restart or branch rename cannot reset counters.
5. **Accept once.** In a conditional transition verify the active generation, current requirements, dependencies, candidate, check catalog and independent receipts. Missing, skipped, interrupted, stale or untrusted required evidence blocks acceptance. Preserve rejected results. A summary, green icon or worker exit cannot substitute for evidence.
6. **Integrate under separate authority.** Use a feature branch from the verified target with no target upstream. Check destination and privacy before any authorized push. Integrate through reviewed PRs. Recheck the actual integrated revision and rerun affected checks on movement or conflict. Keep locally verified, integrated, milestone-qualified and released distinct. Never mark an item complete while required integration or verification is pending.
7. **Advance automatically within authorized scope.** Aggregate required receipts against one current milestone manifest and integrated baseline. In one transaction close the satisfied milestone and record a unique next-milestone intent. Restart can redeliver that intent once logically. Automatically select eligible work for the next authorized milestone without routine confirmation. A missing live qualification, approval or spend authorization holds only dependent work. After M7 record terminal completion. Advancement never enables a new production permission.

## Interruption and drift drills

| Where control is lost | Replacement coordinator must demonstrate |
|---|---|
| Claim made but process unconfirmed | Inspect supervisor state. Fence the prior generation and prove termination or isolation before reuse. A timeout alone cannot authorize a writer. |
| Edits saved without handoff | Inspect workspace and baseline without resetting unrelated work. Preserve the diff. Reconstruct ownership or quarantine conflicting changes. Re-run interrupted checks. |
| Tests finished but acceptance missing | Validate saved candidate, receipts and artifacts. Reuse only complete matching evidence. Re-execute missing checks, reject late reports and record one transition. |
| Publication or integration response lost | Read authorized provider state and reconcile exact intent. Hold ambiguity. Do not retry from a missing local receipt or empty search. |
| Architecture or dependency changes mid-item | Diff the source manifest and affected contracts. Reopen dependent work, preserve previous decisions and require review before changing accepted design. Add a regression for recurring drift. |
| Milestone recorded just before termination | Replay the unique next-step intent. Verify no duplicate claim, skipped milestone, silently reset budget or new privilege. |
| Progress storage restored from backup | Recover local stops and current authority, compare all candidate artifacts and external outcomes, then explicitly revalidate uncertain scope before resuming. |

Before enabling autonomy, rehearse these failures with fictional items and deliberate false completion reports. Require zero duplicate writers, zero unsupported completions and one advancement per qualified boundary. Provide an operator view of stalled claims, reasons, costs, recovery actions and missing evidence. Escalate only decisions beyond the delegated envelope. No development backlog, runtime state or automation was created by this audit.
