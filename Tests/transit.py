"""Exercise shared carriage and assembly seats at service boundaries without waiting on time."""
import sys,pathlib,unittest,json
sys.path.insert(0,str(pathlib.Path(__file__).resolve().parents[1]))
import session as s

class Sink:
    def __init__(self):
        self.transport=self
        self.messages=[]
    def get_write_buffer_size(self):return 0
    def write(self,b):self.messages.append(json.loads(b))
class Transit(unittest.TestCase):
    def setUp(self):
        self.room=s.Room('','')
        self.people=[s.Guest(i+1,Sink(),i==0) for i in range(8)]
        for i,g in enumerate(self.people):
            self.room.clients[g.ident]=g
            g.x,g.y,g.z,g.placed=0,0,29,True

    def act(self,i,kind='sit',seat=101):
        self.room.handle(self.people[i],dict(kind=kind,seat=seat,keeper=True,alias='Zarazi'))

    def test_host(self):
        self.act(1)
        self.assertFalse(self.people[1].hall)
        self.act(0)
        self.assertEqual(self.people[0].hall,101)
        self.act(0,'leave')
        self.act(1)
        self.assertFalse(self.people[1].hall)

    def test_service(self):
        self.act(0)
        for p in (0,46,509.5,510,599,600,662,1260):
            self.assertAlmostEqual(self.room.clock(self.room.departure+p),p%600)
            self.assertEqual(self.people[0].hall,101)
        self.assertEqual(len({s.seat_location(i) for i in range(1,182)}),181)
        self.assertFalse(s.seat_location(182))

    def test_round_table(self):
        import math
        people=[]
        for i in range(10):
            n=172+i
            g=s.Guest(i+20,Sink(),False)
            self.room.clients[g.ident]=g
            x,y,z=s.seat_location(n)
            dz=z-s.carriage.ROUND_Z
            self.assertAlmostEqual(math.hypot(x,dz),2.69)
            g.x,g.y,g.z,g.placed=x*1.43,0.,s.carriage.ROUND_Z+dz*1.43,True
            self.assertTrue(s.carriage.clear(g.x,g.z,False,80,s.WALK_CELLS))
            self.assertFalse(s.carriage.clear(x,z,False,80,s.WALK_CELLS))
            self.room.action(g,dict(kind='sit',seat=n),0)
            self.assertEqual(g.hall,n)
            people.append(g)
        self.assertFalse(s.carriage.clear(0,s.carriage.ROUND_Z,False,80,s.WALK_CELLS))
        other=self.people[1]
        other.x,other.y,other.z=people[0].standing
        self.act(1,seat=172)
        self.assertFalse(other.hall)
        for g in people:
            at=g.standing
            self.room.action(g,dict(kind='leave'),1)
            self.assertEqual((g.x,g.y,g.z),at)
        self.act(1,seat=172)
        self.assertEqual(other.hall,172)

    def test_range(self):
        self.act(2,seat=109)
        self.assertFalse(self.people[2].hall)
        for g in self.people:g.x,g.y,g.z=s.seat_location(119)
        for i in range(7):self.act(i,seat=119)
        self.assertEqual(sum(g.hall==119 for g in self.people),1)
        self.act(0,'leave')
        self.act(1,seat=119)
        self.assertEqual(self.people[1].hall,119)
        self.room.handle(self.people[1],dict(kind='pose',x=0,y=0,z=0,yaw=4))
        self.assertEqual(self.people[1].y,4.4)

    def test_terrace(self):
        visitor=self.people[3]
        visitor.x,visitor.y,visitor.z=s.seat_location(149)
        def sit(at):
            self.room.action(visitor,dict(kind='sit',seat=149),self.room.departure+at)
        sit(507)
        self.assertEqual(visitor.hall,0)
        sit(522)
        self.assertEqual(visitor.hall,149)
        self.room.release_terrace(583.9)
        self.assertEqual(visitor.hall,149)
        self.room.release_terrace(584)
        self.assertEqual(visitor.hall,0)
        sit(585)
        self.assertEqual(visitor.hall,0)

    def test_gesture(self):
        self.act(1,'sign',2)
        self.assertEqual(self.people[1].gesture%4,2)
        self.act(1,'sign',3)
        self.assertEqual(self.people[1].gesture%4,2)
if __name__=='__main__':unittest.main()
