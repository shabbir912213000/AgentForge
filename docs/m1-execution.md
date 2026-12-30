# Accelerated M1 development

**Inactive.** [Next-session prompt](m1-next-session.md) · [Execution charter](m1-charter.json) · [T.2 decision](t2-decision.md) · [Backlog](backlog/README.md)

S2 finished at `22031de`. Preserve its store. The remaining scope is T.2 and 24 items through S8.5. S7, M2, ticket implementation, publishing and deployment are outside the grant. The [coordinator](../tools/development/m1.mjs) runs outside the product. It issues local assignments and validates receipts. Only the trusted supervisor can launch workers, check subscription eligibility, attest evidence or make authorized local commits.

## Time and scope

Aim for **12–15 working hours** including T.2 and qualification. This is a stretch target. Record active time, operator waits and elapsed time separately. `status.elapsedMinutes` measures wall time since the first development grant, including pauses, excluding the earlier trial. Forecast again after discovery using observed fixture times, worker capacity and correction rates. A missed estimate never waives evidence, extends authority or buys capacity.

| Work | Backlog coverage | Handoff |
| --- | --- | --- |
| Supervised trial | T.2 | Operator reviews all 30 results and explicitly chooses Continue |
| discovery | S3.1–S3.4 | Manual discovery |
| evidence | S4.1–S4.5 | Repository targets, storage and collection |
| runtime | S5.1–S5.4 | Execution, capacity and model configuration |
| investigation | S5.5–S5.7 | Analyzer behavior and outcomes |
| intervention | S6.1–S6.3 | Operator controls |
| recovery | S8.1–S8.2 | Fictional qualification and restore |
| Three separate approvals | S8.3, S8.4, S8.5 | Two independent supervised paths, then a compatible combined pilot |

The [plan builder](../tools/development/m1-plan.mjs) freezes every original objective, prerequisite, version and slice boundary. The six local groups replace 21 separate commit and full-candidate verification cycles. Each group earns one commit and a separate receipt for each member, in dependency order, in one transaction. Three live items retain individual cycles. Corrections, sensitive files and final qualification can add full runs.

Use these cumulative checkpoints for planning. They are proposed time budgets. No end-to-end timing is available yet.

| Working hours elapsed | Checkpoint |
| --- | --- |
| 1–2 | T.2, authorization and interface review complete |
| 4–5 | Discovery and evidence accepted |
| 7–9 | Runtime and investigation accepted |
| 9–11 | Intervention and recovery accepted |
| 12–15 | Separately authorized qualifications and M1 evidence complete |

If a checkpoint slips, identify whether work is waiting on a dependency, a test host, a worker or an operator. Reallocate available workers to the earliest unfinished dependency. Report the revised forecast and remaining authorization window.

## Before activation

Use Node 24.14.0 from the repository root on a trusted host. These inspections do not create an M1 store.

```powershell
node tools/development/m1.mjs draft
node --test tools/development/*.test.mjs
node tools/development/trial/decision.mjs template
```

Verify the included route and obtain explicit T.2 permission under the [trial instructions](t2-decision.md). The trial tools are offline. The supervisor must arrange an authorized transport separately. Require supported access, sufficient quota, no overage and zero incremental cost. Stop if any condition is unverified. After the operator reviews every result and chooses Continue, validate the private record. Review and commit approved preparation under the [branch rules](../AGENTS.md#temporary-direct-pushes-to-agentforge-main) before preparing. Protect private state, backups and credentials with host permissions.

```powershell
node tools/development/trial/decision.mjs validate .local/t2-decision.json
node tools/development/m1.mjs prepare .local/t2-decision.json
node tools/development/m1.mjs status
```

Preparation requires clean main, S2 lineage, no product drift, a passing offline rehearsal without skips and an unchanged checkout. It creates `.local/development-m1/` with SQLite, `manifest.json` and `charter.draft.json`. Inspect the plan and decision digests. Resume any existing store instead of preparing again.

After express development approval, copy the private draft to `.local/m1-grant.json`. Keep the plan digest and limits. Set `operator`, `supervisor`, `approved` and `until` in Unix milliseconds under the actual grant. Set `integrate` true only for authorized local commits. Never use the public template as authority.

### Allocate real sessions

Use one dispatcher and one private store. Register each independently available development session as a pool of one to three worker slots. Set `parallel` to their sum, at most six. This host can use three workers alongside the supervisor. Count another session only if it exists, has separate capacity and the supervisor can route and authenticate its results. A single pool is valid. With two confirmed pools the grant fields could be

```json
{
  "parallel": 6,
  "pools": [
    { "id": "primary", "slots": 3, "included": true, "noOverage": true },
    { "id": "additional", "slots": 3, "included": true, "noOverage": true }
  ]
}
```

These declarations cannot establish entitlement. Check current quota and hard billing controls before dispatch. Pause on uncertainty or exhaustion. Do not replace missing capacity with paid inference, credit purchases or automatic fallback. Workers cannot delegate or access the store, credentials, target checkout, remotes or host controls.

## Freeze shared interfaces once

After authorization and before any assignment, have an independent reviewer check the proposed shared interfaces against the ADRs, backlog and baseline. Cover schemas, APIs, workflow messages, versioning, failure behavior, ownership and fake inputs. Retain the bundle and review privately. Verify their distinct SHA-256 digests. Create `.local/interfaces.json` with `plan`, `head`, `supervisor`, `bundle`, `review` and `streams`. Use the plan ID, baseline commit, authorized supervisor and the two lowercase digests. Supply one to six streams for **each** of the six local group names. Omit live items. For example, a single entry inside `streams` could be

```json
{
  "discovery": [
    { "id": "service", "task": "Implement the agreed discovery queries", "paths": ["src/AgentForge.Modules/Discovery/"] },
    { "id": "console", "task": "Build the discovery view against fictional responses", "paths": ["src/console/src/discovery/"] }
  ]
}
```

Use actual agreed paths. Reserve directories with trailing slashes. Keep paths disjoint within a group and schedule non-overlapping writes across groups. Shared migrations, contracts, workflow types, generated clients, fixture and build inputs use an exclusive lock. Give shared files to one stream or assign them during consolidation. Enforce write sets on the host. The coordinator checks the resulting files. Verify bundle bytes in every checkout. Hold for replanning if the frozen agreement must change.

```powershell
node tools/development/m1.mjs authorize .local/m1-grant.json
node tools/development/m1.mjs freeze .local/interfaces.json
node tools/development/m1.mjs batch <supervisor> .local/write-sets.json
```

Replace angle brackets. The optional write-set file narrows consolidation reservations by group, for example `{"discovery":["src/AgentForge.Modules/Discovery/","src/console/src/discovery/","tests/AgentForge.Tests/Discovery.cs"]}`. Reserve the complete change. Omitting the file reserves the full scope and can delay consolidation while drafts finish.

## Dispatch and reconcile

- **Pull** with `batch` for all available jobs or `next` for one. Both return arrays. Route by `claim.pool`. Submit `finish <report.json> <workspace>` as each result arrives. Inspect `claims`, `ready`, `waits` and `wait` and immediately refill free slots.
- **Stream** with `serve <supervisor> [write-sets.json]` when there are no pending claims. Consume each newline-delimited JSON `job` immediately. Return a line containing `report` and `workspace` per completion in any order. Expect `receipt` records and a final status. Never mix dispatchers.
- **Draft** in parallel even before upstream integration. Give each fresh worker its assigned baseline, interface bundle, `stream.task`, reserved paths and offline tests. Use a unique isolated checkout for every assignment. Drafts can span a commit. They carry no acceptance or verification credit.
- **Consolidate** only after all streams finish and external prerequisites have accepted receipts. A fresh implementer applies, adapts or rejects each patch against the current base and actual prerequisites. Resolve conflicts and run all member checks. Preserve draft history. A changed base invalidates affected candidate evidence. Use `previous` only to reconstruct work.
- **Review and QA** run concurrently on the same immutable candidate, independently of the implementer and each other. One fixture job runs at a time. Other slots can draft. Group findings from both peers into one correction. Resolve every role-prefixed ID and repeat all gates on revised code.

## Evidence and commits

Follow the [report fields](development-loop.md#report-fields) and exact commands in each assignment. Include `pool` and `contract` from the claim and a unique authenticated `session`. The supervisor independently captures observations, checks SHA-256 of immutable binary patches named `<digest>.patch` and retains protected logs. Fully stage all candidate files and run `inspect <checkout>`. Compare assigned HEAD, exact Git index and normalized tree. Repeat checks on any mismatch.

1. Draft and implementation passes require `artifact`. For consolidation, include `drafts` mapping every stream ID to its receipt from the assignment and `reconciliation` describing each disposition and any differences from the interfaces or integrated dependencies. Run the required backend and client tests.
2. Successful implementation, review, QA, verification and recheck reports include `members` mapping **every** canonical ID to its observed evidence. Review covers correctness and security. QA exercises success, denial and failure paths. Tag each fictional xUnit journey with `[Fact, Trait("Category", "Acceptance"), Trait("Slice", "S3.1")]` using its actual ID. Include applicable browser journeys.
3. For focused checks use locked builds, client and Chromium setup first. The [runner](../tests/recheck.ps1) shares one disposable infrastructure setup across members and checks a separate TRX per member in both hybrid and Compose profiles. Require every result to pass, with no empty or skipped runs. Verify the individual reports and record the total.
4. A fresh verifier runs locked build, formatting, client generation, lint, build, browser setup, [full regression](../tests/verify.ps1) and decisive acceptance checks. Confirm no generated drift. After all non-draft work drains, the supervisor checks authority, author, committer, public content and target. Integrate the exact candidate as one direct child of the reviewed baseline. No push.
5. A fresh recheck on the clean commit repeats locked and client checks and decisive scenarios. Run focused checks for ordinary changes. Repeat full regression for fixture, build, dependency or CI changes and S8.5. Only a successful recheck can advance a local group. Live items also require qualification.

## Recovery and limits

Use `heartbeat <claim-id>` and back up SQLite, patch bytes and logs after transitions, especially before integration. Each assignment has 60 minutes. Two safe infrastructure retries per operation and three correction rounds per group are available. Repeated failures without new evidence hold early. A failed integrated revision blocks further advancement.

On interruption inspect `status`, `assignment <claim-id>`, `events` and `evidence <digest>`. Follow the [recovery protocol](development-loop.md#interruption-and-recovery) with `m1.mjs` and the M1 directory. Fence lost workers before `recover`. Preserve pending effects. Require confirmed no effect to retry integration. For an already successful commit, submit the original receipt. A moved backup with that pending claim requires `reconcile` set to the integration claim ID in the restore proof and renewed grant, the original supervisor and pool, and the exact clean direct child on main. Fence other claims first after restore. Resume explicitly. Never reset budgets or recreate state to clear a hold.

## Supervised qualification

The development grant cannot authorize live activity. S8.1 and S8.2 use local simulation and isolated restore. Follow the [qualification criteria](backlog/qualification.md) for S8.3–S8.5. Require separate operator permission for each specific connection, resource, disclosure and budget. Recheck permissions before use. Keep credentials and raw evidence private. `gate <private-record.json>` records attestations only.

- Each record has `plan`, `item`, `head` (current integration HEAD), `operator`, `approved: true` and a private evidence digest in `reference`. For `type: "scope"`, include `bindings` with one lowercase SHA-256 digest per required field from `separateApproval`. S8.4 and S8.5 require `policy: "included-only"`, `noOverage: true`, `maxCost: 0` and zero `actualSpend` on qualification.
- After local integration and recheck, submit `type: "qualification"` with the stored scope digest in `scope`, separate evidence, the rechecked commit in `testedHead` and `live`, `passed`, `noMutation` all true. Require `compatible: true` for any intervening commit. Requalify affected behavior. S8.3 needs an authorized tracker and repository citation. S8.4 requires 48 assignments, at least 22 of 24 quality passes, all 12 adversarial passes and zero mandatory failures, unsafe ready outcomes or unresolved assignments.
- S8.5 requires a compatible combined live analysis, `compatible: true`, `disclosureApproved: true`, `implementationStarts: 0` and the digest of the complete M1 report in `exitEvidence`. The direct-main exception expires after the qualifying live ticket. Recheck branch policy before any later delivery. Stop at M1.
