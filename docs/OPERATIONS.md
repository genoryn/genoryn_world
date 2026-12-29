# Operator handbook

## What is active in 0.4.0

The Windows installer starts a local room. Public operation is disabled in this version's signed channel. Source for an independently deployed service is included. The operator dashboard is a separate tool for a trusted Windows workstation. There is no public admin webpage or embedded secret in the player.

![Command deck using test accounts](gallery/Admin-control-panel.jpg)

## Announce a meeting

Open **Schedule meeting** in the command deck. Choose the title, destination, local start and time zone. Tbilisi is the default. The UTC preview lets you check what will reach the server. Keep the title free of private information. The server accepts 2–48 characters, up to 24 scheduled meetings, and times from 15 seconds to 366 days ahead. The form allows at least 20 seconds to account for submission time. Each listing remains visible for one hour after its start. This does not reserve a seat or change the train schedule.

1. **Invited passengers only** is the default. Find players in the list below the form and press **Invite**. Up to 24 accounts, including offline players, can be selected. Search again to add more. Remove a name by pressing its chip. The host sees all invitations. Guests receive their own invitations without a list of recipients. Renaming an account updates its invitations. Deleting the last invitee cancels a private listing.
2. **All passengers · game only** announces to everyone in the train. The website cannot see this meeting.
3. **All passengers + website API** permits public distribution. Check the title, location and UTC time in the review dialog. Type **website** to confirm. Export has to be provisioned separately. EXPORT ACTIVE means a snapshot was written locally. It does not establish that the website has read it.
4. Press **Review announcement** and **Confirm**. A train notice appears in the chat area independently of player chat permissions. Open **Space → Meetings** to see the schedule in your machine's time zone. Chat notices are marked in UTC. The server sends a reminder around ten minutes before start when the meeting was scheduled further in advance. On reconnect the calendar is refreshed. There are no push messages while the application is closed.
5. Choose **Cancel meeting** and confirm to notify the original audience. To reschedule, cancel and create a replacement. Cancellation removes a public entry from the next site snapshot. Content already copied outside the game cannot be recalled.

See [the read-only API handbook](MEETINGS-API.md) before configuring a website or chat bot. Neither consumer needs operator access.

## Private workstation

1. Install Python 3.13, pywin32, argon2-cffi, cryptography, certifi and aiohttp. Use a dedicated Windows account protected with device encryption. Keep the release workstation isolated from untrusted code.
2. On a new independent deployment only, run `python Tools/provision.py` before building. That creates a separate publisher identity and protected operator material under the current user's LocalAppData. It writes only the public verification key into the source. It cannot grant ownership of another server.
3. Back up the private workstation and its recovery material securely. The Windows account protects DPAPI data. Copying an encrypted file to a new user is insufficient. A lost signing key requires an independently distributed new trust root.
4. Run `pythonw Tools/host_access.pyw` in that same account. Use **Reveal for 30 s** for the host password. **Issue next code** displays one unused value and marks the slot issued. Each submitted value can be consumed only once per provisioned store. A code issued and never used is still sensitive. Do not photograph or forward the viewer. The application issues 64 codes. Rotate before exhausting them.
5. For a private game, select **Board a private local train as Zarazi**. It issues a separate temporary ticket on this Windows account. It confers no role on a different computer.

## Browser administration

With the source dependencies available, close local game hosts and run **Zarazi Local Control.cmd** before launching players. This opens a private loopback page and hosts the local room on this PC. Use **Zarazi Online Control.cmd** only after provisioning a verified Internet deployment. The online command reads a trusted endpoint descriptor from the private workstation. Neither command should be exposed as a web server on a network interface.

The browser receives a random launch capability through the URL fragment. The script removes it from the address bar. Use the launched tab. Reopen the command if the page was refreshed. The local bridge checks the browser's Host, Origin and launch header. It does not use public cookies or local storage. It retains the upstream session in memory. The remote server checks the actual TCP peer, session and lifetime on each action. A successful login invalidates the previous operator session. The session lasts 15 minutes. Sign out and close the command window when done. Do not use the panel from a shared browser profile.

| Operation | Result |
| --- | --- |
| Find a username | Filter the paginated account list. Select a name only after checking its spelling. |
| Disconnect | Ends that session. The passenger may sign in again. |
| Block or Unblock | Persists or removes an account block. Blocking also disconnects an active passenger. This does not identify a human across new registrations. |
| Rename | Changes the login name and preserves a block on the account. Approve only after checking the new name. The player signs in again with the existing password. |
| Delete | Type the exact case-sensitive username. Removes the account, outstanding tickets and its block. The name can be registered again. Use Block if the intent is exclusion. There is no undo button. |
| New arrivals | Closes or reopens admission for ordinary players. Existing passengers stay. |
| Registration | Controls online registration. Local developer accounts belong to the local Windows user. |
| Voice relay and World chat | Enable or suppress new voice frames and text messages independently. |
| End passenger sessions | Type disconnect. Hosts remain connected. Close admission first for maintenance. |
| Revoke admin session | Type revoke to end the browser session immediately. |
| Restart game service | Online only. Type restart. The managed service exits for systemd to restart it. Players must reconnect. |
| Recent actions | Up to eight recent events, with time and shortened subject digests. The service keeps up to 500 console events. No password, raw voice or message content is displayed. |

There is intentionally no system command field, SSH key editor, wallet access or unrestricted file upload. Operating-system patching, backups, emergency access and firewall changes belong to a separately authenticated provider console. A stopped service cannot restart itself from a disconnected tab.

## Prepare a verified host

Use a dedicated Linux host with systemd, Python 3.11 or later, venv, OpenSSL, a current SQLite runtime and trusted provider recovery access. The service unit has been prepared for review. The public host has not been provisioned as part of the local release.

1. In the provider's independent console, run `ssh-keygen -lf /etc/ssh/ssh_host_ed25519_key.pub`. Match the full SHA256 fingerprint with the SSH connection. Investigate changes before entering credentials. Rotate any exposed passwords through the provider and use a separate operator SSH key. Keep a working recovery session while changing administrative access.
2. Allow SSH management only from the operator's fixed public IP using the provider firewall. Test a second key-authenticated session before retiring password access. Do not alter another service's access rules blindly. Allow TCP 47319 for passengers. Never publish 47318, a node RPC interface or the operator workstation. The gateway checks the host IP itself. Do not put a generic TCP proxy in front of it.
3. Transfer only `gateway.py`, `management.py`, `meetings.py`, `session.py`, `identity.py`, `carriage.py`, `world.py`, the Deploy folder, the reviewed build's `work/approved.sha256` and the private verifier file `operator.json` into a root-only temporary directory over verified SSH. Exclude the signing key, plaintext codes, Windows DPAPI files, releases and GitHub credentials.
4. Inspect existing ports and service names, save a backup and run `sh Deploy/prepare.sh SERVER_IPV4 OPERATOR_IPV4` in that directory as root. The script installs a dedicated unprivileged service and an IP-specific certificate. It does not change host firewall or SSH configuration. Keep private material outside the checkout. Check `systemctl status genoryn-world` and `journalctl -u genoryn-world` locally.
5. If live data is needed, provide a trusted local read-only Genoryn node on port 30334. Otherwise the Unity player uses its included archive. No wallet or signing service is required.
6. Fetch only the public server.crt by verified SSH. Check its SAN and expiry. Generate a signed release channel with the reviewed certificate using `python Tools/manifest.py channel PATH_TO_SERVER_CERT`. The room address is derived from the certificate. Store a JSON copy of the resulting room object, including the verified PEM, in the operator workstation's protected GenorynWorldOperator/room.json. Use it for private preflight. Never trust a certificate fetched from an unauthenticated player.
7. Test an allowed and a denied operator IP, a normal login, a wrong certificate, voice, chat, bans, re-entry, disconnection and database recovery before enabling distribution. The public tests use disposable loopback fixtures. A public deployment also needs external rate limiting, ongoing updates, monitoring, capacity testing, data retention rules and independent review.
8. For online game access launch the verified installed launcher with `--zarazi`. Use the protected password and a fresh one-time code. Use a different code for the web panel. An out-of-date build, a closed room or an IP change can prevent admission. Use the provider console to update the single trusted operator.ip when moving networks. Never replace it with a wildcard.

## Routine maintenance and recovery

Close admissions and registration, announce maintenance, drain passengers and take a consistent SQLite backup using SQLite's backup API. Save backups encrypted outside the server. Rehearse recovery using a separate service directory and never restore consumed codes without rotating them. Before applying updates check the service can read only its own certificate, database and configuration. After changes verify status, test a guest and check the operator audit list. Reopen arrivals only after verifying the intended build.

Rotate operator material by stopping the gateway, provisioning a fresh operator verifier and password while preserving the private update signing key, replacing the protected verifier bundle and retiring the old one. Back up first. Restart to invalidate active sessions. Renew the TLS certificate through a verified control channel before its one-year expiry and publish a newly signed endpoint. Do not disable validation during rotation.

## Publish a new build

* Build the Unity player in a clean release workspace. Keep the same signing identity for compatible updates. Bump the version in WorldBuild.cs, Build.ps1, session.py, Boarding/index.html, Release/trust.py, Release/build.ps1 and the installer. Start with a fresh work/bundle and work/dist. Run `py -3.13 -m venv work/release-env` and install Release/requirements-win.txt inside that environment. The signing interpreter needs pywin32, cryptography and certifi. Install Inno Setup 6 with dark wizard support.
* Run `pwsh -File Release/build.ps1` with an optional reviewed `-RoomCertificate` path. Without a certificate the release is local. The verification inventory covers the launcher, game and notices. The channel covers the inventory digest and a specific installer size, digest and version. The release signing key stays with the publisher, never on the game machine.
* Verify a clean install and rehearse updating from the last version. Test different accounts and failed verification. Update the approved inventory identifier on the game service as part of the maintenance window. Never use a GitHub token in the launcher, game or server configuration.
* Push a reviewed commit and a matching vX.Y.Z tag. Create a GitHub release draft, upload the versioned setup EXE, channel.json and SHA256SUMS.txt, verify all asset digests, then mark the release latest. Check the public latest channel independently. Publishing a tag alone never triggers an installer.
* To correct a bad build, ship a higher signed version after closing admissions. The updater rejects automatic downgrades. Retain backups of the old working server configuration and database. The updater's first transition between two public versions remains to be tested on a future release.

