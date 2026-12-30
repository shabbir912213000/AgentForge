# S2.1 · Local operator sessions

[Fixture startup](../fictional-run.md) · [Acceptance criteria](../backlog/foundation.md#s21--establish-the-local-operator-session) · [ADR 0140](../architecture/decisions/0140-console-session.md) · [Host management](../architecture/decisions/0145-pilot-delivery.md#384--host-management-commands)

## Sign in and recover access

Use one trusted OS account on an isolated host. Keep the checkout and its parent directories private. Anyone running processes as that account or administering the machine or container engine is inside the trust boundary. Browser cookies are shared across ports on a host. Keep unrelated services off the console host and use a dedicated browser profile.

1. Follow [fixture startup](../fictional-run.md#start-from-a-checkout). On an upgrade, stop both applications and rerun `infra`, `migrate` and the build before restarting them. The first S2 migration enrolls the Windows SID or Unix effective UID and assigns one operator ID. Earlier fictional command keys retain their scope under this ID. A later migration cannot silently enroll another account.
2. In a private host terminal at the checkout root run `pwsh -File deploy/fixture.ps1 sign-in`. The command needs the database and host owner file. It can run while both applications are stopped. Do not record the terminal or save its output.
3. Paste the first line into **Sign-in code** in the [console](http://127.0.0.1:5080/). Clear the clipboard. The code works once within five minutes. An invalid, expired or already used code requires a new one. Each successful exchange creates an independent session lasting 12 hours. Activity never extends that deadline.
4. Choose **Sign out** to end this session. Other browser sessions remain available. After an interruption, reload the saved receipt link and sign in again if asked. Inspect the original disposition before submitting another command.

Use `pwsh -File deploy/fixture.ps1 sign-out-all` from the enrolled account to invalidate **every session and outstanding code**. Before opening a restored installation, keep services stopped and run this operation against the restored database. Verify that previous cookies and pending codes fail before resuming use. This is the session step for S8.2. Portable restore, account recovery and multi-user access remain separate work. The fictional reset also clears sessions and codes.

Set `AF_CODE_SECONDS` on the issuing CLI or `AF_SESSION_SECONDS` on the API before starting it. Recreate the API container to apply a Compose setting. Both accept whole seconds from 1 through 2592000. Changes affect new issuances only. PostgreSQL checks absolute expiry during exchange and on every session lookup. The database holds digests of the random codes and cookies. It never receives their plaintext.

## HTTP and live updates

Use one exact origin throughout. Supported HTTP hosts are `127.0.0.1` and `localhost` on ports 5080 and 15080. The session is bound to the origin where it was issued. A request with a different Origin is denied. All changes and WebSocket handshakes require an explicit matching Origin. The only public surfaces are the sign-in challenge, its exchange and `GET /live`, which reports `up`. A signed-out navigation to the console redirects to the challenge, retaining only a valid receipt ID.

1. Fetch `GET /sign-in` with a fresh cookie jar. Keep the antiforgery cookie and the response's `X-AgentForge` token.
2. Send `POST /api/v1/session` with JSON containing a single string field named `code`, that token in `X-AgentForge`, cookies and the Origin header. A 204 response sets the host-only, HttpOnly, SameSite=Strict session cookie. Never put the code or cookie in a URL. HTTP is confined to loopback and the authenticated SSH tunnel.
3. Fetch `GET /api/v1/session` with both cookies. The reply carries `expiresAt` in UTC and a session-bound `requestToken`. Supply that token in `X-AgentForge` on changes, including `DELETE /api/v1/session` to sign out. Reload after an API restart for a fresh token. A 401 requires sign-in. For 403, check the Host and Origin and refresh the token. The [fixture helper](../../tests/operator.ps1) demonstrates this sequence.
4. SignalR is available at `/api/v1/updates` using WebSockets only. Negotiation requires the signed-in proof. The socket upgrade requires the cookies and matching Origin. Active connections close on expiry and recheck revocation every second. The hub sends [revision notifications](views.md#snapshots-and-notifications) and exposes no client-callable methods. HTTP receipts remain authoritative.

## SSH forwarding

Use an existing authenticated SSH connection between isolated hosts. Replace the fictional destination below with the operator account and server. Leave this command running on the laptop.

```sh
ssh -N -o ExitOnForwardFailure=yes -L 127.0.0.1:15080:127.0.0.1:5080 operator@server.example
```

Run the sign-in command on the **server** and enter its code at [the forwarded console](http://127.0.0.1:15080/). Repeat the signed-in receipt journey. Sign out and close the tunnel. Closing a tunnel alone leaves the session valid until expiry or revocation.

For a same-machine SSH rehearsal against the running fixture, forward local port 15080 through an authenticated SSH endpoint that reaches fixture loopback on 5080. Run `pwsh -File tests/forward.ps1` from the fixture checkout. The [check](../../tests/forward.ps1) exercises the anonymous denial, console, API, foreign Origin, forged change, WebSocket upgrade and sign-out. It assumes the tunnel is already established and never provisions a server.

## Verify isolation

Run [the disposable suite](../fictional-run.md#reproduce-the-checks) on every target host. It tests code reuse and races, expiry, operator and service refusal, cross-session forgery, unauthorized WebSockets, revocation of connected sockets, browser sign-in and sign-out, URLs and storage, log canaries and Temporal history. Short expiry uses an isolated hybrid API. Ordinary recovery runs in both profiles.

The [container check](../../tests/container.ps1) first verifies that a credential-free container on the Compose network receives 401 from the inner API even with a trusted Host header. It probes port 5080 through the Docker host gateway, default route and resolvable platform aliases. Only an unreachable endpoint or a refusal is acceptable. Repeat with any additional installation-specific host aliases, for example `./tests/container.ps1 -HostAlias 'host.example.test'`, while the full fixture is running. A successful probe applies only to the tested host and network configuration.
