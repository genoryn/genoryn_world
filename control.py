"""Private browser bridge. No public HTTP socket, third-party resources or browser storage."""
import asyncio, ipaddress, json, os, secrets, ssl, sys, time, webbrowser
from pathlib import Path
from aiohttp import web
from identity import Accounts
from session import Room, PORT, encode
from management import Console
FILES=Path(__file__).resolve().with_name('Control')
LOCAL=ipaddress.ip_address('127.0.0.1')
HEADERS={'Cache-Control':'no-store','Referrer-Policy':'no-referrer','X-Frame-Options':'DENY','X-Content-Type-Options':'nosniff',
         'Content-Security-Policy':"default-src 'none'; script-src 'self'; style-src 'self'; connect-src 'self'; img-src 'self'; form-action 'none'; frame-ancestors 'none'; base-uri 'none'"}

class Bridge:
    def __init__(self,endpoint=None,local=None):
        if bool(endpoint)==bool(local):raise ValueError()
        self.endpoint=endpoint
        self.local=local
        self.key=secrets.token_urlsafe(32)
        self.token=''
        self.until=0
        self.origin=''
        self.running=False
    async def call(self,req):
        if self.local:return await self.local.call(LOCAL,req)
        context=ssl.SSLContext(ssl.PROTOCOL_TLS_CLIENT)
        context.minimum_version=ssl.TLSVersion.TLSv1_3
        context.load_verify_locations(cadata=self.endpoint['certificate'])
        address=str(ipaddress.ip_address(self.endpoint['address']))
        r,w=await asyncio.open_connection(address,47319,ssl=context,server_hostname=address)
        try:
            w.write(encode(dict(req,kind='control')))
            await w.drain()
            return json.loads(await r.readline())
        finally:w.close()
    async def page(self,request):
        if self.origin!='http://'+request.host:raise web.HTTPForbidden()
        name=request.path[1:] or 'index.html'
        mime={'index.html':'text/html','style.css':'text/css','app.js':'text/javascript','train.jpg':'image/jpeg'}
        if name not in mime:raise web.HTTPNotFound()
        return web.Response(body=(FILES/name).read_bytes(),content_type=mime[name],headers=HEADERS)
    async def action(self,request):
        if self.origin!='http://'+request.host or request.headers.get('Origin')!=self.origin or request.content_type!='application/json' or not secrets.compare_digest(request.headers.get('X-Board',''),self.key):
            raise web.HTTPForbidden()
        if self.running:raise web.HTTPTooManyRequests()
        self.running=True
        try:
            msg=await request.json()
            if not isinstance(msg,dict) or len(encode(msg))>1600:raise ValueError()
            if msg.get('action')=='mode':return web.json_response({'local':bool(self.local)},headers=HEADERS)
            if msg.get('action')!='login' and (not self.token or self.until<time.monotonic()):raise ValueError()
            msg['token']=self.token
            answer=await asyncio.wait_for(self.call(msg),10)
            if not answer.get('ok'):raise ValueError()
            token=answer.pop('token',None)
            if token:
                self.token=token
                self.until=time.monotonic()+895
            if msg['action'] in ('logout','revoke','restart'):self.token=''
            return web.json_response(answer,headers=HEADERS)
        except Exception:
            return web.json_response({'ok':False},status=403,headers=HEADERS)
        finally:self.running=False
    async def start(self):
        app=web.Application(client_max_size=2048)
        app.router.add_post('/call',self.action)
        app.router.add_get('/{asset:.*}',self.page)
        self.runner=web.AppRunner(app,access_log=None)
        await self.runner.setup()
        site=web.TCPSite(self.runner,'127.0.0.1',0)
        await site.start()
        self.origin='http://127.0.0.1:'+str(self.runner.addresses[0][1])
        return self.origin+'/#'+self.key

async def main():
    vault=Path(os.environ['LOCALAPPDATA'])/'GenorynWorldOperator'
    service=None
    if '--local' in sys.argv:
        room=Room('',Accounts())
        console=Console(room,LOCAL,json.loads((vault/'operator.json').read_text()),local=True)
        service=asyncio.create_task(room.run('127.0.0.1',PORT))
        await asyncio.sleep(.18)
        if service.done():await service
        bridge=Bridge(local=console)
    else:
        if not (vault/'room.json').exists():raise SystemExit('No verified online room. Use the private local console until deployment.')
        bridge=Bridge(endpoint=json.loads((vault/'room.json').read_text()))
    address=await bridge.start()
    print('Private control. Keep this window open. Ctrl+C closes the service.')
    webbrowser.open(address)
    try:await (service if service else asyncio.sleep(3600))
    finally:await bridge.runner.cleanup()

if __name__=='__main__':
    try:asyncio.run(main())
    except KeyboardInterrupt:pass
    except OSError:sys.exit('Close other local room hosts, then reopen the local console first.')

