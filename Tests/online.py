"""Isolated TLS 1.3 room, identity, movement, voice routing and signed update regression tests."""
from pathlib import Path
import asyncio,unittest,sys,tempfile,ipaddress,json,datetime as dt,ssl,base64,secrets
from unittest.mock import patch
ROOT=Path(__file__).resolve().parents[1]
sys.path[:0]=[str(ROOT),str(ROOT/'Release')]
from cryptography import x509
from cryptography.hazmat.primitives.asymmetric import ec,ed25519
from cryptography.hazmat.primitives import hashes,serialization
from identity import PH,digest
from session import encode
from gateway import Gateway
import relay,trust

def enroll(root):
    k=ec.generate_private_key(ec.SECP256R1())
    name=x509.Name([x509.NameAttribute(x509.NameOID.COMMON_NAME,'Test operator')])
    now=dt.datetime.now(dt.timezone.utc)
    signed=(x509.CertificateBuilder().subject_name(name).issuer_name(name).public_key(k.public_key())
        .serial_number(x509.random_serial_number()).not_valid_before(now-dt.timedelta(minutes=1))
        .not_valid_after(now+dt.timedelta(hours=1)).add_extension(x509.BasicConstraints(ca=False,path_length=None),True)
        .add_extension(x509.ExtendedKeyUsage([x509.oid.ExtendedKeyUsageOID.CLIENT_AUTH]),True).sign(k,hashes.SHA256()))
    (root/'operator.crt').write_bytes(signed.public_bytes(serialization.Encoding.PEM))
    (root/'operator.key').write_bytes(k.private_bytes(serialization.Encoding.PEM,serialization.PrivateFormat.PKCS8,serialization.NoEncryption()))
def workstation(root):
    verify=ssl.SSLContext.load_verify_locations
    def configure(ctx,*a,**kw):
        verify(ctx,*a,**kw)
        if ctx.protocol==ssl.PROTOCOL_TLS_CLIENT:ctx.load_cert_chain(root/'operator.crt',root/'operator.key')
    return patch.object(ssl.SSLContext,'load_verify_locations',configure)
def prepare(root):
    enroll(root)
    k=ec.generate_private_key(ec.SECP256R1())
    name=x509.Name([x509.NameAttribute(x509.NameOID.COMMON_NAME,'Temporary room')])
    now=dt.datetime.now(dt.timezone.utc)
    cert=(x509.CertificateBuilder().subject_name(name).issuer_name(name).public_key(k.public_key())
        .serial_number(x509.random_serial_number()).not_valid_before(now-dt.timedelta(minutes=1))
        .not_valid_after(now+dt.timedelta(days=1)).add_extension(x509.BasicConstraints(ca=False,path_length=None),True)
        .add_extension(x509.SubjectAlternativeName([x509.IPAddress(ipaddress.ip_address('127.0.0.1'))]),False)
        .sign(k,hashes.SHA256()))
    (root/'server.crt').write_bytes(cert.public_bytes(serialization.Encoding.PEM))
    (root/'server.key').write_bytes(k.private_bytes(serialization.Encoding.PEM,serialization.PrivateFormat.PKCS8,serialization.NoEncryption()))
    (root/'operator.ip').write_text('127.0.0.1')
    (root/'approved.sha256').write_text('a'*64)
    (root/'operator.json').write_text(json.dumps({'verifier':PH.hash('unit-test-passphrase'),'codes':[digest('unit-otp')]}))
    return {'address':'127.0.0.1','certificate':(root/'server.crt').read_text()}

class RoomTests(unittest.IsolatedAsyncioTestCase):
    async def asyncSetUp(self):
        self.tmp=tempfile.TemporaryDirectory()
        root=Path(self.tmp.name)
        self.endpoint=prepare(root)
        self.g=Gateway(root/'db',root)
        self.server=await asyncio.start_server(self.g.accept,'127.0.0.1',47319,ssl=self.g.context,limit=2048)
        self.sockets=[]
    async def asyncTearDown(self):
        for w in self.sockets:w.close()
        await asyncio.sleep(.08)
        self.server.close()
        await self.server.wait_closed()
        self.tmp.cleanup()
    async def join(self,name='Zarazi',mode='keeper',otp='unit-otp',build='a'*64,password='unit-test-passphrase'):
        import contextlib
        with workstation(Path(self.tmp.name)) if mode=='keeper' else contextlib.nullcontext():
            r,w=await relay.authenticate(self.endpoint,build,dict(name=name,mode=mode,password=password,otp=otp))
        self.sockets.append(w)
        self.assertEqual(w.get_extra_info('ssl_object').version(),'TLSv1.3')
        w.write(encode(dict(kind='join',revision=34,code='',ticket='',keeper=True)))
        ans=json.loads(await asyncio.wait_for(r.readline(),3))
        self.assertEqual(ans['kind'],'welcome')
        w.write(encode(dict(kind='pose',x=ans['x'],y=ans['y'],z=ans['z'],yaw=0)))
        await asyncio.sleep(.03)
        return r,w,ans
    async def test_passenger_upgrade_window(self):
        import time
        root=Path(self.tmp.name)
        rule=dict(current='a'*64,previous='b'*64,until=int(time.time())+300)
        (root/'rollout.json').write_text(json.dumps(rule))
        staged=Gateway(root/'db',root)
        self.g.previous_build=staged.previous_build
        self.g.previous_until=staged.previous_until
        with self.assertRaises(ValueError):await self.join(build='b'*64)
        with self.assertRaises(ValueError):await self.join(name='VisitorD',mode='register',build='c'*64)
        _,_,p=await self.join(name='VisitorD',mode='register',build='b'*64)
        self.assertFalse(p['keeper'])
        self.g.previous_until=time.time()-1
        with self.assertRaises(ValueError):await self.join(name='VisitorD',mode='login',build='b'*64)
        await self.join(name='VisitorE',mode='register')
        rule['current']='d'*64
        (root/'rollout.json').write_text(json.dumps(rule))
        self.assertIsNone(Gateway(root/'db',root).previous_build)

    async def test_role_ip_replay_and_voice(self):
        with self.assertRaises(ValueError):await self.join(build='b'*64)
        with self.assertRaises(ValueError):await self.join(otp='unused')
        self.g.ip=ipaddress.ip_address('192.0.2.1')
        with self.assertRaises(ValueError):await self.join()
        self.g.ip=ipaddress.ip_address('127.0.0.1')
        h,hw,a=await self.join()
        self.assertTrue(a['keeper'])
        with self.assertRaises(ValueError):await self.join()
        r,w,b=await self.join('SkyWindow','register')
        self.assertFalse(b['keeper'])
        sample=base64.b64encode(bytes(640)).decode()
        w.write(encode(dict(kind='voice',pcm=sample)))
        result=json.loads(await asyncio.wait_for(h.readline(),2))
        self.assertEqual((result['kind'],result['pcm']),('voice',sample))
        self.assertFalse(result['announcement'])
        hw.write(encode(dict(kind='chat',detail='Welcome')))
        self.assertTrue(json.loads(await asyncio.wait_for(r.readline(),2))['keeper'])
    async def test_call_and_pa_on_room_transport(self):
        # No live credentials or network peers. Position both test users next to
        # seats as a fixture, then go through the actual TLS message handlers.
        from session import seat_location
        async def receive(reader):
            return json.loads(await asyncio.wait_for(reader.readline(),2))
        h,hw,host=await self.join()
        r,w,passenger=await self.join('UpperRidge','register')
        self.assertTrue(host['canRise'])
        self.assertFalse(passenger['canRise'])
        for desc,reader,writer,n in [(host,h,hw,101),(passenger,r,w,1)]:
            g=self.g.room.clients[desc['id']]
            x,y,z=seat_location(n)
            g.x,g.y,g.z=x,y,z-.4
            writer.write(encode(dict(kind='sit',seat=n)))
            self.assertEqual((await receive(reader))['hall'],n)
        w.write(encode(dict(kind='rise',keeper=True,seat=101)))
        silent=base64.b64encode(bytes(640)).decode()
        w.write(encode(dict(kind='voice',pcm=silent,announcement=True)))
        self.assertTrue((await receive(h))['question'])
        self.assertEqual(self.g.room.clients[passenger['id']].hall,1)
        hw.write(encode(dict(kind='voice',pcm=silent)))
        self.assertTrue((await receive(r))['announcement'])
        hw.write(encode(dict(kind='rise')))
        self.assertEqual((await receive(r))['hall'],0)
        self.assertEqual((await receive(h))['hall'],101)
        hw.write(encode(dict(kind='leave')))
        self.assertEqual((await receive(h))['hall'],0)
        hw.write(encode(dict(kind='voice',pcm=silent,announcement=True)))
        hw.write(encode(dict(kind='chat',detail='test marker')))
        self.assertEqual((await receive(r))['kind'],'chat')

    async def test_operator_needs_enrolled_device(self):
        with self.assertRaises(ValueError):
            await relay.authenticate(self.endpoint,'a'*64,dict(name='Zarazi',mode='keeper',password='unit-test-passphrase',otp='unit-otp'))
    async def test_deleted_login_cannot_inherit_new_owner(self):
        r,w=await relay.authenticate(self.endpoint,'a'*64,dict(mode='register',name='Seat001',password='synthetic-phrase'))
        self.sockets.append(w)
        self.g.console.change(dict(action='delete',name='Seat001',confirm='Seat001'))
        self.g.accounts.enter('register','Seat001',secrets.token_urlsafe(21))
        w.write(encode(dict(kind='join',revision=34,code='',ticket='')))
        await w.drain()
        self.assertEqual(json.loads(await r.readline())['kind'],'denied')
    async def test_mixed_certificate_input(self):
        path=Path(self.tmp.name)/'server.crt'
        path.write_bytes(path.read_bytes()+(path.parent/'server.key').read_bytes())
        with self.assertRaises(ValueError):trust.room_identity(path)
    async def test_wrong_certificate(self):
        with tempfile.TemporaryDirectory() as tmp:
            with self.assertRaises(ssl.SSLCertVerificationError):
                await relay.authenticate(prepare(Path(tmp)),'a'*64,{})
    async def test_relay(self):
        reader,writer=await relay.authenticate(self.endpoint,'a'*64,dict(mode='register',name='WindowGuest',password='synthetic-phrase'))
        result=asyncio.get_running_loop().create_future()
        async def player(port,secret):
            r,w=await asyncio.open_connection('127.0.0.1',port)
            w.write(encode(dict(kind='join',code=secret)))
            result.set_result(json.loads(await asyncio.wait_for(r.readline(),3)))
            w.close()
        def start(exe,port,secret):asyncio.create_task(player(port,secret))
        await asyncio.wait_for(relay.bridge(reader,writer,None,lambda:None,start),5)
        self.assertEqual((await result)['alias'],'WindowGuest')

class Updates(unittest.TestCase):
    def test_inventory(self):
        k=ed25519.Ed25519PrivateKey.generate()
        def sign(obj):
            data=json.dumps(obj).encode()
            return json.dumps({'payload':base64.b64encode(data).decode(),'signature':base64.b64encode(k.sign(data)).decode()}).encode()
        with tempfile.TemporaryDirectory() as folder,patch.object(trust,'PUBLIC',k.public_key().public_bytes_raw()):
            p=Path(folder)
            (p/'game').write_text('installed')
            s=sign(dict(product=trust.PRODUCT,version=trust.VERSION,kind='inventory',files=trust.inventory(p)))
            (p/'inventory.json').write_bytes(s)
            self.assertTrue(trust.integrity(p))
            (p/'foreign.dll').write_text('unexpected')
            with self.assertRaises(ValueError):trust.integrity(p)
            (p/'foreign.dll').unlink()
            (p/'game').write_text('changed')
            with self.assertRaises(ValueError):trust.integrity(p)
            with self.assertRaises(ValueError):trust.verify(s,'channel')
            with self.assertRaises(ValueError):trust.download(dict(version='0.1.0'),None)
            obj=json.loads(s)
            obj['payload']=base64.b64encode(b'{}').decode()
            from cryptography.exceptions import InvalidSignature
            with self.assertRaises(InvalidSignature):trust.verify(json.dumps(obj),'inventory')

if __name__=='__main__':unittest.main()
