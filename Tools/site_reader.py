"""Example backend poll. The connection target and credentials are operator configuration only."""
from pathlib import Path
from http.client import HTTPSConnection
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
from meeting_contract import decode
import json,ssl,time,re

def poll(config:Path):
    host=(config/'feed.host').read_text().strip()
    if not re.fullmatch('[A-Za-z0-9.-]{1,253}',host):raise ValueError('Invalid host')
    ctx=ssl.create_default_context(cafile=str(config/'feed-ca.crt'))
    ctx.minimum_version=ssl.TLSVersion.TLSv1_3
    ctx.load_cert_chain(config/'site.crt',config/'site.key')
    conn=HTTPSConnection(host,47443,timeout=4,context=ctx)
    try:
        conn.request('GET','/v1/meetings',headers={'Accept':'application/json'})
        r=conn.getresponse()
        if r.status!=200 or r.getheader('Content-Type','').split(';')[0]!='application/json':raise ValueError('Feed unavailable')
        buf=r.read(24577)
        if len(buf)>24576:raise ValueError('Oversized response')
        return decode(buf,time.time())
    finally:conn.close()

if __name__=='__main__':
    print(json.dumps(poll(Path('/etc/genoryn-site')),ensure_ascii=False))
