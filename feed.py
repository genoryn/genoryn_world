"""Site-to-site HTTPS reader. No import of or connection to the game or its account database."""
from collections import deque
from datetime import datetime
import hashlib,hmac,ipaddress,json,re,ssl,time
from pathlib import Path
from aiohttp import web

HEADERS={'Cache-Control':'no-store','X-Content-Type-Options':'nosniff','Referrer-Policy':'no-referrer'}
def projection(path,now):
    if path.is_symlink() or path.stat().st_size>24576:raise ValueError()
    data=json.loads(path.read_bytes())
    if set(data)!={'version','generated_at','expires_at','meetings'} or data['version']!=1:raise ValueError()
    start,end=data['generated_at'],data['expires_at']
    if type(start)!=int or type(end)!=int or not start-5<=now<end or end-start!=90:raise ValueError()
    if not isinstance(data['meetings'],list) or len(data['meetings'])>24:raise ValueError()
    for m in data['meetings']:
        if set(m)!={'id','starts_at','title','room'}:raise ValueError()
        if not re.fullmatch('[0-9a-f]{24}',m['id']):raise ValueError()
        if not re.fullmatch(r'\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}Z',m['starts_at']):raise ValueError()
        datetime.fromisoformat(m['starts_at'])
        if not isinstance(m['title'],str) or not 2<=len(m['title'])<=48 or not re.fullmatch('[A-Za-z0-9 ]{1,30}',m['room']):raise ValueError()
    return data

def create(config,source):
    allowed=ipaddress.ip_address((config/'site.ip').read_text().strip())
    fingerprint=(config/'site.sha256').read_text().strip()
    if not re.fullmatch('[a-f0-9]{64}',fingerprint):raise ValueError('Expected a client leaf fingerprint')
    ctx=ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
    ctx.minimum_version=ssl.TLSVersion.TLSv1_3
    ctx.load_cert_chain(config/'feed.crt',config/'feed.key')
    ctx.load_verify_locations(cafile=str(config/'site-ca.crt'))
    ctx.verify_mode=ssl.CERT_REQUIRED
    history=deque()
    async def read(req):
        transport=req.transport
        tls=transport.get_extra_info('ssl_object')
        if not tls or ipaddress.ip_address(transport.get_extra_info('peername')[0])!=allowed:raise web.HTTPForbidden()
        certificate=tls.getpeercert(binary_form=True)
        if not certificate or not hmac.compare_digest(hashlib.sha256(certificate).hexdigest(),fingerprint):raise web.HTTPForbidden()
        if req.raw_path!='/v1/meetings' or req.can_read_body:raise web.HTTPBadRequest()
        now=time.monotonic()
        while history and history[0]<now-60:history.popleft()
        if len(history)>=30:raise web.HTTPTooManyRequests(headers={'Retry-After':'60'})
        history.append(now)
        try:data=projection(source,int(time.time()))
        except (OSError,KeyError,TypeError,ValueError,OverflowError,RecursionError):raise web.HTTPServiceUnavailable()
        return web.json_response(data,headers=HEADERS)
    app=web.Application(client_max_size=1024,handler_args={'keepalive_timeout':8,'max_line_size':1024,'max_field_size':2048})
    app.router.add_get('/v1/meetings',read,allow_head=False)
    return app,ctx

if __name__=='__main__':
    config=Path('/etc/genoryn-feed')
    host=str(ipaddress.IPv4Address((config/'bind.ip').read_text().strip()))
    if host=='0.0.0.0':raise SystemExit('Select one interface')
    app,context=create(config,Path('/run/genoryn-feed/meetings.json'))
    web.run_app(app,host=host,port=47443,access_log=None,ssl_context=context,backlog=16)
