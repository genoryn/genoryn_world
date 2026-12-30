# Service boundaries

[Data contract](MEETINGS-API.md) · [Tests](TESTING.md) · [Security](../SECURITY.md)

## What runs where

| Component | Responsibility | Access |
| --- | --- | --- |
| Unity player | Renders the train, receives its own meeting list and sends player input | One local launcher connection |
| Game gateway | Checks admission, protocol, movement, voice and room permissions | TLS 1.3 game traffic |
| Chain reader | Reads public block headers and contribution data | Local, read-only RPC |
| Website feed | Publishes only a short-lived projection of opted-in meetings | Separate host identity, client certificate, pinned fingerprint and website source IP |
| Operator | Moderation and meeting changes | Separate private enrollment with a dedicated device certificate, source IP restriction, password and single-use code |

The official operator workstation, dashboard, authentication materials and operational commands are excluded from the public source tree. Installing a game or running an independent copy of the service does not grant access to the official host.

## Independent deployments

- Use your own room identity, signing keys and credentials. Use a dedicated service account and a database directory inaccessible to other accounts.
- Keep the local developer transport bound to loopback. The public service is [the TLS gateway](../gateway.py). Its internal listener is TCP 47319. The 0.4.11 distribution uses external TCP 443 with the original source address preserved. The game protocol is separate from HTTP.
- For an independent build, supply a reviewed, single public service certificate when invoking the packaging script. Check its subject alternative address, validity interval and public fingerprint through a second trusted channel. Keep the private key on the service host.
- An independent room without a separate operator enrollment cannot accept privileged roles. Do not disable the device check or embed credentials in a Unity scene, shortcut or release.
- Keep the data reader local. Opening a public room does not require public access to a node wallet or RPC endpoint.
- Website export is off by default. Read [the integration guide](MEETINGS-API.md) before authorizing a separate backend. Only meetings explicitly scheduled for public distribution belong there.

## Maintenance checklist

1. Back up the database using a consistent SQLite snapshot. Verify recovery on an isolated machine before deployment.
2. Confirm the signed build, expected service peer and expiry dates. Test a standard account and verify denial of a privileged request from an unregistered device.
3. Deploy during an announced maintenance window. Avoid interrupting a meeting. Check the active session count first.
4. Verify service startup, block height, two independent passenger sessions, synthetic voice transport, schedule delivery and denial of stale credentials.
5. Keep a rollback copy of the application and its approved build. Keep operator identity material out of archives intended for passengers.

A website outage should not affect boarding, voice or moderation. Disabling the website reader and export should leave the train usable. If a private credential is exposed, revoke it at its issuer and review active sessions.

## Compatible rollouts

The gateway reads one required build digest from `approved.sha256`. A private, operator-managed `rollout.json` in the same settings folder may bind one previous passenger build to that exact current digest. The fields are `current`, `previous` (lowercase SHA-256 hex), and `until` (integer Unix time, at most one hour ahead). The optional window is for compatible register and login requests only. It expires during operation and never grants an operator role. Keep the settings read-only to the service. Check the public signed channel from a prior launcher before retiring the old version.
