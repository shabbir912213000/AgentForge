# ADR 0124 — AgentForge releases, upgrades and rollback

**Status** — Accepted. Discussion decisions 293–298.

The operator controls installation of AgentForge releases through [authorized host administration](0119-host-access.md). A release can affect database schemas, stored artifacts and workflow histories. Verify compatibility before disrupting a working installation.

## 293 — Release approval

Check for releases automatically when enabled. Install only on operator approval. Default to stable builds, show a change summary, compatibility, migration steps, estimated downtime and recovery options.

Verify release integrity and trusted origin. Permit manually supplied bundles in restricted networks. Keep host deployments separate from model catalog refresh and agent self-healing.

## 294 — Upgrade rehearsal

Test upgrades against a restored copy. Check storage, current backups, supported version paths, schema migrations, active workflow compatibility, artifact formats and available capacity.

Block unsupported jumps, missing recovery prerequisites and incompatible live work. Record a pre-upgrade recovery point and the prior release bundle.

## 295 — Migration execution

Use a maintenance window for single-host upgrades. Drain work and run each migration once through an explicit tool with an installation-wide lock and durable progress record.

Separate AgentForge schema migrations from supported Temporal upgrade procedures. Back up before destructive steps. Resume failed upgrades only from a verified stage. Avoid independent schema updates from every worker on startup.

## 296 — In-flight workflows

Protect workflows already in flight. Test replay against representative active histories. Use compatible workflow code or versioned execution paths until earlier runs end, following [Temporal's .NET versioning guidance](https://docs.temporal.io/develop/dotnet/workflows/versioning).

Preserve [pinned workflow definitions](0006-workflow-versioning.md). A release must handle both old waits and new executions. Block an incompatible release until the affected histories have a viable path.

## 297 — Rollback

Prefer backward-compatible migrations. Add new structures, migrate existing data, verify and retire old structures in a later release.

Roll back binaries only while old code can read the current schemas, histories and data. For irreversible changes prefer a forward repair. A [restore](0123-disaster-recovery.md) requires assessing lost updates and reconciling external effects first.

## 298 — Reopening dispatch

Verify before reopening dispatch. Check the API, workers, databases, console, sample workflow, a preserved wait and authorized read paths. Keep real writes blocked during the checks.

Report a failed check and retain maintenance mode. Restore the pre-upgrade pause settings on success. Rollback never reverses a successful provider action automatically.
