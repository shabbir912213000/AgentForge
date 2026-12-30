# ADR 0097 — Portable hosting and isolated execution environments

**Status** — Accepted. Discussion decisions 142–147 cover trusted workers, laptop and server hosting, and isolated verification. See [installation presets](0118-installation-lifecycle.md), [operator access](0119-host-access.md), [backups](0121-backup-objectives.md) and [host migration](0122-host-migration.md) for deployment decisions.

## 142 — Worker boundary

Separate trusted workers from untrusted execution. Discovery and evidence-only analysis use native workers and authorized reads. Put shell work, repository code, builds and external runners in disposable sandboxes. The trusted worker owns Temporal communication and policy checks. Only the [sandbox supervisor](0139-sandbox-supervisor.md) controls the container engine. A sandbox receives scoped operations and inputs without console access, platform credentials or host control.

## 143 — Portable hosting and sandbox selection

Support the same single-host Docker Compose deployment on a Windows laptop with Docker Desktop and on a Linux server or VM. An operator can evaluate locally first, then deploy to the server. Separate host configuration for paths, credentials, network access and resource ceilings from project definitions. Keep the console private and require an authenticated boundary for remote access.

The host runs the platform. The sandbox runs an assignment. Default to nonprivileged Linux containers. Use disposable VMs for higher isolation or incompatible workloads, including a Windows pool when needed. Never silently run work on the host if no compatible sandbox exists. Explain the missing environment and wait. Provision stronger infrastructure only for demonstrated needs. A Windows-specific assignment on a Linux server needs a compatible isolated Windows worker.

A fresh server deployment does not carry over laptop tickets, approvals or waiting runs. Continuing existing runs requires a coordinated transfer of AgentForge data, Temporal state and artifacts, with connector credentials configured on the destination. Plan that separately from installation. Avoid activating duplicate discovery schedules for the same work during a move.

## 144 — Environment configuration

Configure versioned project environments with repository overrides. Specify OS, pinned image, toolchains, setup, build and test commands, required services and resource needs. Infer a proposed setup from repository evidence for operator review. Routine onboarding should use configuration. Repository content cannot grant new permissions or change trusted execution settings. Record exact versions with results.

## 145 — Isolated checkouts

Create separate checkouts per attempt at recorded revisions. Use authorized read-only repository caches to seed them. Give the Implementer writable access only to affected repositories. One logical Implementer can see multiple scoped checkouts. Keep tickets, branches and writable Git state separate. Restore authorized changes from validated artifacts when replacing a workspace.

## 146 — Independent verification

Verify exact changes independently. Build a manifest of repository revisions, changes, dependency versions and checks. QA reconstructs the change in a fresh environment. Review receives the relevant revisions with read-only source access by default. Detect mismatched inputs before testing. Give builds private writable scratch space. Invalidate affected evidence after a change. Preserve the [phase verification rules](0035-phase-specific-verification.md).

## 147 — Test infrastructure

Use disposable test services and synthetic or sanitized fixtures by default. Isolate databases, queues, storage and service identities by attempt. Permit an approved shared nonproduction environment only with isolated data or exclusive access. Never silently switch to production. If a prerequisite is unavailable, continue independent work and follow [environment recovery](0036-verification-recovery.md).

## Example — two repositories and an interruption

1. The Orchestrator dispatches a single Implementer for an API and a dashboard. The runtime checks runner eligibility and reserves capacity. A trusted worker prepares separate checkouts and a disposable environment.
2. The Implementer updates the API and saves a checkpoint. An environment service fails. Independent checks in the phase continue. When only blocked work remains, AgentForge persists the wait and releases capacity after a safe stop.
3. The service recovers while the original runner is unavailable. After confirming isolation, validating the checkpoint and rechecking all policies, the runtime uses the next eligible configured method. The current phase finishes its checks.
4. A fresh session receives the validated handoff for the dashboard phase. QA later reconstructs the exact changes from both repositories in a clean environment. The console links each result to the actor, inputs and tested revisions.

Use the [recovery rules](0099-runtime-monitoring-and-recovery.md) before restoring an interrupted workspace. Test resource limits on each intended host.
