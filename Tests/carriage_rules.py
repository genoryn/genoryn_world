"""Local policy tests, with virtual elapsed time and inert connection sinks."""
import json
import math
import pathlib
import sys
import unittest

sys.path.insert(0,str(pathlib.Path(__file__).resolve().parents[1]))
import session
from transit import Sink


class Rules(unittest.TestCase):
    def setUp(self):
        self.room=session.Room('',None)
        self.host=session.Guest(1,Sink(),True)
        self.user=session.Guest(2,Sink(),False)
        self.room.clients={1:self.host,2:self.user}
        self.now=self.host.moved+1
        self.room.departure=self.now-300

    def set_at(self,g,x,y,z):
        g.x,g.y,g.z=x,y,z
        g.placed=True

    def step(self,g,x,y,z,dt=.1):
        self.now+=dt
        self.room.motion(g,dict(x=x,y=y,z=z,yaw=0),self.now)
        return math.dist((x,y,z),(g.x,g.y,g.z))<.0001

    def events(self,g,kind):
        return [p for p in g.writer.messages if p['kind']==kind]

    def test_both_observation_balconies(self):
        for sign in (-1,1):
            for y,reach in [(0,52.2),(4.4,48.4)]:
                self.set_at(self.user,0,y,sign*44)
                z=44
                while z<reach:
                    z=min(z+.24,reach)
                    self.assertTrue(self.step(self.user,0,y,sign*z))
                self.assertFalse(self.step(self.user,0,y,sign*(reach+.22)))
                self.set_at(self.user,5.8,y,sign*46)
                self.assertTrue(self.step(self.user,5.8,y,sign*46.2))
                z=46.2
                while z<reach and self.step(self.user,5.8,y,sign*(z+.20)):
                    z+=.20
                self.assertLess(z,reach-.55)

    def test_panorama_seats(self):
        places=session.carriage.PANORAMA
        self.assertEqual(len(places),16)
        for n,(x,y,z) in places.items():
            side=math.copysign(1.,x)
            start=(x-side*1.12,y,z) if z<44 else (x,y,z-1.12)
            self.assertTrue(session.carriage.clear(start[0],start[2],y>2,300,session.WALK_CELLS))
            self.assertFalse(session.carriage.clear(x,z,y>2,300,session.WALK_CELLS))
            self.set_at(self.user,*start)
            self.set_at(self.host,*start)
            self.room.action(self.user,dict(kind='sit',seat=n),self.now)
            self.assertEqual(self.user.hall,n)
            self.room.action(self.host,dict(kind='sit',seat=n),self.now)
            self.assertEqual(self.host.hall,0)
            self.room.action(self.user,dict(kind='leave'),self.now)
            self.assertEqual((self.user.x,self.user.y,self.user.z),start)
        for y in (0,4.4):
            for s in (-1,1):
                self.set_at(self.user,7.01*s,y,37.1)
                self.assertTrue(self.step(self.user,7.01*s,y,37.51))
                self.assertFalse(self.step(self.user,7.7*s,y,37.51))

    def test_first_position_and_finite(self):
        self.assertFalse(self.step(self.host,0,0,29))
        self.assertFalse(self.host.placed)
        self.assertEqual(len(self.events(self.host,'correct')),1)
        for x in (math.inf,math.nan):
            with self.assertRaises(ValueError):self.step(self.host,x,0,-26.8)
        self.assertFalse(self.step(self.host,0,4.4,-26.8))
        self.assertTrue(self.step(self.host,0,0,-26.8))

    def test_time_and_rate(self):
        g=self.user
        self.set_at(g,0,0,-26)
        for i in range(30):
            self.assertTrue(self.step(g,.15*(i+1),0,-26,.05))
        start=g.x
        for _ in range(30):self.step(g,g.x+.12,0,-26,0)
        self.assertLessEqual(g.x-start,1.05)
        self.assertFalse(self.step(g,g.x-1.11,0,-26,10))
        with self.assertRaises(ValueError):
            for _ in range(30):self.room.handle(g,dict(kind='sign',seat=2))

    def test_stairs_both_directions(self):
        g=self.user
        self.set_at(g,0,0,-5)
        for direction in (1,-1):
            for i in range(1,51):
                z=direction*(i*.2-5)
                y=max(0,min(4.4,(z+4.8)*4.4/9.6))
                self.assertTrue(self.step(g,0,y,z),z)
        self.set_at(g,0,4.4,-5.2)
        self.assertFalse(self.step(g,0,.1,-4.6,1))
        self.set_at(g,0,0,5.2)
        self.assertFalse(self.step(g,0,4.32,4.64,1))

    def test_walls_and_neon(self):
        for start,end in [
            ((5,0,-16),(5.8,0,-16)),((0,0,-21),(0,0,-20.6)),
            ((3.41,4.4,9),(4.41,4.4,9)),((4.36,4.4,22.5),(4.36,4.4,23.5)),
            ((6.6,0,7.5),(7.1,0,7.5)),((.79,0,13),(1.38,0,13)),
            ((4.98,0,30.5),(5.48,0,30.5)),((0,0,29),(0,0,29.55))]:
            self.set_at(self.user,*start)
            self.assertFalse(self.step(self.user,*end,1),end)

    def test_terrace_and_boarding(self):
        g=self.user
        self.set_at(g,7,4.4,-15)
        self.assertFalse(self.step(g,7.39,4.4,-15))
        self.room.departure=self.now-531
        self.assertTrue(self.step(g,7.39,4.4,-15))
        self.room.release_terrace(596)
        self.assertEqual((g.x,g.y,g.z),(6.68,4.4,-15.))
        self.room.departure=self.now-586
        self.assertFalse(self.step(g,7.35,4.4,-15,1))

    def test_arrival_is_role_and_location_gated(self):
        for g in (self.user,self.host):self.set_at(g,0,0,9)
        self.room.handle(self.user,dict(kind='assembly',keeper=True))
        self.step(self.user,0,0,9.27)
        self.set_at(self.host,0,4.4,9)
        self.step(self.host,0,4.4,9.27)
        self.assertFalse(self.events(self.user,'assembly'))
        self.set_at(self.host,0,0,9)
        for t in (0,1,47):
            self.now+=t
            for z in (9.32,9.02,9.29,8.66,8.06,7.44,8.1,8.7,9.32):
                self.assertTrue(self.step(self.host,0,0,z,.23))
        for g in (self.user,self.host):
            self.assertEqual(len(self.events(g,'assembly')),2)
        self.assertFalse(self.host.announcing)

    def test_restore_standing_position(self):
        g=self.host
        self.set_at(g,0,0,28.88)
        self.room.action(g,dict(kind='sit',seat=101),self.now)
        self.assertTrue(g.announcing)
        self.room.action(g,dict(kind='leave'),self.now)
        self.assertFalse(g.announcing)
        self.assertEqual((g.x,g.y,g.z),(0,0,28.88))


if __name__=='__main__':unittest.main()

