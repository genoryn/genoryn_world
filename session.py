"""Private, short-lived social room. No recording and no wallet access."""
import argparse
import asyncio
import base64
import contextlib
import ipaddress
import json
import math
import os
import operator
import struct
from pathlib import Path
import secrets
import re
import sys
import time
import unicodedata

import world
import carriage
from identity import Accounts

ROOT = Path(__file__).resolve().parent
EXE = ROOT / 'Build/0.4.10/GenorynWorld.exe'
PORT = 47318
RADIUS = 12.0
CAPACITY = 100
TRAVEL, PERIOD, HOST_SEAT = 510., 600., 101
LOUNGES = (-39.,-34.,37.,42., -38.,-30.,-22.,-8.,10.,18.,26.,34.,41.)
MEETINGS={}
for side,offset in ((-1,0),(1,1)):
    for index,extra in ((5,0),(8,154 if side>0 else 156),(10,158 if side>0 else 160)):
        first=102+index*2+offset
        for j,n in enumerate([first,first+18]+([extra,extra+1] if extra else [])):
            x=(4.99 if j<2 else 6.42) if extra else 5.68
            MEETINGS[n]=(x*side,4.4,LOUNGES[index]+1+(-1 if j%2==0 else 1)*(1.36 if extra else 1.17))

def suite(x,y,z):
    if y>4.36 and 3.85<=abs(x)<=7.58:
        for center in (-29,11,27):
            if abs(z-center)<4:return (x>0,center)
    return None

def seat_location(number):
    if number in carriage.COASTER:return carriage.COASTER[number]
    if number in carriage.SKY_ROUND:return carriage.SKY_ROUND[number]
    if number in carriage.CINEMA:return carriage.CINEMA[number]
    if number in carriage.ROUND:return carriage.ROUND[number]
    if number in carriage.PANORAMA:return carriage.PANORAMA[number]
    if number in MEETINGS:return MEETINGS[number]
    if 1<=number<=100:
        col,row=(number-1)%10,(number-1)//10
        return ((-1 if col<5 else 1)*(1.35+(col%5)*1.12),0.,13.+row*1.43)
    if number==HOST_SEAT:
        return (0.,0.,30.5)
    if 102<=number<102+2*len(LOUNGES):
        k=number-102
        return ((-1 if k%2==0 else 1)*5.45, 0. if k<8 else 4.4, LOUNGES[k//2])
    if 128<=number<=145:
        k=number-128
        return ((-1 if k%2==0 else 1)*4.72,4.4,LOUNGES[4+k//2]+1.97)
    if 146<=number<=153:
        k=number-146
        return (10.6+2.4*(k%4),4.4,-15+(-8.54 if k<4 else 8.54))
    return None

WALK_CELLS=carriage.obstacles(seat_location,MEETINGS)

def encode(data):
    return (json.dumps(data, separators=(',', ':'), allow_nan=False) + '\n').encode('ascii')


_FRAME = struct.Struct('<320h')  # 20 ms, mono signed 16 kHz
_dot = getattr(math, 'sumprod', lambda a, b: sum(map(operator.mul, a, b)))


class VoiceLevel:
    """One envelope per speaker, before the client's spatial mix. No saved audio."""
    __slots__ = ('gain', 'level', 'hold', 'last')

    def __init__(self):
        self.gain = 1.
        self.level = self.hold = self.last = 0.

    def process(self, raw, now):
        # Skip all-zero packets while still letting the previous boost expire.
        if now - self.last > .24:
            self.gain, self.level, self.hold = 1., 0., 0
        self.last = now
        if not raw.strip(b'\0'):
            self.hold = max(0, self.hold - 1)
            self.gain += (1. - self.gain) * .15
            return raw
        x = _FRAME.unpack(raw)
        mean = sum(x) / 320
        total = _dot(x, x)
        energy = max(0., total - 320 * mean * mean)
        rms = math.sqrt(energy / 320)
        # Avoid raising DC, low rumble, quiet room tone and broadband hiss.
        # Four samples separate a bass hum from the lower end of speech.
        voiced = False
        if rms >= 68:
            # Difference energy with exact endpoints. A truncated autocorrelation
            # would misclassify a quiet 50/60 Hz hum near a zero crossing.
            d1 = 2 * (total - _dot(x[:-1], x[1:])) - x[0]**2 - x[-1]**2
            edges = x[:4] + x[-4:]
            d4 = 2 * (total - _dot(x[:-4], x[4:])) - _dot(edges, edges)
            voiced = d1 < 1.32 * energy and d4 > .012 * energy
        self.hold = 9 if voiced else max(0, self.hold - 1)
        # Fast attack, slow release. Keep consonants in the same phrase
        # together and leave normal dynamic variation within each word.
        self.level = max(rms, self.level * .966)
        desired = min(20., 5200. / max(self.level, 1.))
        if desired > 1.:
            if not self.hold:
                desired = 1.
            elif not voiced:
                desired = min(desired, self.gain)
        before = self.gain
        rate = .83 if desired < before and self.hold else (.31 if voiced else .16)
        self.gain += rate * (desired - before)
        # A sudden shout after a very quiet syllable must be controlled
        # in this very packet. Smooth ordinary gain changes across samples.
        ceiling = 7400. / max(rms, 1.)
        start = min(ceiling, before)
        end = min(ceiling, self.gain)
        self.gain = end
        if abs(end - 1.) < .001 and abs(start - 1.) < .001 and max(x) <= 20000 and min(x) >= -20000:
            return raw
        delta = (end - start) / 320
        out = []
        for value in x:
            start += delta
            y = value * start
            # A soft knee leaves headroom when several people speak at once.
            if y > 20000:
                y = 26000 - 36000000 / (y - 14000)
            elif y < -20000:
                y = -26000 - 36000000 / (y + 14000)
            out.append(int(y))
        return _FRAME.pack(*out)


class Guest:
    x, z, yaw = 0., -21., 0.
    last = 0.
    budget = 6.
    placed = False
    y = 0.
    hall = gesture = 0
    gestured = -100.
    lan_source = None

    def __init__(self, ident, writer, keeper):
        self.ident, self.writer, self.keeper = ident, writer, keeper
        self.muted = set()
        self.voice = VoiceLevel()
        self.chat_credit, self.chat_time = 4., time.monotonic()
        self.alias = 'Zarazi' if keeper else 'Visitor'
        self.updated = time.monotonic()
        self.x,self.y,self.z=carriage.boarding(ident)
        self.standing=None
        self.moved=self.meter=self.updated
        self.credit=.32
        self.tokens=80.
        self.inside=False
        self.corrected=-100.

    def stand(self):
        if self.standing is not None:
            self.x,self.y,self.z=self.standing
        self.standing=None
        self.hall=0

    def correct(self,now,force=False):
        if force or now-self.corrected>.18:
            self.corrected=now
            self.send(encode(dict(kind='correct',x=self.x,y=self.y,z=self.z,hall=self.hall)))

    def send(self, packet):
        if self.writer.transport.get_write_buffer_size() > 524288:
            self.writer.close()
            return
        self.writer.write(packet)

    def pose(self):
        return dict(id=self.ident, x=self.x, z=self.z, y=self.y, yaw=self.yaw, keeper=self.keeper, alias=self.alias, hall=self.hall, gesture=self.gesture)

    @property
    def announcing(self):
        return self.keeper and self.hall==HOST_SEAT

    @property
    def in_assembly(self):
        return self.placed and self.y < .1 and 7.6 <= self.z <= 34.

    def accepts(self, sender):
        return (self is not sender and self.placed and sender.placed and
                sender.ident not in self.muted and
                (sender.announcing or (self.announcing and sender.in_assembly) or
                 ((self.hall in carriage.COASTER)==(sender.hall in carriage.COASTER) and abs(self.y-sender.y)<3.5 and
                 suite(self.x,self.y,self.z)==suite(sender.x,sender.y,sender.z) and
                 (self.x-sender.x)**2+(self.z-sender.z)**2+(self.y-sender.y)**2<RADIUS**2)))


class Room:
    def __init__(self, invitation, accounts):
        self.code, self.accounts = invitation, accounts
        self.clients = {}
        self.console = None
        self.blocked={n.casefold():n for n in accounts.blocked_players()} if isinstance(accounts,Accounts) else {}
        self.lan_blocks={}
        self.counter = 0
        self.arrival=-100.
        self.last_rise=-100.
        self.reel_start=time.monotonic()
        self.last_reel=-100.
        self.state = None
        self.last_active = time.monotonic()
        # First run catches the final approach. All players share this service.
        self.departure = time.monotonic()-464.

        self.last_tick=None
        self.traction=1.
        self.target=1.

    def clock(self, now):
        if self.last_tick is None:return (now-self.departure)%PERIOD
        # Integrate speed. Changing the hash rate never rescales distance already covered.
        elapsed=max(0.,now-self.last_tick)
        while elapsed>0:
            step=min(.25,elapsed)
            self.traction+=(self.target-self.traction)*(-math.expm1(-step/3.5))
            left=step
            while left>1e-9:
                boundary=160. if self.progress<160 else 240. if self.progress<240 else TRAVEL if self.progress<TRAVEL else PERIOD
                rate=1. if boundary in (240.,PERIOD) else self.traction
                remaining=(boundary-self.progress)/rate
                if remaining>left:
                    self.progress+=left*rate
                    break
                left-=remaining
                self.progress=0. if boundary==PERIOD else boundary
            elapsed-=step
        self.last_tick=max(self.last_tick,now)
        return self.progress

    def set_rate(self,now,rate):
        self.progress=self.clock(now)
        self.last_tick=now
        # The nonzero floor keeps the scheduled stop reachable even on an idle chain.
        self.target=1. if rate is None else 1.+.28*math.tanh(1.45*math.log(max(rate,1.)/17e9))


    def release_terrace(self, phase):
        if 512<=phase<584:return
        for g in self.clients.values():
            if 146<=g.hall<=153:
                g.stand()
                g.send(encode(dict(kind='result',hall=0,detail='Return to the carriage')))

            if g.hall in carriage.COASTER and not 162<phase<223:
                g.stand()
                g.send(encode(dict(kind='result',hall=0,detail='Gravity Run  /  Return to the train')))
            if g.x>7.13 and not (512<phase<596 or 162<phase<236):
                g.stand()
                g.x,g.y,g.z=6.68,4.4,-15.
                g.correct(time.monotonic(),True)

    def motion(self,g,msg,now):
        point=tuple(float(msg[k]) for k in ('x','y','z'))
        yaw=float(msg['yaw'])
        if not all(map(math.isfinite,(*point,yaw))):
            raise ValueError('Invalid position')
        g.yaw=yaw%360
        if g.hall:return
        # Wall-clock allowance survives short packet bursts but cannot be saved up.
        g.credit=min(1.05,g.credit+max(0.,now-g.moved)*3.18)
        g.moved=now
        cost=math.hypot(g.x-point[0],g.z-point[2])
        if cost>g.credit:return g.correct(now)
        phase=self.clock(now) if max(g.x,point[0])>7.12 else 0.
        if (phase>=584 or 224<=phase<236) and g.x<=7.12<point[0]:return g.correct(now)
        at=carriage.move((g.x,g.y,g.z),point,phase,WALK_CELLS)
        if at is None:return g.correct(now)
        g.x,g.y,g.z=at
        g.credit-=cost
        g.placed=True
        if not g.keeper:return
        if g.y>.1 or g.z<7.6 or g.z>34:
            g.inside=False
        elif not g.inside and 9.13<=g.z<=32.75:
            g.inside=True
            if now-self.arrival>=45:
                self.arrival=now
                self.broadcast(dict(kind='assembly',id=g.ident))

    def moderate(self,g,msg):
        # Only the authenticated role on this connection carries moderation authority.
        if not g.keeper:return
        kind=msg['kind']
        def report(text):
            g.send(encode(dict(kind='moderation',detail=text)))
        if kind=='blocked':
            names=sorted(self.blocked.values())+list(self.lan_blocks.values())
            page=max(0,min(int(msg.get('id',0)),max(0,(len(names)-1)//12)))
            g.send(encode(dict(kind='blocked',id=page,seat=len(names),names=names[page*12:page*12+12])))
            return
        if kind=='unblock':
            name=msg.get('alias')
            if not isinstance(name,str):return
            if name.casefold() in self.blocked:
                self.accounts.block_player(name,False)
                self.blocked.pop(name.casefold())
            else:
                address=next((a for a,label in self.lan_blocks.items() if label==name),None)
                if address is None:return report('No such block')
                del self.lan_blocks[address]
            return report('Unblocked '+name)
        target=self.clients.get(int(msg.get('id',0)))
        if not target or target.keeper:return report('Player unavailable')
        if kind=='block':
            if target.lan_source:
                self.lan_blocks[target.lan_source]='LAN Guest #'+str(target.ident)
            else:
                self.accounts.block_player(target.alias,True)
                self.blocked[target.alias.casefold()]=target.alias
        self.clients.pop(target.ident,None)
        target.send(encode(dict(kind='removed',detail='Blocked by Zarazi' if kind=='block' else 'Removed by Zarazi')))
        target.writer.close()
        report(('Blocked ' if kind=='block' else 'Removed ')+target.alias)

    def action(self,g,msg,now):
        def reply(status):
            g.send(encode(dict(kind='result',detail=status,hall=g.hall)))
        if not g.placed:return
        if msg['kind']=='rise':
            # Never trust a client-provided role, seat list or return position.
            if not g.announcing:return
            if now-self.last_rise<8:return reply('Wait before calling the hall again')
            audience=[p for p in self.clients.values() if p is not g and p.placed
                      and 1<=p.hall<=100 and p.standing is not None]
            if not audience:return reply('No one is seated in the hall')
            self.last_rise=now
            for p in audience:
                p.stand()
                p.send(encode(dict(kind='result',hall=0,detail='All rise  /  Assembly hall')))
            return reply(f'All rise  /  {len(audience)} stood up')
        if msg['kind']=='sign':
            n=int(msg.get('seat',0))
            if 1<=n<=3 and now-g.gestured>=1.5:
                g.gesture=(g.gesture//4+1)*4+n
                g.gestured=now
            return
        if msg['kind']=='leave':
            if g.hall in carriage.COASTER and 192<=self.clock(now)<223:return reply('Restraints locked until arrival')
            g.stand()
            return reply('Released')
        if g.hall:return reply('Stand first')
        n=int(msg.get('seat',0))
        if n in carriage.COASTER:
            phase=self.clock(now)
            if not 162<phase<192:return reply('Gravity Run boarding closed')
            if abs(g.z+15)>5 or (g.x<18.3)!=(n%2==0):return reply('Board from the side aisle')
        if n==HOST_SEAT and not g.keeper:return reply('Reserved for Zarazi Sokani')
        if 146<=n<=153 and not 512<=self.clock(now)<584:return reply('Terrace closed')
        pos=seat_location(n)
        if n in MEETINGS and suite(g.x,g.y,g.z)!=suite(*pos):return reply('Enter the meeting room')
        if pos is None or math.dist((g.x,g.y,g.z),pos)>2.15:return reply('Move closer to the chair')
        if any(other.hall==n for other in self.clients.values()):return reply('Seat taken')
        # Store a per-seat front landing, never the possibly rearward click position.
        if 1<=n<=100 or n in carriage.CINEMA:
            g.standing=(pos[0],pos[1],pos[2]+(.704 if n<=100 else .89))
        elif n in carriage.COASTER:
            g.standing=(18.30+(-1.94 if n%2==0 else 1.94),4.4,pos[2])
        else:g.standing=(g.x,g.y,g.z)
        g.hall=n
        g.x,g.y,g.z=pos
        reply('Seat confirmed')

    def broadcast(self, data):
        packet = encode(data)
        for g in self.clients.values():
            g.send(packet)

    def chat(self,g,text,now):
        # Message identity is taken solely from the authenticated connection.
        # No history on the server. Plain single-line Unicode for currently connected riders.
        if not isinstance(text,str) or not text or len(text)>140:return
        if any(unicodedata.category(ch) in ('Cc','Cf','Cs','Zl','Zp') for ch in text):return
        text=unicodedata.normalize('NFC',text.strip())
        if not text or len(text.encode('utf-16-le'))>280:return
        g.chat_credit=min(4.,g.chat_credit+max(0.,now-g.chat_time)*.8)
        g.chat_time=now
        if g.chat_credit<1:
            return g.send(encode(dict(kind='slow',detail='Please wait before sending another message.')))
        g.chat_credit-=1
        packet=encode(dict(kind='chat',id=g.ident,keeper=g.keeper,alias=g.alias,detail=text))
        for other in self.clients.values():
            if other is g or g.ident not in other.muted:other.send(packet)

    def handle(self, g, msg):
        kind = msg['kind']
        now = time.monotonic()
        if self.clients.get(g.ident) is not g:return
        g.tokens=min(80.,g.tokens+max(0.,now-g.meter)*92)
        g.meter=now
        g.tokens-=1 if kind in ('pose','voice') else 6
        if g.tokens<0:raise ValueError('Rate limit')
        if kind=='project':
            if not g.keeper or g.hall not in carriage.CINEMA or now-self.last_reel<4:return
            self.last_reel=now
            self.reel_start=now-(120 if (now-self.reel_start)%180<120 else 0)
            self.broadcast(dict(kind='reel',train=int(now-self.reel_start)))
            return
        if kind in ('kick','block','unblock','blocked'):
            return self.moderate(g,msg)
        if kind in ('sign','leave','sit','rise'):
            return self.action(g,msg,now)
        if self.console and kind in ('voice','chat') and not self.console.flags[kind]:
            if kind=='chat':g.send(encode(dict(kind='slow',detail='World chat is disabled by the host.')))
            return
        if kind=='chat':return self.chat(g,msg.get('detail'),now)
        if kind == 'pose':
            return self.motion(g,msg,now)
        elif kind == 'mute':
            target=int(msg['id'])
            if target in self.clients:
                (g.muted.add if msg['muted'] else g.muted.discard)(target)
        elif kind == 'voice':
            g.budget = min(8., g.budget + (now - g.updated) * 51)
            g.updated = now
            if g.budget < 1 or not g.placed:
                return
            g.budget -= 1
            # 20 ms mono, 16 kHz, 16-bit PCM. Reject other shapes.
            pcm = msg['pcm']
            if not isinstance(pcm, str) or len(pcm) != 856:
                raise ValueError('Unexpected voice frame')
            raw = base64.b64decode(pcm, validate=True)
            if len(raw) != _FRAME.size:
                raise ValueError('Unexpected voice frame')
            listeners = [other for other in self.clients.values() if other.accepts(g)]
            if not listeners:
                return
            balanced = g.voice.process(raw, now)
            if balanced is not raw:
                pcm = base64.b64encode(balanced).decode('ascii')
            packet = encode(dict(kind='voice', id=g.ident, pcm=pcm, announcement=g.announcing))
            for other in listeners:
                # The question feed exists only on the host connection. Do not
                # duplicate a nearby packet or copy client-claimed routing flags.
                if other.announcing and g.in_assembly:
                    other.send(encode(dict(kind='voice', id=g.ident, pcm=pcm, question=True)))
                else:
                    other.send(packet)

    async def connect(self, reader, writer, pending_ticket=None):
        guest = None
        try:
            hello = json.loads(await asyncio.wait_for(reader.readline(), 55 if pending_ticket else 5))
            if not isinstance(hello,dict) or hello['kind'] != 'join' or not secrets.compare_digest(self.code, hello['code']):
                return
            if hello.get("revision")!=34:
                writer.write(encode(dict(kind='removed',detail='Update to Meridian 0.4.10')))
                return
            if len(self.clients) >= CAPACITY:
                writer.write(encode(dict(kind='full')))
                return
            # The client never grants itself an identity or a role.
            ticket=hello.get('ticket')
            if ticket and (not isinstance(ticket,str) or writer.get_extra_info('peername')[0]!=writer.get_extra_info('sockname')[0]):
                writer.write(encode(dict(kind='denied')))
                return
            if pending_ticket is not None:
                if ticket:return
                # Redeem at join. Rename, deletion and bans invalidate outstanding tickets
                # in the same transaction as the account change, even on name reuse.
                ticket=pending_ticket
            record=self.accounts.redeem(ticket) if ticket else None
            if record is None and (not self.code or ticket):
                writer.write(encode(dict(kind='denied')))
                await writer.drain()
                return
            alias,keeper=record if record else ('LAN Guest',False)
            if self.console and not keeper:
                with self.accounts.connect() as db:
                    found=db.execute('SELECT 1 FROM players WHERE name=?',(alias,)).fetchone()
                if not found or not self.console.flags['admission']:
                    writer.write(encode(dict(kind='removed',detail='Boarding is closed.')))
                    await writer.drain()
                    return
            source=None if record else writer.get_extra_info('peername')[0]
            if not keeper and (alias.casefold() in self.blocked if record else source in self.lan_blocks):
                writer.write(encode(dict(kind='removed',detail='Access blocked by Zarazi')))
                await writer.drain()
                return
            if record and any(g.alias.casefold()==alias.casefold() for g in self.clients.values()):
                writer.write(encode(dict(kind='denied')))
                await writer.drain()
                return
            self.counter += 1
            guest = Guest(self.counter, writer, keeper)
            guest.alias=alias
            guest.lan_source=source
            self.clients[guest.ident] = guest
            guest.send(encode(dict(kind='welcome', id=guest.ident, keeper=keeper,canRise=bool(keeper),alias=guest.alias,revision=34,x=guest.x,y=guest.y,z=guest.z,
                                   train=int((time.monotonic()-self.reel_start)%180))))
            if keeper:
                arrival=encode(dict(kind='boarded',id=guest.ident))
                for listener in self.clients.values():
                    if listener is not guest:listener.send(arrival)
            if self.console:self.console.meetings.send(guest,join=True)
            if self.state:
                guest.send(encode(self.state))
            while True:
                line = await asyncio.wait_for(reader.readline(), 12)
                if not line:
                    break
                self.handle(guest, json.loads(line))
                await writer.drain()
        except (asyncio.TimeoutError, ConnectionError, AttributeError, ValueError, TypeError, KeyError, OverflowError, RecursionError):
            pass
        finally:
            if guest:
                self.clients.pop(guest.ident, None)
                for other in self.clients.values():other.muted.discard(guest.ident)
                self.last_active = time.monotonic()
            writer.close()

    async def refresh(self):
        while True:
            try:
                head = await asyncio.to_thread(world.tip)
                if not math.isfinite(head[2]) or head[2]<0:raise ValueError("Invalid rate")
                self.set_rate(time.monotonic(),head[2])
                if not self.state or head[1] != self.state['hash'] or not self.state['live'] or head[3] != self.state['best'] or head[4] != self.state['nodes']:
                    self.state = await asyncio.to_thread(world.snapshot, head)
                    self.broadcast(self.state)
                elif self.state['rate']!=head[2]:
                    self.state['rate']=head[2]
                    self.broadcast(dict(kind='traction',rate=head[2]))
            except Exception as e:
                self.set_rate(time.monotonic(),None)
                if self.state and self.state['live']:
                    self.state['live'] = False
                    self.broadcast(self.state)
                if not hasattr(self,'last_report') or time.monotonic()-self.last_report>120:
                    self.last_report=time.monotonic()
                    print('Node offline or updating.', type(e).__name__, flush=True)
            await asyncio.sleep(2)

    async def run(self, bind, port, launch=None, gateway=None):
        options={'ssl':gateway.context,'ssl_handshake_timeout':6,'backlog':90} if gateway else {}
        async with await asyncio.start_server(gateway.accept if gateway else self.connect, bind, port, limit=2048,**options):
            task = asyncio.create_task(self.refresh())
            if launch:
                launch()
            try:
                while self.console or gateway or self.clients or time.monotonic()-self.last_active < (1.25 if self.counter else 60):
                    if self.console:self.console.meetings.tick()
                    if self.clients:
                        phase=self.clock(time.monotonic())
                        self.release_terrace(phase)
                        self.broadcast(dict(kind='crowd', phase=phase, pace=self.traction, people=[
                            g.pose() for g in self.clients.values() if g.placed]))
                    await asyncio.sleep(.066)
            finally:
                task.cancel()
                with contextlib.suppress(asyncio.CancelledError):
                    await task


def open_game(host,code,ticket='',port=PORT):
    import subprocess
    env=dict({k:v for k,v in os.environ.items() if not k.upper().endswith(("TOKEN","PASSWORD","SECRET","API_KEY"))},GNRWORLD_HOST=host,GNRWORLD_CODE=code,GNRWORLD_TICKET=ticket,GNRWORLD_PORT=str(port))
    subprocess.Popen([str(EXE),'-screen-fullscreen','1','-window-mode','borderless'],cwd=EXE.parent,env=env)


def private_ip(address):
    ip = ipaddress.IPv4Address(address)
    if not (ip.is_private and not ip.is_unspecified and not ip.is_multicast and not ip.is_reserved):
        raise ValueError('Use a private local address')
    return str(ip)


def main():
    p = argparse.ArgumentParser()
    p.add_argument('--local-guest', action='store_true', help='Sign into another local player account')
    p.add_argument('--lan', type=private_ip, help='Explicitly share on a trusted private interface')
    p.add_argument('--join', type=private_ip)
    p.add_argument('--port', type=int, default=PORT)
    opt = p.parse_args()
    if not EXE.exists():
        sys.exit('Build the Unity player first.')
    if opt.join:
        open_game(opt.join, input('Room code > ').strip(), port=opt.port)
        return
    accounts=Accounts()
    from signin import prompt
    ticket=prompt(accounts)
    if not ticket:
        return
    bind = opt.lan or '127.0.0.1'
    code = secrets.token_hex(6) if opt.lan else ''
    key = ticket
    if code:
        print('Trusted LAN only. Unencrypted audio. Join at', bind, 'with room code', code, flush=True)
    try:
        asyncio.run(Room(code, accounts).run(bind, opt.port, lambda: open_game(bind, code, key, opt.port)))
    except OSError as e:
        if e.errno in (10048, 98) and not code:
            open_game(bind, '', key, port=opt.port)
        elif e.errno in (10048, 98):
            sys.exit('This room is already open. Join as a guest or close the existing host first.')
        else:
            raise


if __name__ == '__main__':
    main()
