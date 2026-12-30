"""Disposable client identities, an actual HTTPS socket and separated calendar audiences."""
import sys,time,datetime as dt,tempfile,unittest,ipaddress,ssl,hashlib,json,asyncio,secrets
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from aiohttp import web,ClientSession,ClientError
from cryptography import x509
from cryptography.hazmat.primitives.asymmetric import ec
from cryptography.hazmat.primitives import hashes,serialization
from feed import create,projection
from management import Console
from session import Room,Guest
from identity import Accounts

class Sink:
    def __init__(self):
        self.messages=[]
        self.transport=self
    def write(self,data):self.messages.append(json.loads(data))
    def get_write_buffer_size(self):return 0
    def close(self):pass

def cert(path,name,issuer=None,client=True):
    key=ec.generate_private_key(ec.SECP256R1())
    label=x509.Name([x509.NameAttribute(x509.NameOID.COMMON_NAME,name)])
    t=dt.datetime.now(dt.timezone.utc)
    spec=(x509.CertificateBuilder().subject_name(label).issuer_name(issuer[0].subject if issuer else label)
        .public_key(key.public_key()).serial_number(x509.random_serial_number()).not_valid_before(t-dt.timedelta(minutes=1))
        .not_valid_after(t+dt.timedelta(days=1)).add_extension(x509.BasicConstraints(ca=not issuer,path_length=None),True))
    spec=spec.add_extension(x509.SubjectKeyIdentifier.from_public_key(key.public_key()),False)
    spec=spec.add_extension(x509.AuthorityKeyIdentifier.from_issuer_public_key((issuer[1] if issuer else key).public_key()),False)
    spec=spec.add_extension(x509.KeyUsage(True,False,False,False,False,not issuer,not issuer,False,False),True)
    if issuer:
        spec=spec.add_extension(x509.ExtendedKeyUsage([x509.oid.ExtendedKeyUsageOID.CLIENT_AUTH if client else x509.oid.ExtendedKeyUsageOID.SERVER_AUTH]),False)
        if not client:spec=spec.add_extension(x509.SubjectAlternativeName([x509.IPAddress(ipaddress.ip_address('127.0.0.1'))]),False)
    c=spec.sign(issuer[1] if issuer else key,hashes.SHA256())
    (path/(name+'.crt')).write_bytes(c.public_bytes(serialization.Encoding.PEM))
    (path/(name+'.key')).write_bytes(key.private_bytes(serialization.Encoding.PEM,serialization.PrivateFormat.PKCS8,serialization.NoEncryption()))
    return c,key

class CalendarTests(unittest.IsolatedAsyncioTestCase):
    def setUp(self):
        self.tmp=tempfile.TemporaryDirectory()
        self.path=Path(self.tmp.name)
        self.file=self.path/'meetings.json'
        self.room=Room('',Accounts(self.path/'db'))
        self.console=Console(self.room,ipaddress.ip_address('127.0.0.1'),dict(codes=[]),export=self.path)
        for i,name in enumerate(('First','Second','Zarazi')):
            if i<2:self.room.accounts.enter('register',name,secrets.token_urlsafe(20))
            g=Guest(i+1,Sink(),i==2)
            g.alias=name
            self.room.clients[i+1]=g
        self.a,self.b,self.z=self.room.clients.values()
    def tearDown(self):self.tmp.cleanup()
    def add(self,scope,text='Team meeting',**kwargs):
        fields=dict(action='schedule',scope=scope,title=text,starts=int(time.time())+900,room='Assembly Hall',confirm=scope,invited=['First'] if scope=='selected' else [])
        self.console.change(fields|kwargs)
    def test_boundaries(self):
        for kw in (dict(confirm='train'),dict(starts=0),dict(invited=['Missing']),dict(room='Unknown'),dict(invited=[])):
            with self.assertRaises(ValueError):self.add('selected',**kw)
        for text in ('<img>','@Everyone','bad\nnews','Z'*49):
            with self.assertRaises(ValueError):self.add('website',text)
        with self.assertRaises(ValueError):self.add('website',invited=['First'])
        self.add('selected','Private briefing')
        self.assertFalse(self.b.writer.messages)
        self.assertIn('Private briefing',self.a.writer.messages[0]['detail'])
        self.assertIn('Private briefing',self.z.writer.messages[0]['detail'])
        self.add('train','Train only')
        self.add('website','Site briefing')
        self.assertNotIn('Private briefing',str(self.b.writer.messages))
        book=projection(self.file,int(time.time()))
        self.assertEqual([m['title'] for m in book['meetings']],['Site briefing'])
        self.assertNotIn('First',str(book))
        self.assertNotIn('invited',str(book))
        with self.assertRaises(ValueError):projection(self.file,int(time.time())+100)
        mid=book['meetings'][0]['id']
        self.console.change(dict(action='cancel',confirm=mid,id=mid))
        self.assertFalse(projection(self.file,int(time.time()))['meetings'])
        self.console.change(dict(action='rename',name='First',new='Renamed'))
        self.assertIn('Renamed',str(self.console.meetings.rows))
        self.console.change(dict(action='delete',name='Renamed',confirm='Renamed'))
        self.assertNotIn('Private briefing',str(self.console.meetings.rows))
    def test_strict_contract(self):
        from Tools.site_reader import decode
        self.add('website','Project news')
        data=json.loads(self.file.read_bytes())
        for key,value in [('room','Unknown'),('title','<script>'),('title','one\nline'),('invited',['User']),('starts_at','tomorrow')]:
            broken=dict(data,meetings=[dict(data['meetings'][0],**{key:value})])
            with self.assertRaises(ValueError):decode(json.dumps(broken).encode(),int(time.time()))
        data['meetings']*=2
        with self.assertRaises(ValueError):decode(json.dumps(data).encode(),int(time.time()))
        with self.assertRaises(ValueError):decode(b'{"version":1,"version":1}',int(time.time()))
        with self.assertRaises(ValueError):decode(b' '*24577,int(time.time()))

    def test_reader_contract(self):
        from Tools.site_reader import response_data,endpoint
        from email.message import Message
        from io import BytesIO
        for name in ('http://example.invalid','host:80','x..org','127.1','bad@host.org','a/route','-.invalid'):
            with self.assertRaises(ValueError):endpoint(name)
        self.assertEqual(endpoint('meetings.example.invalid'),'meetings.example.invalid')
        self.add('website','Valid title')
        data=json.loads(self.file.read_bytes())
        def response(record, length=None):
            body=json.dumps(record).encode()
            r=BytesIO(body)
            r.status=200
            r.headers=Message()
            r.headers['Content-Type']='application/json'
            r.headers['Content-Length']=length or str(len(body))
            return r
        self.assertEqual(response_data(response(data)),data)
        for length in ('24577','9999','0','-1','1'):
            with self.assertRaises(ValueError):response_data(response(data,length))
        for name,value in [('Content-Type','text/html'),('Content-Length','30'),('Transfer-Encoding','chunked'),('Content-Encoding','gzip')]:
            r=response(data)
            r.headers[name]=value
            with self.assertRaises(ValueError):response_data(r)
        for shift in (-120,60):
            wrong=dict(data,generated_at=data['generated_at']+shift,expires_at=data['expires_at']+shift)
            with self.assertRaises(ValueError):response_data(response(wrong))
        record=data['meetings'][0]
        for alt in [dict(record,invited=['First']),dict(record,scope='selected'),dict(record,title='@everyone')]:
            with self.assertRaises(ValueError):response_data(response(dict(data,meetings=[alt])))
        moved=dict(record,id='0'*24,starts_at=dt.datetime.fromtimestamp(int(time.time())+500,dt.timezone.utc).strftime('%Y-%m-%dT%H:%M:%SZ'))
        with self.assertRaises(ValueError):response_data(response(dict(data,meetings=[record,moved])))

    async def test_mtls(self):
        p=self.path
        root=cert(p,'site-ca')
        cert(p,'feed',root,False)
        good=cert(p,'reader',root)[0]
        cert(p,'other',root)
        (p/'site.sha256').write_text(good.fingerprint(hashes.SHA256()).hex())
        self.add('website','Event')
        async def exercise(ip,wrong_ip=False):
            (p/'site.ip').write_text(ip)
            app,tls=create(p,self.file)
            runner=web.AppRunner(app,access_log=None)
            await runner.setup()
            try:
                await web.TCPSite(runner,'127.0.0.1',0,ssl_context=tls).start()
                url='https://127.0.0.1:'+str(runner.addresses[0][1])+'/v1/meetings'
                def client(name):
                    ctx=ssl.create_default_context(cafile=str(p/'site-ca.crt'))
                    if name:ctx.load_cert_chain(p/(name+'.crt'),p/(name+'.key'))
                    return ctx
                async with ClientSession() as s:
                    ctx=client('reader')
                    r=await s.get(url,ssl=ctx,headers={'X-Forwarded-For':ip})
                    if wrong_ip:
                        self.assertEqual(r.status,403)
                        return
                    self.assertEqual(r.status,200)
                    self.assertEqual((await r.json())['meetings'][0]['title'],'Event')
                    self.assertEqual((await s.get(url,ssl=client('other'))).status,403)
                    with self.assertRaises((ClientError,OSError,asyncio.TimeoutError)):await s.get(url,ssl=client(''),timeout=3)
                    from Tools import site_reader
                    from unittest.mock import patch
                    import shutil
                    (p/'feed.host').write_text('127.0.0.1')
                    for old,new in [('site-ca.crt','feed-ca.crt'),('reader.crt','site.crt'),('reader.key','site.key')]:
                        shutil.copyfile(p/old,p/new)
                    def loopback(host,port,**kw):
                        self.assertEqual((host,port),('127.0.0.1',47443))
                        return original(host,runner.addresses[0][1],**kw)
                    original=site_reader.HTTPSConnection
                    with patch.object(site_reader,'HTTPSConnection',loopback):
                        result=await asyncio.to_thread(site_reader.poll,p)
                        self.assertEqual([m['title'] for m in result['meetings']],['Event'])
                    for h in ('Cookie','Authorization'):
                        self.assertEqual((await s.get(url,ssl=ctx,headers={h:'ignored'})).status,400)
                    self.assertEqual((await s.head(url,ssl=ctx)).status,405)
                    self.assertEqual((await s.post(url,ssl=ctx)).status,405)
                    self.assertEqual((await s.get(url+'?user=x',ssl=ctx)).status,400)
                    self.assertEqual((await s.get(url+'/admin',ssl=ctx)).status,404)
                    self.file.write_text('{}')
                    self.assertEqual((await s.get(url,ssl=ctx)).status,503)
                    for _ in range(29):r=await s.get(url,ssl=ctx)
                    self.assertEqual(r.status,429)
            finally:await runner.cleanup()
        await exercise('192.0.2.1',True)
        await exercise('127.0.0.1')

if __name__=='__main__':unittest.main()
