"""Hold the TLS session outside Unity. The game gets only a random loopback capability."""
import asyncio,ipaddress,json,os,secrets,ssl,subprocess,sys
from pathlib import Path

def spawn(exe,port,nonce,ticket=""):
    env={k:v for k,v in os.environ.items() if k.upper() in ('TEMP','TMP','SYSTEMROOT','USERPROFILE','HOMEDRIVE','HOMEPATH','APPDATA','LOCALAPPDATA','WINDIR','PROGRAMDATA','PROGRAMFILES','PUBLIC','USERNAME','COMPUTERNAME','SYSTEMDRIVE','NUMBER_OF_PROCESSORS','PROCESSOR_ARCHITECTURE')}
    env.update(GNRWORLD_HOST='127.0.0.1',GNRWORLD_PORT=str(port),GNRWORLD_CODE=nonce,GNRWORLD_TICKET=ticket)
    if getattr(sys,'frozen',False):
        import ctypes
        ctypes.windll.kernel32.SetDllDirectoryW(None)
    return subprocess.Popen([str(exe),'-screen-fullscreen','1','-window-mode','borderless'],cwd=str(exe.parent),env=env)

async def authenticate(endpoint,build,credentials):
    address=str(ipaddress.ip_address(endpoint['address']))
    ctx=ssl.SSLContext(ssl.PROTOCOL_TLS_CLIENT)
    ctx.minimum_version=ssl.TLSVersion.TLSv1_3
    ctx.load_verify_locations(cadata=endpoint['certificate'])
    r,w=await asyncio.wait_for(asyncio.open_connection(address,endpoint.get('port',47319),ssl=ctx,server_hostname=address),10)
    try:
        w.write(json.dumps(dict(credentials,build=build)).encode()+b'\n')
        await w.drain()
        if json.loads(await asyncio.wait_for(r.readline(),14))!={'kind':'ready'}:raise ValueError('Denied')
        return r,w
    except BaseException:
        w.close()
        raise

async def pump(src,dst):
    while buf:=await src.read(32768):
        dst.write(buf)
        await dst.drain()

async def bridge(up,down,exe,ready,start=spawn):
    nonce=secrets.token_urlsafe(32)
    used=asyncio.Event()
    finished=asyncio.Event()
    async def loopback(r,w):
        try:
            hello=json.loads(await asyncio.wait_for(r.readline(),5))
            if not isinstance(hello,dict) or hello.get('kind')!='join' or not secrets.compare_digest(hello.get('code',''),nonce) or used.is_set():return
            used.set()
            down.write(json.dumps(dict(kind='join',revision=34,code='',ticket='')).encode()+b'\n')
            await down.drain()
            pipes=[asyncio.create_task(pump(up,w)),asyncio.create_task(pump(r,down))]
            try:await asyncio.wait(pipes,return_when=asyncio.FIRST_COMPLETED)
            finally:
                for task in pipes:task.cancel()
                await asyncio.gather(*pipes,return_exceptions=True)
        except (OSError,ValueError,TypeError,TimeoutError):pass
        finally:
            w.close()
            if used.is_set() and 'pipes' in locals():finished.set()
    try:
        async with await asyncio.start_server(loopback,'127.0.0.1',0,limit=2048) as server:
            child=start(exe,server.sockets[0].getsockname()[1],nonce)
            ready()
            await asyncio.wait_for(used.wait(),52)
            server.close()
            await finished.wait()
    finally:down.close()

async def room(credentials,endpoint,build,exe,ready):
    if endpoint:
        up,down=await authenticate(endpoint,build,credentials)
        del credentials
        await bridge(up,down,exe,ready)
    else:
        from identity import Accounts
        from session import Room,PORT
        accounts=Accounts()
        if credentials['mode']=='keeper':raise ValueError('Online only')
        ticket=accounts.enter(credentials['mode'],credentials['name'],credentials['password'])
        del credentials
        def start():
            spawn(exe,PORT,'',ticket)
            ready()
        try:await Room('',accounts).run('127.0.0.1',PORT,start)
        except OSError as e:
            if e.errno not in (10048,98):raise
            start()
