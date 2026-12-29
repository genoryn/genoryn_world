"""Only the operator can write meetings. Scope projections are constructed on the host."""
import json,os,re,secrets,time,unicodedata
from datetime import datetime,timezone
from pathlib import Path
from session import encode

ROOMS=('Assembly Hall','Marketing','Engineering','Operations','Community','Studio 01','Studio 02','Sky Terrace')
SCOPES=('selected','train','website')

def when(stamp):
    return datetime.fromtimestamp(stamp,timezone.utc)

def title(value):
    if not isinstance(value,str):raise ValueError()
    s=unicodedata.normalize('NFC',value).strip()
    if not 2<=len(s)<=48 or any(unicodedata.category(c)[0] in 'CZ' and c!=' ' or c in '<>@' for c in s):raise ValueError()
    return s

class Meetings:
    def __init__(self,room,export=None):
        self.room=room
        self.export=export
        self.due=0
        self.next_export=0
        self.feed_ok=False
        with room.accounts.connect() as db:
            db.execute('CREATE TABLE IF NOT EXISTS meetings (id TEXT PRIMARY KEY, starts INTEGER, title TEXT, room TEXT, scope TEXT, invited TEXT)')
            db.execute('DELETE FROM meetings WHERE starts<=?',(int(time.time())-3600,))
            self.rows=self.load(db)
        self.reminded={m['id'] for m in self.rows if m['starts']<=time.time()+600}
        self.publish()

    def load(self,db):
        return [dict(id=i,starts=t,title=s,room=r,scope=a,invited=json.loads(v)) for i,t,s,r,a,v in
            db.execute('SELECT * FROM meetings ORDER BY starts,id')]

    def publish(self):
        if not self.export:return
        now=int(time.time())
        self.next_export=now+30
        # The only file shared with the isolated web reader.
        data=dict(version=1,generated_at=now,expires_at=now+90,meetings=[
            dict(id=m['id'],starts_at=when(m['starts']).isoformat().replace('+00:00','Z'),title=m['title'],room=m['room'])
            for m in self.rows if m['scope']=='website' and m['starts']+3600>now])
        path=self.export/'meetings.json'
        temp=path.with_suffix('.new')
        try:
            with temp.open('w',encoding='utf8') as f:
                json.dump(data,f,ensure_ascii=False,separators=(',',':'))
            temp.chmod(0o640)
            os.replace(temp,path)
            self.feed_ok=True
        except OSError:
            self.feed_ok=False

    def write(self,db,msg):
        op=msg['action']
        now=int(time.time())
        if op=='cancel':
            mid=msg['id']
            if not isinstance(mid,str) or msg.get('confirm')!=mid:raise ValueError()
            row=next((m for m in self.rows if m['id']==mid),None)
            if not row:raise ValueError()
            db.execute('DELETE FROM meetings WHERE id=?',(mid,))
            return row
        scope=msg['scope']
        room=msg['room']
        t=msg['starts']
        names=msg['invited']
        if scope not in SCOPES or room not in ROOMS or msg.get('confirm')!=scope:raise ValueError()
        if type(t)!=int or not now+15<=t<=now+366*86400:raise ValueError()
        if not isinstance(names,list) or len(names)>24 or bool(names)!=(scope=='selected'):raise ValueError()
        if any(not isinstance(n,str) or not re.fullmatch('[A-Za-z][A-Za-z0-9_]{2,15}',n) for n in names):raise ValueError()
        if len(set(names))!=len(names) or len(self.rows)>=24:raise ValueError()
        for n in names:
            if not db.execute('SELECT 1 FROM players WHERE name=? COLLATE BINARY',(n,)).fetchone():raise ValueError()
        m=dict(id=secrets.token_hex(12),starts=t,title=title(msg['title']),room=room,scope=scope,invited=names)
        db.execute('INSERT INTO meetings VALUES(?,?,?,?,?,?)',(m['id'],t,m['title'],room,scope,json.dumps(names)))
        return m

    def account(self,db,name,new=None):
        for m in self.rows:
            if name not in m['invited']:continue
            names=[n for n in m['invited'] if n!=name]
            if new:names.append(new)
            if names:db.execute('UPDATE meetings SET invited=? WHERE id=?',(json.dumps(names),m['id']))
            else:db.execute('DELETE FROM meetings WHERE id=?',(m['id'],))

    def visible(self,m,g):
        return g.keeper or m['scope']!='selected' or g.alias in m['invited']

    def send(self,g,alert=None,prefix='Upcoming',join=False):
        rows=[m for m in self.rows if self.visible(m,g)]
        if join:
            if not rows:return
            alert=rows[0]
        if alert and not self.visible(alert,g):return
        fields=[]
        for m in rows:
            fields.extend([str(m['starts']),m['room'],m['title'],{'selected':'INVITATION','train':'ALL PASSENGERS','website':'PUBLIC'}[m['scope']]])
        text=''
        if alert:
            text=f"{prefix} · {when(alert['starts']):%d %b %Y %H:%M} UTC · {alert['room']} · {alert['title']}"
        g.send(encode(dict(kind='agenda',names=fields,detail=text)))

    def refresh(self,alert=None,prefix='Upcoming'):
        with self.room.accounts.connect() as db:self.rows=self.load(db)
        self.reminded.intersection_update(m['id'] for m in self.rows)
        if alert and prefix=='Scheduled' and alert['starts']<=time.time()+600:self.reminded.add(alert['id'])
        if not alert or alert['scope']=='website':self.publish()
        for g in self.room.clients.values():self.send(g,alert,prefix)

    def tick(self):
        now=int(time.time())
        if now<self.due:return
        self.due=now+5
        if any(m['starts']+3600<=now for m in self.rows):
            with self.room.accounts.connect() as db:db.execute('DELETE FROM meetings WHERE starts<=?',(now-3600,))
            self.refresh()
        if self.export and now>=self.next_export:self.publish()
        for m in self.rows:
            if 0<m['starts']-now<=600 and m['id'] not in self.reminded:
                self.reminded.add(m['id'])
                for g in self.room.clients.values():self.send(g,m,'Starting soon')
