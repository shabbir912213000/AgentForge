# ADR 0139 — Sandbox supervisor

**Status** — Accepted. Discussion decisions 371–372. This gives the trusted supervisor in [ADR 0099](0099-runtime-monitoring-and-recovery.md#155--safe-replacement) a defined owner and interface.

## 371 — A separate component with a narrow interface

Create a small **Sandbox Supervisor** process. It is the only AgentForge runtime component allowed to control the container engine. Docker advises that [only trusted users should control its daemon](https://docs.docker.com/engine/security/), because that control can reach the host file system. The worker handles model output and retrieved content, so it must not hold that power.

| Operation | Behavior |
| --- | --- |
| Start | Start a sandbox from an approved, versioned template for one attempt and ownership generation. |
| Attach | Connect the worker to the sandbox's input and output streams. |
| Inspect | Report process state and resource use. |
| Stop | End every process in the sandbox. |
| Confirm stopped | Return evidence that nothing from that generation is still running. |
| Collect and remove | Copy declared outputs to artifact storage, then delete the workspace. |

Templates fix the image digest, mounts, network, user, resource limits and privileges. A caller chooses a template and supplies declared values such as an attempt ID. It cannot supply an image, mount, privileged flag, network or engine command. Reject anything else.

Accept requests only from authenticated workers. The supervisor holds no tracker, Git or model credentials, makes no model calls and never interprets sandbox output. Record every request and outcome in the audit.

It manages sandboxes only. The [host management tool](0119-host-access.md#265--host-administration) keeps responsibility for installing, upgrading and restoring the platform. If the supervisor is unavailable, start no sandbox work and keep affected reservations.

Add it as a fifth .NET project in M2. M1 runs no sandboxes, so it needs neither the project nor engine access.

**Open until the M2 feasibility check** — Whether the supervisor runs as a host service or a container with engine access, and whether to use a rootless or dedicated engine for sandboxes. Test on both Docker Desktop and Linux.

## 372 — Lost native attempts in M1

The native Analyzer runs in the worker and can only read. When its worker is lost, AgentForge can treat the attempt as safely isolated once PostgreSQL has moved ownership to a new generation. The Gateway, model admission and result acceptance each check the generation, so the old attempt can no longer read, start a model call or have a result accepted.

A model call already in flight may still finish and cost money. Keep its charge as [uncertain](0082-model-call-reservations.md#105--preserve-uncertain-charges). Release the slot only after the generation change commits.

This rule covers read-only native work only. Any attempt with a workspace needs the supervisor's confirmation.

## Verification

Kill a worker during analysis, start a replacement and let the old process resume. Confirm that its reads, calls and result are rejected. In M2, request a disallowed mount, image and privilege from the supervisor. Leave a child process running and confirm that **Confirm stopped** does not report success.

## Trade-off

One more process must run and be upgraded. It keeps host-level control out of the component that reads untrusted content.
