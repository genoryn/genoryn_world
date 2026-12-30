# Meeting directory · v1

[OpenAPI 3.1](meetings.openapi.yaml) · [Reference reader](../Tools/site_reader.py) · [Operator workflow](OPERATIONS.md) · [TLS tests](../Tests/feed_test.py)

## Scope and deployment status

The optional endpoint is disabled by default. The Windows release does not start a website API. The URL below is an example and does not point to a live service. Configure only after the server identity and the website backend have been verified. No change to genoryn.io is required to play.

The command deck writes an announcement to the room. The room shows each passenger only the events they may see. For site publication the operator selects **All passengers + website API** and confirms **website**. A separate one-way export writes a new minimal file by atomic replacement every 30 seconds and on publication or cancellation. The website process reads only this file. There is no handler for player records, chat history, voice, account credentials, the operator session, command execution or writes.

A website backend polls the feed. It may also send the same public events to a chat through its own authorized integration. Store the chat provider credential on that backend. Never send the meeting service key to a browser, a Unity client or a chat service. Private invitations stay in the game. Personalized site invitations would require a separately designed identity link and consent.

## Request

```http
GET /v1/meetings HTTP/1.1
Host: meetings.example.invalid:47443
Accept: application/json
```

* Use HTTPS with TLS 1.3 and mutual certificate authentication. The consumer must validate the service certificate chain and host name. The server requires a client certificate signed by its configured client CA, an exact SHA-256 fingerprint of the DER leaf and the configured source IPv4. The site egress address is distinct from the administrator allowlist. Proxies that terminate TLS or change the source address are unsupported.
* The service rejects authorization headers, cookies, request bodies and query strings. It ignores forwarded identity headers. Do not add credentials to URLs. Do not disable certificate checks. No browser CORS policy is enabled.
* Call at most once per 30 seconds from one shared backend worker. One reader is supported. Supply site pages and chat from that worker. The service allows 30 authenticated requests per rolling minute. Enforce an upstream firewall and connection limits before the TLS handshake.
* Use a four-second socket timeout, a separate deadline for each worker job, no automatic redirects and an upper bound of 24,576 bytes. The reader requires one Content-Length and a single application/json media type. It rejects transfer and content encodings, duplicate length headers and incomplete bodies. The service sends uncompressed, fixed-length JSON. Keep both system clocks synchronized. Compare the timestamp against the current time before use.

## Successful response

```json
{
  "version": 1,
  "generated_at": 1798714200,
  "expires_at": 1798714290,
  "meetings": [
    {
      "id": "1a23456789abcdef12345678",
      "starts_at": "2026-12-31T11:00:00Z",
      "title": "Marketing team briefing",
      "room": "Assembly Hall"
    }
  ]
}
```

The example is fictional. 11:00 UTC corresponds to 15:00 in Tbilisi. The timestamp in this sample will expire.

| Field | Contract |
| --- | --- |
| version | Integer 1. Reject unknown schemas. |
| generated_at | Unix seconds when this file was created. A future timestamp beyond five seconds is invalid. |
| expires_at | Unix seconds exactly 90 seconds later. Discard a stale result even during outages. |
| meetings | Full snapshot in start order. Zero to 24 events. Empty is a valid successful response. |
| id | Opaque, unique 24-character lowercase hexadecimal identifier. Never infer identity from it. |
| starts_at | UTC ISO 8601 string ending in Z. Use a named time zone for display. |
| title | Single line Unicode text of 2–48 characters. Render with textContent. Escape for any HTML, Markdown or chat formatting. Disable mentions when forwarding. |
| room | Assembly Hall, Marketing, Engineering, Operations, Community, Studio 01, Studio 02 or Sky Terrace. |

No attendee, count, username, chat text, voice sample or moderation information is included. The operator is responsible for excluding personal information from the title. A meeting remains in the directory for an hour after its start. There is no seat reservation. Space on the Sky Terrace depends on the route.

## Site and chat synchronization

1. On the site host only, configure a directory readable by the dedicated site worker. Place a fully qualified DNS name or canonical IPv4 address matching a certificate subjectAltName, without a port in `feed.host`, the trusted server CA in `feed-ca.crt`, the client certificate chain in `site.crt` and its private key in `site.key`. The example reader uses `/etc/genoryn-site`. Use separate keys for this integration and for administration. Keep the private key mode 0600 and the enclosing directory 0700.
2. Use Python 3.11 or later. Place [meeting_contract.py](../Tools/meeting_contract.py) alongside the reader. Import `poll` from [site_reader.py](../Tools/site_reader.py) and pass a Path to the configuration directory. Its command line example prints public data only. Never make the connection host configurable through a website request.
3. On each valid snapshot replace the website's list atomically. Show the date, explicit time zone and destination. Track chat delivery by meeting ID and destination. For a first deployment decide whether to seed posted IDs to avoid replaying older entries. Use an idempotency key if supported. Recheck visibility immediately before any new chat post. Do not queue unbounded retries.
4. On a later successful snapshot, remove missing IDs. If a future event disappears, mark its prior chat message cancelled where the chat platform supports editing. Expired entries can simply disappear. A changed time is a cancellation followed by a new ID. A transport error or invalid response is never a cancellation.
5. Do not display a cached record after its expiry. Show a temporary unavailable message, suppress bot posts and retry with jitter. Keep minimal operational counters. Do not log key material or raw HTTP headers.

```sh
curl --fail --silent --show-error --max-time 4 --tlsv1.3 \
  --cacert /etc/genoryn-site/feed-ca.crt \
  --cert /etc/genoryn-site/site.crt --key /etc/genoryn-site/site.key \
  https://meetings.example.invalid:47443/v1/meetings
```

## Response handling

| Result | Action |
| --- | --- |
| TLS failure | Stop and verify both chains, certificate uses, expiry, hostname and system time. An absent or untrusted client certificate can fail before HTTP. |
| 200 | Validate size, fields, schema, timestamp and content type before replacing data. The server sets Cache-Control to no-store. |
| 400, 404, 405 | Verify the exact method, path and absence of parameters. |
| 403 | Confirm the consumer egress IP and leaf fingerprint through a trusted channel. Never widen public access to diagnose this. |
| 429 | Wait at least Retry-After seconds. Check for duplicate workers. |
| 503, timeout or invalid response | Stop publishing, honor the last snapshot's expiry and check export health on the private panel. |

## Provision on a verified Linux game host

Complete [game deployment](OPERATIONS.md) first. Keep the optional service disabled unless a site backend is ready. The example units require systemd. The production Linux installation is separate from the Windows loopback tests.

1. In the provider firewall, deny inbound TCP 47443 except from the single fixed site egress IPv4. Prefer a private route. Keep the game gateway separate on its own TLS port and restrict SSH to the operator. The consumer needs no SSH or database privileges.
2. Create a separate system user and group `genoryn-feed` with no login shell. Install [feed.py](../feed.py) under `/opt/genoryn-feed` owned by root. Install [meeting_contract.py](../Tools/meeting_contract.py) at `/opt/genoryn-feed/Tools/meeting_contract.py` with the same ownership. Create `/opt/genoryn-feed/venv` with Python 3.11 or newer. Install a reviewed, patched aiohttp 3.x build and lock its dependencies for that deployment. Keep the code and virtual environment read-only for the service account. Do not add it to the game group.
3. Request separate short-lived certificates from your trusted certificate authority. The feed server leaf needs a subjectAltName matching the site-configured hostname and the serverAuth use. The site reader needs clientAuth. Prefer a dedicated client CA. Generate private keys on their respective machines. Keep CA signing keys offline. Exchange public certificates and verify SHA-256 fingerprints independently.
4. Create `/etc/genoryn-feed` owned by root with group `genoryn-feed` and mode 0750. Use mode 0640, root ownership and this group for these files. Each configuration value takes one line.

| File | Value |
| --- | --- |
| bind.ip | A specific local interface IPv4. Binding all interfaces is refused. |
| site.ip | Exact website worker source IPv4 as seen at the service. |
| feed.crt, feed.key | PEM server chain and matching private key. Never copy the server key to the site. |
| site-ca.crt | PEM CA used for the website client identity. |
| site.sha256 | SHA-256 of the DER client certificate in lowercase hex, no spaces or colons. |

Compute the public fingerprint from the verified site leaf with `openssl x509 -in site.crt -outform DER | openssl dgst -sha256`. Save only the 64 hexadecimal characters. The game and the website must not use the same key pair.

5. From a reviewed staging folder on the host, install the following during a maintenance window. These examples assume the dedicated accounts, certificates, game service and feed virtual environment already exist.

```sh
install -m 0644 Deploy/genoryn-feed.conf /etc/tmpfiles.d/genoryn-feed.conf
systemd-tmpfiles --create /etc/tmpfiles.d/genoryn-feed.conf
install -d -m 0755 /etc/systemd/system/genoryn-world.service.d
install -m 0644 Deploy/export.conf /etc/systemd/system/genoryn-world.service.d/export.conf
install -m 0644 Deploy/genoryn-feed.service /etc/systemd/system/genoryn-feed.service
install -m 0640 -g genoryn-world /dev/null /etc/genoryn-world/export.enabled
systemctl daemon-reload
systemctl restart genoryn-world
systemctl enable --now genoryn-feed
systemctl is-active genoryn-world genoryn-feed
```

The setgid export directory at `/run/genoryn-feed` gives the reader group read and traverse access only. The game uses a temporary file and atomic replacement. The service account has no access to the player store or game configuration. The HTTPS reader rejects missing, malformed, stale or oversized snapshots. If the panel says EXPORT OFFLINE, check the marker file, service restart and directory ownership. The panel reports successful file creation only.

## Validation and incident response

Run `python Tests/feed_test.py` and `python Tests/online.py` on a development machine with the test dependencies installed. The tests use disposable credentials and loopback connections. Verify the production connection separately before announcing availability. Confirm private and train-only titles are absent from the website. Confirm cancellation removes the published entry. Check a missing certificate, wrong IP and an expired export are rejected in staging.

For rotation, provision the next client identity out of band, update the exact fingerprint and restart the feed during a short maintenance window. Restart breaks old TLS connections. Verify the old identity is refused and retire its key. A leaked certificate and key require immediate firewall closure, certificate revocation and replacement. There is no automatic revocation list download. For emergency shutdown stop and disable the feed unit, block the port and remove the export marker during an approved maintenance window. Restart the game service for that change to take effect. A published title may already have been copied by recipients.

For implementation guidance see the [OWASP REST security guide](https://cheatsheetseries.owasp.org/cheatsheets/REST_Security_Cheat_Sheet.html) and [OWASP transport guidance](https://cheatsheetseries.owasp.org/cheatsheets/Transport_Layer_Security_Cheat_Sheet.html).


## Reject invalid publications at both ends

The [feed](../feed.py) and [website reader](../Tools/site_reader.py) both use the [same validator](../Tools/meeting_contract.py). Reject events out of start order, duplicate JSON keys, repeated meeting IDs, unexpected fields, unrecognized room names, unsupported characters and malformed UTC times. A failed check rejects the whole response. Do not display a partial response or reuse an expired list.

Render every title as plain text using an escaping template or a DOM text node. Never insert a title as HTML, execute it as a command or interpret it as a URL or mention. The website worker needs only the dedicated read identity. It must not receive the game operator certificate, release key, player credentials or database access.

An invitation sent to a selected account is private. Do not forward the in-game chat or build a website feed by scraping the passenger calendar. Mark a meeting for website publication only after checking the title and location for private information.
