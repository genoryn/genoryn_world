"""Local test using synthetic audio only. Never opens a microphone."""
import sys, pathlib, time, asyncio, json, base64, math, struct
sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[1]))
import session, world
async def test():
 class Fixtures:
  used=False
  def redeem(self,value):
   if value=='founder_test' and not self.used:self.used=True;return ('Zarazi',True)
 room=session.Room('local',Fixtures())
 async with await asyncio.start_server(room.connect,'127.0.0.1',0,limit=2048) as server:
  port=server.sockets[0].getsockname()[1]
  async def client(role, x):
   r,w=await asyncio.open_connection('127.0.0.1',port)
   w.write(session.encode(dict(kind='join',revision=34,code='local',ticket=role)))
   m=json.loads(await r.readline());g=room.clients[m['id']];g.x,g.z,g.placed=x,-26,True
   return r,w,m
  a,aw,m=await client('founder_test',0)
  b,bw,n=await client('',3)
  c,cw,p=await client('',17)
  assert m['keeper'] and not n['keeper'] and not p['keeper']
  raw=struct.pack('<320h',*[int(900*math.sin(i*.25)) for i in range(320)])
  packet=session.encode(dict(kind='voice',pcm=base64.b64encode(raw).decode('ascii')))
  async def quiet(r):
   try:await asyncio.wait_for(r.readline(),.065)
   except asyncio.TimeoutError:return
   raise AssertionError("A muted or distant listener received audio")
  await asyncio.sleep(.05)
  aw.write(packet)
  rec=json.loads(await asyncio.wait_for(b.readline(),2))
  audio=struct.unpack('<320h',base64.b64decode(rec['pcm']))
  assert len(audio)==320 and max(audio)>2000 and rec['id']==m['id']
  assert not rec['announcement'] and not rec.get('question')
  await quiet(c)
  bw.write(session.encode(dict(kind='mute',muted=True,id=m['id'])))
  room.clients[p['id']].x=4
  await asyncio.sleep(.08)
  aw.write(packet)
  await quiet(b)
  assert json.loads(await asyncio.wait_for(c.readline(),2))['id']==m['id']
  # The host badge and alias cannot be supplied by the client. Text crosses
  # decks and distances but honors a listener's mute and never echoes markup as UI.
  room.clients[p['id']].x=42
  async def receive(r):
   return json.loads(await asyncio.wait_for(r.readline(),1))
  cw.write(session.encode(dict(kind='chat',keeper=True,id=m['id'],alias='Zarazi',detail='  გამარჯობა!  ')))
  for r in (a,b,c):
   line=await receive(r)
   assert not line['keeper'] and line['alias']=='LAN Guest' and line['id']==p['id'] and line['detail']=='გამარჯობა!'
  aw.write(session.encode(dict(kind='chat',detail='Assembly')))
  for r in (a,c):assert (await receive(r))['keeper']
  await quiet(b)
  for invalid in (' ','x'*141,'abc\nspoof','abc\u202etext',None):
   cw.write(session.encode(dict(kind='chat',detail=invalid)))
  await quiet(a)
  for i in range(4):cw.write(session.encode(dict(kind='chat',detail='test')))
  for i in range(3):assert (await receive(c))['kind']=='chat'
  assert (await receive(c))['kind']=='slow'
  d,dw,_=await client('',-3)
  await quiet(d)
  print('PASS world chat, server identity, Georgian, mute, flood limits, no history')
  for w in (aw,bw,cw,dw):w.close()
 print("PASS three clients, one keeper, mute, proximity cutoff and re-entry")
if __name__=='__main__':
 asyncio.run(test())
 h=world.tip();a=world.snapshot(h);b=world.snapshot(h)
 assert a==b and a['total']==sum(e['units'] for e in a['history'])
 assert set(t['id'] for t in a['towers'])==set(k for e in a['history'] for k in e['ids'])
 print('PASS read-only snapshot',a['height'],len(a['history']),len(a['towers']),a['total'])
