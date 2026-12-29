"""Example backend poll. The connection target and credentials are operator configuration only."""
from pathlib import Path
from http.client import HTTPSConnection
from datetime import datetime,timezone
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
        data=json.loads(buf)
    finally:conn.close()
    now=time.time()
    if set(data)!={'generated_at','expires_at','version','meetings'} or data['version']!=1:raise ValueError()
    if not data['generated_at']-5<=now<data['expires_at'] or data['expires_at']-data['generated_at']!=90:raise ValueError()
    if not isinstance(data['meetings'],list) or len(data['meetings'])>24:raise ValueError()
    for m in data['meetings']:
        if set(m)!={'id','title','starts_at','room'} or not re.fullmatch('[0-9a-f]{24}',m['id']):raise ValueError()
        if not 2<=len(m['title'])<=48 or not isinstance(m['title'],str) or not re.fullmatch('[A-Za-z0-9 ]{1,30}',m['room']):raise ValueError()
        if not m['starts_at'].endswith('Z') or datetime.fromisoformat(m['starts_at']).tzinfo!=timezone.utc:raise ValueError()
    return data

if __name__=='__main__':
    print(json.dumps(poll(Path('/etc/genoryn-site')),ensure_ascii=False))
