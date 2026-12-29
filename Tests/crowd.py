"""Exercise 100 loopback room clients, without game rendering or microphone access."""
import asyncio,contextlib,sys,json,pathlib
sys.path.insert(0,str(pathlib.Path(__file__).resolve().parents[1]))
import session
class TestOnly:
    def redeem(self,ticket):return None

async def run():
    room=session.Room("private",TestOnly())
    async def check():
        async with await asyncio.start_server(room.connect,'127.0.0.1',0,limit=2048,backlog=130) as server:
            port=server.sockets[0].getsockname()[1]
            async def spawn(i):
                r,w=await asyncio.open_connection('127.0.0.1',port)
                w.write(session.encode(dict(kind='join',revision=34,code='private')))
                greeting=json.loads(await r.readline())
                if i>100:
                    assert greeting['kind']=='full'
                    w.close()
                    return
                assert greeting['kind']=='welcome' and not greeting['keeper']
                pos=session.seat_location(i)
                g=room.clients[greeting['id']]
                g.x,g.y,g.z,g.placed=(*pos,True)
                w.write(session.encode(dict(kind='sit',seat=i)))
                assert json.loads(await r.readline())['hall']==i
                return r,w
            peers=await asyncio.gather(*(spawn(i+1) for i in range(100)))
            try:
                await spawn(101)
                assert len(room.clients)==100
                assert {g.hall for g in room.clients.values()}==set(range(1,101))
                for j in range(15):
                    room.broadcast(dict(kind='crowd',phase=j/15,people=[g.pose() for g in room.clients.values()]))
                    frames=await asyncio.gather(*(r.readline() for r,_ in peers))
                    assert all(len(json.loads(f)['people'])==100 for f in frames)
                    await asyncio.sleep(.04)
                print('PASS 100 concurrent loopback guests, 100 unique seats, 15 pose frames each, limit enforced')
            finally:
                for _,w in peers:w.close()
                await asyncio.sleep(.1)
    await asyncio.wait_for(check(),12)
if __name__=='__main__':asyncio.run(run())

