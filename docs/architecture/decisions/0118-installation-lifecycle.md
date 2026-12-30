# ADR 0118 — Installation and host lifecycle

**Status** — Accepted. Discussion decisions 257–262.

**Later amendments**

- [0145 D384](0145-pilot-delivery.md#384--host-management-commands) · The API project supplies an independent CLI mode on the host.

Ship one self-hosted web application for a laptop or a headless server. The operator controls deployment. Host-specific configuration stays separate from workflow definitions and [isolated execution environments](0097-workspace-environments.md).

## 257 — Distribution

Ship one versioned Docker Compose release with pinned service images, environment templates, compatibility information and a small management CLI. Use the same release on the Windows laptop and Linux server.

Keep host paths, network endpoints and resource ceilings in local configuration. Avoid separate platform editions and development tooling on the server.

## 258 — Laptop and Server presets

Offer Laptop and Server presets for the same web application. Laptop starts on demand. Server starts after boot and runs unattended once commissioned. Use a browser on the operator's computer in both cases.

No graphical desktop is required on the host. Closing the browser or disconnecting SSH leaves background services running. Start both with external writes disabled. Verify access, recovery and monitoring before unattended operation.

### Scheduled discovery availability

The [project's discovery schedules](0028-centralized-orchestration.md) determine when the Orchestrator invokes Issue Finder, which tracker and filters to use, and whether to assess readiness or consider tickets for delivery. Neither preset changes those rules. Enabled schedules run while the services are available. A sleeping laptop misses intervals. Apply [the catch-up rule](0123-disaster-recovery.md#291--missed-schedules) on wake. A server can continue scheduled checks while the operator is offline. Continuous availability does not imply constant polling.

A progressive web app can be considered later for desktop conveniences. The initial console runs in a browser.

## 259 — Preflight checks

Run preflight checks before installation, upgrades and restores. Check platform compatibility, space, persistent mounts, permissions, time synchronization, ports, prerequisites and reachability.

Block only unsafe or essential failures. Show optional capabilities as unavailable. Never silently initialize an empty installation when a previously registered data volume is missing.

## 260 — Installation identity

Give each installation a stable identity. Record a separate host identity and activation generation. Persist the intended operating mode outside transient containers.

A new installation receives a new identity. Restores preserve the original logical identity but start inactive. A generation number alone cannot stop a disconnected copy with its own database.

## 261 — Management commands

Provide repeatable management commands for checking, initializing, starting, stopping, status, backup, restore, migration and upgrade. Show plans, progress and receipts in the console where available.

Support recovery when the web application cannot start. Repeating a command resumes or reports the recorded attempt. Keep destructive reset separate from normal installation and recovery.

The management CLI must work without the browser or a running API service. For example, an operator can run diagnostics and identify a missing storage mount while the API is offline. Exact command names remain an implementation detail.

## 262 — Startup and shutdown

Use readiness checks and graceful shutdown. Bring up persistent stores, verify schema and Temporal readiness, then enable the API, workers and eligible schedules. On shutdown stop intake, checkpoint active work and drain workers.

Allow ten minutes to drain by default. At timeout report unfinished operations and offer a longer wait or controlled interruption. Treat a forced host shutdown as recovery work. Never silently force cancel tickets.
