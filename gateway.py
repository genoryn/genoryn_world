"""TLS-only public ingress. Keep the private LAN host out of the service unit."""
import asyncio
from management import Console
import sqlite3,hmac
from collections import OrderedDict,deque
import ipaddress
import json
import os
from pathlib import Path
import ssl
import time
from argon2.exceptions import VerifyMismatchError
from identity import Accounts,PH,digest
from session import Room,encode

class Gateway:
    def __init__(self,root,settings):
        self.context=ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
        self.context.minimum_version=ssl.TLSVersion.TLSv1_3
        self.context.load_cert_chain(settings/'server.crt',settings/'server.key')
        # Only the issued workstation certificate may request a privileged role.
        # Players do not need a certificate. Missing enrollment disables privileged requests.
        self.device=None
        enrollment=settings/'operator.crt'
        if enrollment.is_file():
            pem=enrollment.read_text('ascii')
            self.device=ssl.PEM_cert_to_DER_cert(pem)
            self.context.load_verify_locations(cadata=pem)
            self.context.verify_mode=ssl.CERT_OPTIONAL
        self.admin=json.loads((settings/'operator.json').read_text())
        self.build=(settings/'approved.sha256').read_text().strip()
        if len(self.build)!=64 or any(c not in '0123456789abcdef' for c in self.build):
            raise ValueError('Invalid approved build')
        # During a compatible rollout allow one previous digest for a short,
        # absolute window. Reboots cannot renew it. Never inherit it on upgrade.
        self.previous_build=None
        self.previous_until=0
        transition=settings/'rollout.json'
        if transition.is_file():
            rule=json.loads(transition.read_text('ascii'))
            if rule.get('current')==self.build:
                old=rule['previous']
                until=rule['until']
                if (not isinstance(old,str) or len(old)!=64 or
                    any(c not in '0123456789abcdef' for c in old) or
                    type(until) is not int or until>time.time()+3600):
                    raise ValueError('Invalid rollout rule')
                self.previous_build=old
                self.previous_until=until
        self.ip=ipaddress.ip_address((settings/'operator.ip').read_text().strip())
        self.accounts=Accounts(root)
        with self.accounts.connect() as db:
            db.executemany('INSERT OR IGNORE INTO codes(fingerprint) VALUES(?)',[(fp,) for fp in self.admin['codes']])
        self.room=Room('',self.accounts)
        self.console=Console(self.room,self.ip,self.admin,export=Path('/run/genoryn-feed') if (settings/'export.enabled').is_file() else None)
        self.waiting=0
        self.recent=OrderedDict()
        self.auth=asyncio.Semaphore(2)
    def limit(self,ip,now):
        history=self.recent.setdefault(ip,deque())
        self.recent.move_to_end(ip)
        if len(self.recent)>4096:self.recent.popitem(last=False)
        while history and history[0]<now-60:history.popleft()
        if len(history)>=10:return False
        history.append(now)
        return True
    def login(self,ip,msg):
        if not isinstance(msg,dict):raise ValueError()
        if msg.get('build')!=self.build:
            if (not self.previous_build or msg.get('build')!=self.previous_build or
                time.time()>=self.previous_until or msg.get('mode') not in ('login','register')):
                raise ValueError()
        action=msg.get('mode')
        key=msg.get('password')
        name=msg.get('name')
        if not isinstance(key,str) or not isinstance(name,str) or not 1<=len(key)<=128:raise ValueError()
        if action=='keeper':
            if ip!=self.ip or name!='Zarazi':raise ValueError()
            PH.verify(self.admin['verifier'],key)
            key=msg['otp']
            if not isinstance(key,str) or digest(key) not in self.admin['codes']:raise ValueError()
        elif action not in ('register','login') or not self.console.flags['admission'] or action=='register' and not self.console.flags['registration']:raise ValueError()
        return self.accounts.enter(action,name,key)
    async def accept(self,reader,writer):
        try:
            ip=ipaddress.ip_address(writer.get_extra_info('peername')[0])
            if not writer.get_extra_info('ssl_object') or self.waiting>=20:return
            self.waiting+=1
            try:
                msg=json.loads(await asyncio.wait_for(reader.readline(),6))
                if not isinstance(msg,dict):raise ValueError()
                if msg.get('kind')=='control' or msg.get('mode')=='keeper':
                    if ip!=self.ip or not self.device:raise ValueError()
                    peer=writer.get_extra_info('ssl_object').getpeercert(binary_form=True)
                    if not peer or not hmac.compare_digest(peer,self.device):raise ValueError()
                if msg.get('kind')=='control':
                    answer=await self.console.call(ip,msg)
                    writer.write(encode(answer))
                    await writer.drain()
                    return
                if not self.limit(ip,time.monotonic()):raise ValueError()
                async with self.auth:
                    record=await asyncio.to_thread(self.login,ip,msg)
                del msg
                if not record:raise ValueError()
                writer.write(encode({'kind':'ready'}))
                await writer.drain()
            finally:self.waiting-=1
            await self.room.connect(reader,writer,pending_ticket=record)
        except (sqlite3.Error,ValueError,KeyError,TypeError,RecursionError,VerifyMismatchError,UnicodeError):
            if not writer.is_closing():writer.write(encode({'kind':'denied'}))
        except (TimeoutError,OSError):pass
        finally:writer.close()

if __name__=='__main__':
    os.umask(0o077)
    gateway=Gateway(Path('/var/lib/genoryn-world'),Path('/etc/genoryn-world'))
    async def main():
        service=asyncio.create_task(gateway.room.run('0.0.0.0',47319,gateway=gateway))
        signal=asyncio.create_task(gateway.console.restart.wait())
        done,_=await asyncio.wait((service,signal),return_when=asyncio.FIRST_COMPLETED)
        if service in done:await service
        else:
            await asyncio.sleep(.4)
            raise SystemExit(75)
    asyncio.run(main())
