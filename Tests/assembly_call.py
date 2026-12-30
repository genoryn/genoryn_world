"""Offline authority, movement and voice checks using in-memory clients."""
from pathlib import Path
import base64
import math
import sys
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from session import Room, Guest, seat_location, _FRAME, HOST_SEAT
from transit import Sink


class AssemblyCall(unittest.TestCase):
    def setUp(self):
        self.room = Room('', None)
        self.host = self.join(101, True)
        self.visitor = self.join(1)
        self.packet = dict(kind='voice', pcm=base64.b64encode(
            _FRAME.pack(*(int(3000*math.sin(i*.1)) for i in range(320)))).decode(),
            announcement=True, question=True)

    def join(self, seat, owner=False):
        writer = Sink()
        g = Guest(seat, writer, owner)
        g.packets = writer.messages
        self.room.clients[g.ident] = g
        x,y,z = seat_location(seat)
        g.x,g.y,g.z,g.placed = x,y,z-.28,True
        self.room.handle(g, dict(kind='sit',seat=seat))
        self.assertEqual(g.hall, seat)
        g.packets.clear()
        return g

    def test_reserved_assembly_only(self):
        last = self.join(100)
        bystanders = [self.join(n) for n in (102,112,144,172)]
        self.room.handle(self.visitor, dict(kind='rise', keeper=True, hall=101, id=101))
        self.assertEqual(self.visitor.hall,1)
        saved = last.standing
        self.room.handle(self.host, dict(kind='rise', seat=172))
        self.assertEqual((self.host.hall,self.visitor.hall,last.hall),(101,0,0))
        self.assertEqual(saved,(last.x,last.y,last.z))
        for g in bystanders:
            self.assertEqual(g.hall,g.ident)
            self.assertFalse(g.packets)
        self.assertEqual(last.packets[-1]['hall'],0)
        self.room.handle(last,dict(kind='sit',seat=100))
        self.room.handle(self.host,dict(kind='rise'))
        self.assertEqual(last.hall,100)
        self.room.last_rise -= 9
        self.room.handle(self.host,dict(kind='rise'))
        self.assertEqual(last.hall,0)

    def test_no_call_when_standing_or_in_another_seat(self):
        self.room.handle(self.host, dict(kind='leave'))
        self.room.handle(self.host, dict(kind='rise',hall=101))
        self.host.hall=2
        self.room.handle(self.host,dict(kind='rise'))
        self.assertEqual(self.visitor.hall,1)

    def test_talking_and_walking(self):
        listener = self.join(4)
        far = self.join(112)
        self.room.handle(self.visitor,dict(kind='leave'))
        self.room.handle(self.visitor,self.packet)
        self.assertTrue(self.host.packets[-1]['question'])
        self.assertFalse(listener.packets[-1]['announcement'])
        self.assertNotIn('question',listener.packets[-1])
        self.assertFalse(far.packets)
        self.room.handle(self.host,self.packet)
        self.assertTrue(far.packets[-1]['announcement'])
        far.muted.add(self.host.ident)
        self.room.handle(self.host,self.packet)
        self.assertEqual(len(far.packets),1)
        far.muted.clear()
        self.room.handle(self.host,dict(kind='leave'))
        count=len(listener.packets)
        self.room.handle(self.host,self.packet)
        self.assertEqual(len(far.packets),1)
        self.assertEqual(len(listener.packets),count)

    def test_full_hall_and_return(self):
        for n in range(2,100):
            self.join(n)
        self.assertEqual(len(self.room.clients),100)
        self.room.handle(self.host,dict(kind='rise'))
        for g in self.room.clients.values():
            if not g.keeper:
                self.assertEqual(g.hall,0)
                self.assertIsNone(g.standing)
                self.assertEqual(len(g.packets),1)

    def test_shift_stays_under_movement_budget(self):
        g=self.visitor
        g.stand()
        g.x,g.y,g.z=0.,0.,10.
        now=g.moved
        for speed in [2.15,2.52,2.84,2.15]:
            for j in range(35):
                dt=(.041,.059,.05)[j%3]
                now+=dt
                z=g.z+speed*dt
                self.room.motion(g,dict(x=0.,y=0.,z=z,yaw=0),now)
                self.assertAlmostEqual(g.z,z)
        self.assertFalse(g.packets)
        before=g.z
        self.room.motion(g,dict(x=0.,y=0.,z=before+4,yaw=0),now+.05)
        self.assertEqual(g.z,before)


if __name__=='__main__':
    unittest.main()
