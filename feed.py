"""Site-to-site HTTPS reader. No import of or connection to the game or its account database."""
from collections import deque
import sys
import os,stat
import hashlib,hmac,ipaddress,re,ssl,time
from pathlib import Path
from aiohttp import web
sys.path.insert(0,str(Path(__file__).resolve().parent/'Tools'))
from meeting_contract import decode

HEADERS={'Cache-Control':'no-store','X-Content-Type-Options':'nosniff','Referrer-Policy':'no-referrer'}
def projection(path,now):
    if path.is_symlink():raise ValueError('Invalid export path')
    flags=os.O_RDONLY | getattr(os,'O_NOFOLLOW',0) | getattr(os,'O_NONBLOCK',0) | getattr(os,'O_BINARY',0)
    with os.fdopen(os.open(path,flags),'rb') as stream:
        meta=os.fstat(stream.fileno())
        if not stat.S_ISREG(meta.st_mode) or not 0<meta.st_size<=24576:raise ValueError('Invalid export file')
        return decode(stream.read(24577),now)

def create(config,source):
    allowed=ipaddress.IPv4Address((config/'site.ip').read_text().strip())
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
        if req.raw_path!='/v1/meetings' or req.can_read_body or any(h in req.headers for h in ('Authorization','Cookie','Transfer-Encoding','Content-Encoding')):
            raise web.HTTPBadRequest()
        now=time.monotonic()
        while history and history[0]<now-60:history.popleft()
        if len(history)>=30:raise web.HTTPTooManyRequests(headers={'Retry-After':'60'})
        history.append(now)
        try:data=projection(source,int(time.time()))
        except (OSError,KeyError,TypeError,ValueError,OverflowError,RecursionError):raise web.HTTPServiceUnavailable()
        return web.json_response(data,headers=HEADERS)
    app=web.Application(client_max_size=1024,handler_args={'auto_decompress':False,'keepalive_timeout':8,'max_line_size':1024,'max_field_size':2048})
    app.router.add_get('/v1/meetings',read,allow_head=False)
    return app,ctx

if __name__=='__main__':
    config=Path('/etc/genoryn-feed')
    host=str(ipaddress.IPv4Address((config/'bind.ip').read_text().strip()))
    if host=='0.0.0.0':raise SystemExit('Select one interface')
    app,context=create(config,Path('/run/genoryn-feed/meetings.json'))
    web.run_app(app,host=host,port=47443,access_log=None,ssl_context=context,backlog=16)
