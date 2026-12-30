# ADR 0119 — Operator access and secret management

**Status** — Accepted. Discussion decisions 263–268.

**Later amendments**

- [0134 A03](0134-architecture-audit-resolutions.md#354--authority-and-intervention) · Restrict hosts and origins, require antiforgery protection for changes and check WebSocket origins separately.

Keep one operator identity across the [console](0112-console-navigation.md) and management tools. The host administrator controls network isolation, storage and recovery keys. One person may hold both responsibilities. These decisions cover AgentForge itself. They confer no permissions to deploy software from managed repositories.

## 263 — Console network access

Publish the console and API on host loopback only. Open the console locally on a laptop. For a headless server, use [SSH local forwarding](https://man.openbsd.org/ssh.1) from the laptop’s loopback address to the server’s loopback address through the existing authenticated SSH connection.

Keep internal services and the console off public interfaces. Verify that forwarding is permitted and that agents, untrusted processes and other users cannot access the console directly on either host.

## 264 — SSH authentication

Use existing SSH authentication to reach an isolated single-operator installation. The console then requires its own [local session](0140-console-session.md), both on the laptop and through the tunnel.

A shared server may have other users who can access loopback. The session keeps them out of the console. Restrict access to the command that issues sign-in codes to the operator's host account. Support HTTPS with OpenID Connect or an authenticated gateway for future direct browser access. Keep agent permissions and approval checks in all modes.

For example, if the console uses port 8080 and forwarding is permitted, run the following on the laptop. Replace the example account and host with the configured SSH destination.

```sh
ssh -N -L 127.0.0.1:8080:127.0.0.1:8080 operator@server.example
```

Open `http://127.0.0.1:8080` in the laptop browser. Closing the tunnel ends that access path. The server keeps running.

## 265 — Host administration

Separate host administration from application actions. Chat may show health, explain recovery and prepare plans. Require explicit operator approval for migrations, upgrades, restoring over data, changing access or activating a recovered installation.

Use a narrowly scoped host-side management tool for privileged actions. No arbitrary host shell or container engine access from the console, chat or agent sandboxes. Preauthorized backup and cleanup jobs run without repeated prompts.

## 266 — Credential storage

Keep secrets outside portable configuration. Use a protected local secret store initially, with a deployment adapter for an organization-managed store. Store references in AgentForge.

Separate database roles, integration credentials and backup access. Keep secret values out of exports, chat, logs, workflow history and portable bundles. Reconnect integrations on a new host using the intended identity.

## 267 — Encryption and certificate renewal

Protect traffic and stored data. Use encrypted host storage for persistent data and encrypted off-host backups. SSH protects forwarded traffic between hosts. Manage certificate renewal and expiry alerts when using direct HTTPS access.

Keep backup recovery keys separate from the installation and its backups. Test recovery with real key custody. A failed certificate check disables affected remote access without opening an insecure fallback.

## 268 — Operator account recovery

Provide audited host-local account recovery. Require control of the trusted host and an independently held recovery method. Expire existing sessions and recheck grants after recovery.

Test the path before relying on remote administration. Rotate affected credentials on suspected exposure. Resetting operator access cannot decrypt a backup whose recovery key is lost.
