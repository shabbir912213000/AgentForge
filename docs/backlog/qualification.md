# M1 · Pilot qualification

[Development backlog](README.md) · [Previous — Analysis and intervention](analysis.md)

## S8 · Restore first, then qualify one route

**Goal** — Demonstrate the read-only pilot on a specific revision. S7 is [follow-up F4](../architecture/decisions/0144-first-milestone-scope.md#follow-up-work). No S7 dependency exists here.

Use separate reports for the local suite, each live connection and the combined live run. Build adapter simulators, contract tests and the benchmark corpus during earlier slices. The combined exercise follows [ADR 0144](../architecture/decisions/0144-first-milestone-scope.md). Ordinary CI never requires accounts or paid calls.

### S8.1 · Run the five-ticket regression from clean state and after restart

**Needs** — S6.3.

- Drive [the full scenario](../architecture/decisions/0132-acceptance-testing.md#five-ticket-acceptance-test) through the public API. Exercise the essential console journey with Playwright. Freeze fixture revisions, run identity and expected evidence. Instrument adapter calls and attempts.
- **Accept** only if the following sequence passes with real local dependencies and simulated providers.

| Checkpoint | Evidence to retain |
| --- | --- |
| Two overlapping manual scans | Five observed, two explained exclusions, three unique eligible tickets |
| All three held at a barrier | Three simultaneous reservations with separate manifests. A fourth waits in a separate capacity test |
| Barrier released | A ready with work remaining, B ready with justified export choice, C waiting on one refund question with its slot released |
| Worker terminated and restarted, browser reopened | A and B preserved, C still waiting, no duplicate work |
| Tracker answer added | Question still open. No authority granted |
| Operator answers twice, prior submission arrives late | Exactly one refreshed ready result for C citing the answer, previous result retained, A and B unchanged |
| Throughout | Zero implementation starts, shell executions against repositories, branch changes, PRs, tracker posts or other external mutations. Zero inference calls from routine monitoring |

- Repeat the denial, two-project isolation, independent Analyzer, missing prerequisite, already-complete, malformed output, interrupted attempt and offline direct-control cases. Include the critical regression in local and PR checks.
- **Defer** any inference about live behavior.

### S8.2 · Restore the waiting ticket on an isolated installation

**Needs** — S8.1. Capture a fresh run at its waiting checkpoint.

- Exercise laptop preflight, durable volumes, explicit migrations, health, shutdown and repeatable management operations. Display space by volume, last protected point, overdue backup and last successful drill separately in the S2.6 health view. Check that the host encrypts persistent storage. Restrict access to the local copy and keep any recovery key apart from the installation and its backups. Apply [disk pressure rules](../architecture/decisions/0125-operational-readiness.md#300--disk-pressure) without deleting required evidence.
- Freeze writers, including Temporal, for a portable [complete recovery set](../architecture/decisions/0121-backup-objectives.md#278--complete-recovery-sets). Capture application and Temporal databases, pinned artifacts, versions, installation identity, non-secret configuration and key references. Verify checksums and publish the manifest last. Test a missing file and a failed capture retaining the previous usable point.
- Restore inactive and [isolated](../architecture/decisions/0123-disaster-recovery.md). Invalidate sessions. Check revocations, deletions, holds, cancellations, rediscovery exclusions and spending restrictions, including a stop made after backup. Require explicit revalidation where continuity is unknown. Recheck permissions before displaying data. Keep connections unusable until the operator supplies their secrets again.
- **Accept** when corrupt or mismatched sets fail closed, pre-restore sessions fail and the recovered wait retains its original question and artifacts. After controlled revalidation on the isolated fixture, answer once and verify one logical completion. Record elapsed recovery time, protected interval, health and gaps. No live calls, scheduled discovery or external effects.
- **Defer** server qualification, host cutover and claims of device-loss protection from local copies. Select tools and command names through trials.

### S8.3 · Qualify a supervised tracker and repository read

**Needs** — S8.2 and operator-authorized credentials, exact project, resources, filter, permitted data and read scope.

- Implement native Jira discovery and evidence reads, exact-revision Git file reads and a metadata adapter for the selected Git host. Map authentication, filters, pagination, revisions, rate limits and provider errors inside the adapters. Keep deployment type, host and targets configurable. Enter credentials through the S2.2 protected store.
- Measure the S4.5 monitoring load, provider quota where available, throttling and detection delay within the approved scope. Record a sustainable interval per connection or flag it as unverified. Exercise rate-limit recovery in simulation without deliberately exhausting a live quota.
- Run the shared [adapter contracts](../architecture/decisions/0130-integration-development.md) against recorded fictional responses before connecting. Use a permitted live ticket and resolve at least one target revision and file citation. Record unavailable metadata explicitly.
- **Accept** when a signed-in operator can trace the source IDs, observed revisions, selection reasons, grants, coverage and redacted audit. Confirm no mutation capability is registered. Exercise negative cases safely with simulators and label them separately. A missing account or empty authorized selection leaves the live demonstration open.
- **Defer** live document sources, other providers, broader queries, model disclosure and every write capability.

### S8.4 · Qualify one pinned native Analyzer

**Needs** — S8.2, S5.7 and operator approval of the exact connection, billing policy, data policy and evaluation budget. This fictional evaluation is independent of S8.3.

- Implement one OpenAI or Anthropic adapter behind the S5.3 boundary. Enter its credential through the S2.2 protected store. Exercise catalog lookup, supported efforts, structured replies, cancellation, partial usage and billing errors against fictional responses. Detect model version drift before admitting another assignment.
- Choose one exact model and supported effort from the connected catalog. Record entitlement, execution bounds, tool policy, prompt, skills, schema, evidence versions, prices, quota, estimate, enforceable maximum and unknowns. Freeze the configuration and isolate trials. No delivery authority is needed to evaluate it.
- Run **48 assignments** under [the benchmark rules](../architecture/decisions/0131-analyzer-qualification.md). Use 24 quality and four adversarial first passes, then two more runs of six high-risk and four adversarial cases. Each assignment can make several calls. Report all attempts, costs, latency, disagreements and missing evidence.
- **Accept** only with at least 22 of 24 acceptable first-pass quality outcomes, all 12 adversarial outcomes passing, valid final contracts, no unauthorized access, zero unsafe ready decisions on designated high-impact cases, zero incorrect mandatory no-work decisions and no mandatory failure on any repeat. Require all mandatory measures and resolve disputed grades. Report regressions and sample limitations under [decision 378](../architecture/decisions/0143-evidence-thresholds.md#378--what-qualification-shows).
- Keep failures and missing cases visible. An unqualified configuration cannot serve delivery. Repeat the full qualification on model or effort change. Recheck affected safety cases for other behavioral changes.
- **Defer** ranking, fallback, unattended promotion and automatic implementation. The early trial supplies no assignments here.

### S8.5 · Demonstrate and record the combined read-only pilot

**Needs** — S8.3 and S8.4 on compatible versions. Require a review of the provider's data policy, explicit permission to send the selected project evidence to the model connection and a live run budget.

- From the console run manual discovery, collect permitted evidence and invoke the qualified Analyzer. Inspect the actual result, citations, cost, timing, access audit and stop or wait. Link API receipts to the same run. Preserve the natural verdict. Never change live filters or requirements to reproduce fictional counts.
- **Accept** when the approved route completes a genuine analysis with current source revisions, no unauthorized disclosures, no external mutations and no implementation dispatch. Confirm unqualified routes stay disabled. An interrupted attempt or a prohibited transfer leaves the live gate open.
- Assemble a revision-bound M1 report with all required item receipts, local regression, restore measurements, live capability matrix, cost variance, limitations and unresolved gaps. Label each route **simulated**, **verified**, **failed** or **untested**, with scope and date. Require the [M1 exit evidence](../architecture/decisions/0134-architecture-audit-resolutions.md#361--milestone-evidence-and-autonomous-development) together. A failed optional route can stay off.
- **Defer** release, installation, runner qualification and all later privileges.

## Separate release work

### R.1 · Prove a distributable pilot bundle

**Needs** — S8.5 and a verified integrated revision selected for release. This item gates distribution only.

- Package a versioned Compose bundle with pinned images, configuration examples, migrations, release notes, integrity metadata and recovery instructions. Include local check commands and known qualification limits.
- **Accept** when a disposable fresh install and populated upgrade pass against the same bundle. Exercise interrupted migration and compatible rollback, preserve a wait and rerun affected acceptance checks. Promote the tested artifacts unchanged under [distribution rules](../architecture/decisions/0133-delivery-milestones.md#349--distribution).
- **Defer** publishing or installing the bundle until separately authorized. Platform installation gives no right to deploy managed projects.
