#!/bin/sh
# Run as root from a clean, access-controlled upload directory on a verified host.
set -eu
umask 027
test "$(id -u)" = 0
test -s operator.json && test -s approved.sha256
test -s Deploy/genoryn-world.service && test -s gateway.py
python3 - "$1" "$2" <<'PY'
import sys,ipaddress,sqlite3
assert sys.version_info >= (3,11)
assert sqlite3.sqlite_version_info >= (3,35)
for address in sys.argv[1:]:ipaddress.IPv4Address(address)
PY
if ! id genoryn-world >/dev/null 2>&1; then
  useradd --system --user-group --home-dir /var/lib/genoryn-world --no-create-home --shell /usr/sbin/nologin genoryn-world
fi
test "$(id -u genoryn-world)" -ne 0
install -d -m 0755 /opt/genoryn-world
install -d -m 0750 -g genoryn-world /etc/genoryn-world
install -d -m 0700 -o genoryn-world -g genoryn-world /var/lib/genoryn-world
install -m 0644 session.py world.py carriage.py identity.py management.py meetings.py gateway.py /opt/genoryn-world/
python3 -m venv /opt/genoryn-world/venv
/opt/genoryn-world/venv/bin/python -m pip install --only-binary=:all: -r Deploy/requirements.txt
chgrp -R genoryn-world /opt/genoryn-world/venv
chmod -R g+rX /opt/genoryn-world/venv
install -m 0640 -g genoryn-world operator.json approved.sha256 /etc/genoryn-world/
if test -f operator.crt; then install -m 0640 -g genoryn-world operator.crt /etc/genoryn-world/; fi
printf '%s\n' "$2" >/etc/genoryn-world/operator.ip
chown root:genoryn-world /etc/genoryn-world/operator.ip
chmod 0640 /etc/genoryn-world/operator.ip
if [ ! -e /etc/genoryn-world/server.key ]; then
  openssl req -new -x509 -newkey ec -pkeyopt ec_paramgen_curve:P-256 -nodes -days 365 -subj "/CN=Genoryn World" -addext "subjectAltName=IP:$1" -addext "extendedKeyUsage=serverAuth" -addext "basicConstraints=critical,CA:FALSE" -keyout /etc/genoryn-world/server.key -out /etc/genoryn-world/server.crt
fi
openssl x509 -in /etc/genoryn-world/server.crt -noout -checkip "$1"
chown root:genoryn-world /etc/genoryn-world/server.key /etc/genoryn-world/server.crt
chmod 0640 /etc/genoryn-world/server.key /etc/genoryn-world/server.crt
install -m 0644 Deploy/genoryn-world.service /etc/systemd/system/
systemctl daemon-reload
systemctl enable genoryn-world
systemctl restart genoryn-world
systemctl is-active genoryn-world

