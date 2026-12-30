"""Isolated social and motion checks. Synthetic sound and disposable player records."""
import asyncio,base64,json,pathlib,secrets,sys,tempfile
sys.path.insert(0,str(pathlib.Path(__file__).resolve().parents[1]))
import session
from identity import Accounts,digest

def rail():
    r=session.Room('',None)
    t=900.
    r.departure=t
    r.set_rate(t,17e9)
    assert abs(r.clock(t+40)-40)<.001
    r.set_rate(t+40,50e9)
    assert r.clock(t+40)==40
    fast=r.clock(t+60)-40
    r.set_rate(t+60,4e9)
    slow=r.clock(t+80)-40-fast
    assert fast>20>slow>14
    r.set_rate(t+80,None)
    assert r.target==1
    r.progress=509
    r.traction=1
    assert r.clock(t+81)==510
    r.set_rate(t+81,8e10)
    assert r.clock(t+165)==594 and r.clock(t+171)==0
    assert 1.23<r.clock(t+172)<1.29
    for idx in session.MEETINGS:
        at=session.seat_location(idx)
        assert session.suite(*at)
    print('PASS continuously integrated traction, braking schedule, 90 s dwell and restart')

async def check(root):
    db=Accounts(root)
    room=session.Room('test',db)
    phrase=secrets.token_urlsafe(24)
    token=secrets.token_urlsafe(32)
    with db.connect() as c:c.execute('INSERT INTO codes(fingerprint) VALUES(?)',(digest(token),))
    def named(action='login'):return db.enter(action,'CloudTrail',phrase)
    async with await asyncio.start_server(room.connect,'127.0.0.1',0,limit=2048) as site:
        port=site.sockets[0].getsockname()[1]
        people=[]
        def send(c,kind,**kw):c[1].write(session.encode(dict(kind=kind,**kw)))
        async def read(c,kind):
            line=await asyncio.wait_for(c[0].readline(),2)
            assert line,'early disconnect'
            m=json.loads(line)
            assert m['kind']==kind,(m['kind'],kind)
            return m
        async def join(ticket='',expected='welcome'):
            c=await asyncio.open_connection('127.0.0.1',port)
            people.append(c)
            send(c,'join',revision=34,ticket=ticket,code='test',keeper=True)
            m=await read(c,expected)
            return (*c,m.get('id'))
        async def quiet(c):
            try:await asyncio.wait_for(c[0].readline(),.07)
            except asyncio.TimeoutError:return
            raise AssertionError('unexpected packet')
        def place(c,p):
            g=room.clients[c[2]]
            g.x,g.y,g.z=p
            g.placed=True
        host=await join(db.enter('keeper','',token))
        guest=await join(named('register'))
        other=await join()
        room.departure=session.time.monotonic()-530
        place(host,session.seat_location(101))
        place(guest,session.seat_location(146))
        place(other,session.seat_location(154))
        await asyncio.sleep(.05)
        voice=base64.b64encode(bytes([1,7])*320).decode()
        send(guest,'block',id=host[2],keeper=True)
        send(guest,'kick',id=other[2],keeper=True)
        send(guest,'voice',pcm=voice,announcement=True)
        await quiet(host)
        await quiet(other)
        send(host,'voice',pcm=voice,announcement=True)
        await quiet(guest)
        send(host,'sit',seat=101)
        assert (await read(host,'result'))['hall']==101
        send(host,'voice',pcm=voice)
        for c in (guest,other):
            v=await read(c,'voice')
            assert v['announcement'] and v['pcm']==voice
        # The first row is outside the host's ordinary 12 m range.
        place(guest,session.seat_location(1))
        place(other,session.seat_location(2))
        send(guest,'voice',pcm=voice,announcement=True,question=True)
        direct=await read(host,'voice')
        local=await read(other,'voice')
        assert direct['question'] and not direct.get('announcement')
        assert not local['announcement'] and not local.get('question')
        await quiet(host)
        place(other,session.seat_location(154))
        send(guest,'voice',pcm=voice)
        assert (await read(host,'voice'))['question']
        await quiet(other)
        send(host,'mute',id=guest[2],muted=True)
        await asyncio.sleep(.04)
        send(guest,'voice',pcm=voice)
        await quiet(host)
        send(host,'mute',id=guest[2],muted=False)
        place(guest,session.seat_location(172))
        send(guest,'voice',pcm=voice,question=True)
        await quiet(host)
        place(guest,session.seat_location(146))
        send(other,'mute',id=host[2],muted=True)
        await asyncio.sleep(.04)
        send(host,'voice',pcm=voice)
        await read(guest,'voice')
        await quiet(other)
        send(host,'leave')
        assert (await read(host,'result'))['hall']==0
        place(guest,session.seat_location(1))
        send(guest,'voice',pcm=voice,question=True)
        await quiet(host)
        place(guest,session.seat_location(146))
        send(host,'voice',pcm=voice)
        await quiet(guest)
        place(guest,(3,4.4,11))
        await asyncio.sleep(.05)
        send(guest,'voice',pcm=voice)
        await quiet(other)
        place(guest,session.seat_location(119))
        await asyncio.sleep(.05)
        send(guest,'voice',pcm=voice)
        assert not (await read(other,'voice'))['announcement']
        print('PASS main chair PA, stand, mute, terrace, meeting room and guest permissions')
        for action in ('kick','block'):
            send(host,action,id=guest[2])
            await read(guest,'removed')
            await read(host,'moderation')
            if action=='kick':guest=await join(named())
        assert 'cloudtrail' in session.Room('test',db).blocked
        await join(named(),'removed')
        send(host,'blocked')
        assert (await read(host,'blocked'))['names']==['CloudTrail']
        send(host,'unblock',alias='CloudTrail')
        await read(host,'moderation')
        assert not db.blocked_players()
        await join(named())
        send(host,'block',id=other[2])
        await read(other,'removed')
        await read(host,'moderation')
        await join('','removed')
        send(host,'blocked')
        label=(await read(host,'blocked'))['names'][0]
        send(host,'unblock',alias=label)
        await read(host,'moderation')
        await join()
        for _,w in people:w.close()
        print('PASS kick, rejoin, persistent account block, anonymous session block and unblock')

if __name__=='__main__':
    rail()
    with tempfile.TemporaryDirectory() as tmp:asyncio.run(check(pathlib.Path(tmp)))
