# ADR 0140 — The console always requires a session

**Status** — Accepted. Discussion decision 373. This replaces the option in [ADR 0119](0119-host-access.md#264--ssh-authentication) to use the console without an AgentForge sign-in.

## 373 — Local sessions

Require an authenticated session for every console, API and live-update request, including requests from the laptop itself. Listening on host loopback controls who can connect. It does not identify the operator.

Containers can sometimes reach services bound to host loopback. [Forum reports](https://forums.docker.com/t/how-can-a-docker-container-reach-a-service-that-s-only-listening-on-localhost-of-the-host-machine/148364) describe this on Docker Desktop. No official confirmation was found, so test it on each host. Origin checks restrict browsers and do nothing against another local process. Without a session, a sandbox that reached the API could approve its own requests.

1. The operator runs a host management command. It prints a single-use code that expires after five minutes.
2. The operator enters the code in the console. The API exchanges it for a session cookie that scripts cannot read and other sites cannot send.
3. The session expires after 12 hours by default, on sign-out, after a restore or on [account recovery](0119-host-access.md#268--operator-account-recovery). A new code starts another session. Both durations are configurable.

Store only a hash of the code and session. Keep both out of URLs, logs, exports, sandboxes and workflow history. A health endpoint may answer without a session if it reports only whether the service is up.

Keep the [host, origin and antiforgery checks](0134-architecture-audit-resolutions.md#354--authority-and-intervention) and the loopback binding. SSH tunnels use the same sign-in. Remote browser access and shared hosts still need the stronger authentication in ADR 0119.

## Verification

Introduce this in S2, before the console controls permissions or shows real evidence. S1 shows fictional data only.

From a container on each supported host, call the API through every host address the container can resolve. Expect no connection where the network policy blocks it and a refusal everywhere else. Test an expired code, a reused code, an expired session and a live-update connection without a session.

## Trade-off

The operator signs in about once a day. Approvals then prove that someone with access to the host started the session.
