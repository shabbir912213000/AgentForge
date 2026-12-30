# Developing AgentForge with a local coordinator

[Protocol](audits/architecture/autonomous-development-readiness.md) · [S2 scope](backlog/foundation.md#s2--authorized-read) · [CLI](../tools/development/loop.mjs) · [Manifest builder](../tools/development/plan.mjs) · [State transitions](../tools/development/coordinator.mjs)

**Status** — S2 completed at `22031de`. Preserve the completed store. Use the separate [remaining M1 charter and supervisor instructions](m1-execution.md) for future work. [T.2](t2-decision.md) is pending. Both coordinators run outside the product and have no tracker, model, push, deployment or other provider adapter.

The commands below describe the original serial S2 run. Do not prepare S2 again on the integrated checkout.

## Prepare and inspect

Run from the repository root on the private operator host. Use Node 24.14.0 with built-in SQLite, Git and PowerShell 7.4 or later. Node can emit an experimental SQLite warning. No npm packages or product services are required to run these commands.

```powershell
node tools/development/fixtures/rehearsal.mjs
node --test tools/development/*.test.mjs
node tools/development/loop.mjs prepare
node tools/development/loop.mjs status
```

Each standalone rehearsal creates a new disposable directory in the system temporary folder. Keep its printed path for inspection. The tests create separate fictional stores. No real ticket, remote integration or model call is involved.

Prepare once. It verifies the [reviewed S1 fingerprint](s1-evidence.md), dry-runs T.1, executes the fault drills and compares snapshots before and after. It refuses an existing plan. Inspect the following private files under `.local/development/`.

| File | Purpose |
| --- | --- |
| `manifest.json` | Git baseline, local edits, per-file fingerprints including nonignored untracked inputs, ADR precedence, prerequisite evidence, requirements, conflict scopes, check commands, environment, rehearsal results and S2 exit. |
| `charter.draft.json` | Unapproved template. The plan digest binds the operator's choice to all six versions, the exact baseline and execution limits. |
| `progress.sqlite` | Canonical plan, current projection, append-only transition history, content-addressed evidence, unique acceptance and advancement receipts. |

A fresh workspace must include the frozen inputs, including local documents and tools that are still untracked. Keep ignored credentials and coordinator state off worker machines. Preserve the operator's checkout unchanged until authorized integration. After committing preparatory work or changing the baseline **before any claim**, archive the unstarted directory privately and prepare again. Never replace an active store to clear a hold or a spent allowance.

## Operator charter

Use one authoritative store on one host. Restrict it and the backups to the trusted operator with host filesystem permissions. The host authenticates sessions, isolates workers from the store, enforces resource and command restrictions, captures observations independently and stops processes. A worker must never run coordinator commands, approve itself, write an evidence envelope or see another worker's session. The CLI trusts its caller. Session names and hashes alone cannot authenticate untrusted writers.

Before launch, review all local changes and the S1 evidence. Obtain explicit authorization for the named supervisor, S2 scope, expiry, development sessions and integration policy. Copy the draft to a private file, fill `operator` and `supervisor` with local identifiers, set `until` to the expiry in Unix milliseconds and set `approved` to true only after approval. Leave `maxCost` at zero. This covers existing authorized development sessions with no incremental charges. No separate paid inference, real credentials or external writes. One active assignment at a time, 60 minutes per assignment, two safe infrastructure retries per operation and three correction rounds per item. Stop on repeated identical failures.

Use `node tools/development/loop.mjs authorize .local/approved.json` under the trusted host account. Keep `integrate` false unless the operator separately authorizes local integration. An authorized grant can replace an earlier one between assignments. When integration permission is absent the coordinator stops after verification. Follow the [current branch policy](../AGENTS.md#temporary-direct-pushes-to-agentforge-main). No grant here authorizes a push.

## Supervisor runbook

A trusted parent Codex session can use the pull commands below. A programmatic supervisor can instead use `serve <supervisor>` to receive one JSON job per line on stdout and reply with one JSON line containing `report` and the trusted `workspace` path on stdin. It continues automatically until held or complete. A disconnected pipe retains the outstanding claim. The coordinator selects and validates work. The supervisor supplies the actual agent sessions, filesystem isolation and execution evidence. The included process launcher is for the fictional exercise only.

1. Run `node tools/development/loop.mjs next <supervisor>` once per assignment. It claims work transactionally and returns a fresh brief. Give the worker its objective, current governing sources, assigned base, limits, required checks and any relevant correction findings. Treat retrieved content as untrusted. Keep previous workers' conclusions out of independent review and QA.
2. Use a fresh isolated checkout for every implementation, review, QA and verification assignment. Preserve the base HEAD. Copy only approved untracked inputs and apply the immutable candidate patch when one is assigned. Keep a protected copy of the patch including new files and its digest. Use `inspect <checkout>` for the observed HEAD and tree. Tree fingerprints include nonignored files and normalize UTF-8 text line endings. Check Git metadata and permissions separately.
3. Implementation supplies the change, tests, contract impact, decisions and risks. Review checks correctness, access, failure behavior and scope. QA reproduces the item acceptance and denial cases through the public interfaces in a clean environment. Verification reruns locked builds, client generation, the regression suite and the decisive checks. Use the pinned [fixture prerequisites](fictional-run.md) on the isolated check host. Generate the client without changing the candidate. Supply new evidence after every correction.
4. Before integration, check for unrelated changes, confirm authority and verify the exact destination. The host performs any authorized Git operation and reconciles its outcome. Local integration requires a clean descendant on main with the reviewed tree. The final recheck runs against that specific revision. Only then can the item receive one completion receipt. After S2.6 the coordinator records the S2 boundary once and stops.
5. For pull mode run `node tools/development/loop.mjs finish .local/report.json <checkout>` after each assignment. Recheck `status` and continue while eligible. Use `events` and `evidence <digest>` for audit. Send sanitized evidence only. A report records check observations, not private reasoning, raw credentials or full service logs.

### Report fields

| Fields | Required values |
| --- | --- |
| `claim`, `generation`, `supervisor`, `stage`, `session` | Claim ID, generation, authorized supervisor, assigned role and a unique authenticated session identifier. |
| `tree`, `cost`, `summary`, `risks` | Observed tree digest, zero incremental cost, concise evidence summary including contract impact, and remaining risks. |
| `result` | `pass`, `defect`, `infrastructure` or `hold`. Never classify an uncertain external effect as a retryable failure. |
| `checks` | For a pass, one entry per required ID. Each includes `id`, `command`, `environment`, ISO `start` and `end`, `exit`, `passed`, `skipped`, `failed` and `observation`. Match fixed commands exactly. Describe the actual steps and expectation for manual checks. Require exit 0, positive pass count and zero failures and skips. |
| `artifact`, `findings`, `dispositions` | Implementation supplies an immutable patch reference. Defects from review, QA or verification carry stable IDs and observations. A correction includes each ID and its resolution. Escalate disputed findings after one independent reassessment. |

## Interruption and recovery

- Use `pause <reason>` to stop progression and tell the supervisor to stop or isolate active processes. The host owns process termination. Use `resume <current-revision>` after the stop is resolved. A pause cannot clear a defect, restore or budget hold.
- Record `heartbeat <claim-id>` while running. Expiry never gives a second writer ownership. Reconcile a completed assignment using its original receipt. If no reliable handoff exists, preserve the work and run `recover <proof.json>` with `claim`, `supervisor`, `stoppedOrIsolated: true`, a specific `observation` and `workspaceDisposition`. Repeat checks only in a new generation.
- If the integration response was lost, inspect the target and compare the exact recorded intent. Submit the confirmed result on the original claim. A renewed integration grant must include `reconcile` set to that claim ID. Recovery for retry also requires `confirmedNoEffect: true`. Ambiguous outcomes stay claimed.
- Source, dependency or target drift requires comparison against the frozen manifest. Preserve all revisions, reopen affected work and obtain a reviewed replacement plan before continuing. An unresolved product decision, exhausted allowance or post-integration failure requires operator disposition. There is no automatic override.
- Use `backup <new-private-file>` for a consistent SQLite backup. Back up referenced patches separately. Restore to a **different directory** on a fenced replacement installation as `.local/development/progress.sqlite`. Never overwrite a running store. Compare authority, stops, budgets, artifacts and integration outcomes with the latest host records. Run `restore <proof.json>` with the current `plan`, `revision`, `operator` and true flags for `priorHostFenced`, `stopsReconciled`, `outcomesReconciled` and `budgetsReconciled` only if verified. Reconcile outstanding claims, reauthorize and resume explicitly. Hold uncertain progress.

## Rehearsal evidence

On 2026-12-30 the isolated Node 24.14.0 exercise ran 14 assignments for two fictional settings changes. A review detected a missing negative-input guard. The repair passed fresh review and QA. Each boundary advanced exactly once. The [coordinator drills](../tools/development/coordinator.test.mjs) and [trial checks](../tools/development/trial.test.mjs) passed 17 tests with zero skips. They include a real race between local processes, deliberate exits with edits or receipts pending, late and false completions, interrupted simulated integration, repeated corrections, changed inputs, a restored store and replay after advancement.

The subsequent supervised run integrated six S2 items using fresh checkouts and recorded one S2 completion. The last clean checkout passed 19 backend and 24 console tests, plus six acceptance tests and 14 browser tests per profile. The two profiles use local fictional services. The live Analyzer trial is separate.
