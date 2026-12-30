# Security and privacy

## Operator isolation

Privileged traffic requires the server to recognize the workstation certificate and original source address. The operator must also present the correct password and a previously unused code. Passengers have no access to the operator application or its enrollment files through this checkout. The public gateway and policy code are reviewable.

A public role name, UI mockup, character model or signed installer does not authorize that role. Protect the operator computer and its Windows session. Malware running with the same local privileges or a compromised issuer is outside the guarantees of these controls.

Only explicitly public meetings may cross the optional website boundary. The website reader receives no game session token. Keep it disabled until the service identity, allowlisted source and rotation plan have been configured.

## Trust boundaries

The public source lets people read, change and run their own clients. The official launcher embeds an Ed25519 public key. The private publisher key stays in the operator's Windows profile. Each release contains a signed inventory and a signed channel envelope. The launcher compares the entire version directory to the inventory, checks the product and version, fetches a channel from the official GitHub repository and checks its signature and build identifier. Automatic installers must match the signed length and SHA-256 digest and have a strictly higher version. An unexpected update cannot authorize network play. If the release channel is missing or older, an installation may connect using its inventory-protected TLS certificate. An unprovisioned build remains local.

The machine owner controls a desktop application. Someone can replace a launcher, imitate a valid build identifier or modify memory. A signed build check detects changes to installed files in the original launcher. It cannot prove a remote process is unmodified. The operator must enforce identity, permissions, speech, seating and movement on the server. A public build identifier is never a secret. The first installation still depends on a trusted download and an independently verified checksum. There is no Authenticode signature in this release.

## Accounts and communication

* Keep game passwords distinct from wallet or exchange credentials. Local logins use Argon2id and a Windows user-restricted database. Saved profile data in the developer launcher uses DPAPI. Internet accounts use a separate database on the service machine. No saved local password is automatically forwarded to an Internet room.
* The Internet gateway accepts TLS 1.3. The client trusts the certificate for the IP in the signed channel or the signed installation. The launcher handles game credentials and relays the connected stream to one loopback game instance. A one-use capability binds that handoff. Remote players cannot set their own host role. The service sees voice and chat for relay, so communication is not end-to-end encrypted. Avoid sensitive conversation.
* Online host access checks the actual socket peer address against one configured operator IP, an Argon2id password and an unused code. No forwarded address header grants access. Anyone who controls the operator Windows profile might obtain both factors. Keep the machine protected and restrict remote administration independently.
* The local training room and the optional trusted LAN developer mode use a different transport. Never forward port 47318. Do not use the LAN option on public Wi-Fi. The encrypted service listens separately on TCP 47319.
* Messages are bounded. Voice uses 20 ms PCM frames, proximity, mute and room checks. The server can block a player account, but it cannot prevent every alternate identity or an upstream bandwidth flood. Voice packets and chat are not intentionally logged by the room. Account verifiers, block decisions, consumed codes and rate-limit information are persistent. The operating system or hosting provider may keep connection logs.
* Mining data is read from two local public-data routes. The game never signs a transaction. It does not require a seed phrase. The laptop action opens the official website in the system browser.

## Announcements

Meeting invitations, recipients and times are kept in the game database until one hour after start or cancellation. Deleted rows can remain in backups or database pages. The optional [publication service](docs/MEETINGS-API.md) runs under another identity with no database access. Its short-lived snapshot contains only fields approved for website publication. Consumer certificates never authorize operator actions. The original operator sees all invitations. Treat invitation text and website content as untrusted text when displaying them.

## Reporting and response

Report issues privately via GitHub private vulnerability reporting if enabled or through a verified operator contact at [Genoryn](https://genoryn.io/). Include the build number, platform and a minimal description. Never paste credentials, accounts databases, logs containing private information or raw voice data into public issues.

If an operator secret is disclosed, close the affected service, rotate the secret through the provider's trusted controls, invalidate the old host-code list and investigate outstanding sessions. If the release key is compromised, disable online access and distribute a newly trusted launcher through an independently authenticated channel. A revoked private key must never sign its own replacement.

See [OWASP transport guidance](https://cheatsheetseries.owasp.org/cheatsheets/Transport_Layer_Security_Cheat_Sheet.html), [account controls](https://cheatsheetseries.owasp.org/cheatsheets/Authentication_Cheat_Sheet.html) and the [GitHub release API](https://docs.github.com/en/rest/releases/releases).
