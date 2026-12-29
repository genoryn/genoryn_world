"""Operator actions run inside the room process. No shell or file endpoints."""
import asyncio, hmac, secrets, time, re, sqlite3
from identity import digest,PH
from session import encode
from meetings import Meetings,ROOMS

FLAGS=('admission','registration','voice','chat')
ACTIONS=('schedule','cancel','kick','ban','unban','rename','delete','disconnect','revoke','restart',*FLAGS)

class Console:
    def __init__(self,room,ip,profile,*,local=False,export=None):
        self.room=room
        self.ip=ip
        self.profile=profile
        self.local=local
        self.session=None
        self.expiry=0
        self.since=time.monotonic()
        self.throttle=[]
        self.lock=asyncio.Lock()
        self.restart=asyncio.Event()
        self.meetings=Meetings(room,export)
        room.console=self
        with room.accounts.connect() as db:
            db.execute('CREATE TABLE IF NOT EXISTS controls (name TEXT PRIMARY KEY, state INTEGER)')
            db.execute('CREATE TABLE IF NOT EXISTS events (stamp INTEGER, event TEXT, subject TEXT)')
            db.executemany('INSERT OR IGNORE INTO codes(fingerprint) VALUES(?)',[(fp,) for fp in profile['codes']])
            self.flags={k:bool(v) for k,v in db.execute('SELECT name,state FROM controls')}
        for key in FLAGS:self.flags.setdefault(key,True)
    def authorize(self,password,otp):
        if not isinstance(password,str) or not isinstance(otp,str) or len(password)>128 or len(otp)>96:raise ValueError()
        if not PH.verify(self.profile['verifier'],password) or digest(otp) not in self.profile['codes']:raise ValueError()
        ticket=self.room.accounts.enter('keeper','',otp)
        if self.room.accounts.redeem(ticket)!=('Zarazi',True):raise ValueError()
    def audit(self,db,action,name=''):
        db.execute('INSERT INTO events VALUES(?,?,?)',(int(time.time()),action,digest(name.lower())[:10] if name else ''))
        db.execute('DELETE FROM events WHERE rowid <= (SELECT MAX(rowid)-500 FROM events)')
    def state(self,request):
        q=str(request.get('query',''))[:16]
        if q and not re.fullmatch('[a-zA-Z0-9_]+',q):raise ValueError()
        room=self.room
        live={g.alias.lower():g for g in room.clients.values() if not g.keeper}
        with room.accounts.connect() as db:
            total=db.execute('SELECT count(*) FROM players').fetchone()[0]
            matches=db.execute('SELECT count(*) FROM players WHERE instr(lower(name),lower(?))>0',(q,)).fetchone()[0]
            pages=max(1,(matches+9)//10)
            page=max(0,min(pages-1,int(request.get('page',0))))
            rows=db.execute('SELECT name FROM players WHERE instr(lower(name),lower(?))>0 ORDER BY name LIMIT 10 OFFSET ?',(q,page*10)).fetchall()
            trail=db.execute('SELECT stamp,event,subject FROM events ORDER BY rowid DESC LIMIT 8').fetchall()
        data=room.state or {}
        return dict(ok=True,local=self.local,total=total,blocked=len(room.blocked),online=len(room.clients),
            height=data.get('height',0),live=bool(data.get('live')),uptime=int(time.monotonic()-self.since),
            meetings=self.meetings.rows,rooms=ROOMS,feed=self.meetings.feed_ok,flags=self.flags,trail=trail,page=page,pages=pages,remaining=max(0,int(self.expiry-time.monotonic())),
            players=[dict(name=n,online=n.lower() in live,blocked=n.lower() in room.blocked) for n, in rows])
    def drop(self,target):
        for g in list(self.room.clients.values()):
            if g.keeper or target and g.alias.lower()!=target.lower():continue
            self.room.clients.pop(g.ident,None)
            g.send(encode(dict(kind='removed',detail='Your session was closed by the host.')))
            g.writer.close()
    def change(self,request):
        op=request['action']
        if op not in ACTIONS:raise ValueError()
        name=request.get('name','')
        if not isinstance(name,str):raise ValueError()
        room=self.room
        subject=''
        with room.accounts.connect() as db:
            if op in ('schedule','cancel'):
                alert=self.meetings.write(db,request)
                subject=alert['id']
            elif op in FLAGS:
                value=request.get('enabled')
                if type(value)!=bool:raise ValueError()
                db.execute('INSERT OR REPLACE INTO controls VALUES(?,?)',(op,int(value)))
            elif op in ('disconnect','restart','revoke'):
                if request.get('confirm')!=op or op=='restart' and self.local:raise ValueError()
            else:
                row=db.execute('SELECT name FROM players WHERE name=?',(name,)).fetchone()
                if not row or row[0]!=name or name.lower()=='zarazi':raise ValueError()
                subject=name
                if op=='ban':db.execute('INSERT OR IGNORE INTO room_blocks VALUES(?)',(name,))
                if op in ('delete','unban'):db.execute('DELETE FROM room_blocks WHERE name=?',(name,))
                if op=='delete':
                    if request.get('confirm')!=name:raise ValueError()
                    db.execute('DELETE FROM players WHERE name=?',(name,))
                if op=='rename':
                    new=request['new']
                    if not isinstance(new,str) or not re.fullmatch('[A-Za-z][A-Za-z0-9_]{2,15}',new) or any(t in new.lower() for t in ('zarazi','sokani','admin','system','moderator','genoryn','owner')):raise ValueError()
                    db.execute('UPDATE players SET name=? WHERE name=?',(new,name))
                    db.execute('UPDATE room_blocks SET name=? WHERE name=?',(new,name))
                if op in ('rename','delete'):self.meetings.account(db,name,new if op=='rename' else None)
                if op in ('rename','delete'):db.execute('DELETE FROM attempts WHERE subject=?',(name.lower(),))
                db.execute('DELETE FROM tickets WHERE name=? COLLATE NOCASE',(name,))
            self.audit(db,op+(' on' if request.get('enabled') else ' off') if op in FLAGS else op,subject)
        if op in FLAGS:self.flags[op]=value
        if op=='restart':self.restart.set()
        if op in ('delete','ban','unban','rename'):
            room.blocked={k.casefold():k for k in room.accounts.blocked_players()}
        if op in ('kick','ban','rename','delete','disconnect'):self.drop(subject)
        if op=='revoke':self.session=None
        if op in ('rename','delete'):self.meetings.refresh()
        if op in ('schedule','cancel'):self.meetings.refresh(alert,'Scheduled' if op=='schedule' else 'Cancelled')
    async def call(self,ip,msg):
        if ip!=self.ip:raise ValueError()
        async with self.lock:
            now=time.monotonic()
            if msg.get('action')=='login':
                self.throttle=[v for v in self.throttle if now-v<120]
                if len(self.throttle)>=5:raise ValueError()
                self.throttle.append(now)
                await asyncio.to_thread(self.authorize,msg.get('password'),msg.get('otp'))
                self.throttle.clear()
                self.session=secrets.token_urlsafe(40)
                self.expiry=now+900
                with self.room.accounts.connect() as db:self.audit(db,'admin login')
                return dict(ok=True,token=self.session)
            if now>=self.expiry or not self.session or not hmac.compare_digest(self.session,msg.get('token','')):raise ValueError()
            if msg.get('action')=='logout':
                self.session=None
                return dict(ok=True)
            if msg.get('action')!='state':self.change(msg)
            return self.state(msg)

