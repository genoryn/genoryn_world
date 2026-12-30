"""Backend-only poll of a fixed, mutually authenticated public calendar."""
from pathlib import Path
from http.client import HTTPSConnection
import ipaddress
import json
import re
import ssl
import sys
import time

sys.path.insert(0, str(Path(__file__).resolve().parent))
from meeting_contract import decode

LIMIT = 24576


def endpoint(value):
    """Require a plain, preconfigured DNS name or one canonical IPv4 address."""
    if re.fullmatch(r'[0-9.]+', value):
        return str(ipaddress.IPv4Address(value))
    labels = value.split('.')
    if not (1 < len(labels) and len(value) <= 253 and re.search('[A-Za-z]', labels[-1])):
        raise ValueError('Invalid feed hostname')
    if not all(re.fullmatch(r'[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?', label) for label in labels):
        raise ValueError('Invalid feed hostname')
    return value


def response_data(response):
    if response.status != 200:
        raise ValueError('Feed unavailable')
    headers = response.headers
    types = headers.get_all('Content-Type', [])
    if len(types) != 1 or types[0].partition(';')[0].strip().lower() != 'application/json':
        raise ValueError('Invalid feed type')
    sizes = headers.get_all('Content-Length', [])
    if 'Transfer-Encoding' in headers or 'Content-Encoding' in headers:
        raise ValueError('Unexpected feed encoding')
    if len(sizes) != 1 or not re.fullmatch('[1-9][0-9]{0,4}', sizes[0]) or int(sizes[0]) > LIMIT:
        raise ValueError('Invalid feed length')
    size = int(sizes[0])
    body = response.read(size)
    if len(body) != size:
        raise ValueError('Incomplete feed')
    return decode(body, time.time())


def poll(config: Path):
    host = endpoint((config / 'feed.host').read_text(encoding='ascii').strip())
    ctx = ssl.create_default_context(cafile=str(config / 'feed-ca.crt'))
    ctx.minimum_version = ssl.TLSVersion.TLSv1_3
    ctx.hostname_checks_common_name = False
    ctx.load_cert_chain(config / 'site.crt', config / 'site.key')
    conn = HTTPSConnection(host, 47443, timeout=4, context=ctx)
    try:
        conn.request('GET', '/v1/meetings', headers={'Accept': 'application/json', 'Connection': 'close'})
        with conn.getresponse() as response:
            return response_data(response)
    finally:
        conn.close()


if __name__ == '__main__':
    print(json.dumps(poll(Path('/etc/genoryn-site')), ensure_ascii=False))
