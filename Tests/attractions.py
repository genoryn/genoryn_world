"""Run offline with python Tests/attractions.py. All guests are in memory."""
from pathlib import Path
import sys
import time
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from session import Guest, Room, WALK_CELLS, seat_location
from carriage import COASTER, CINEMA, clear
from transit import Sink


class Attractions(unittest.TestCase):
    def setUp(self):
        self.room = Room("", None)
        self.room.departure = time.monotonic() - 170

    def passenger(self, seat, owner=False):
        g = Guest(len(self.room.clients)+1, Sink(), owner)
        self.room.clients[g.ident] = g
        g.x, g.y, g.z = seat_location(seat)
        g.placed = True
        if seat in COASTER:
            g.x = 16.36 if seat % 2 == 0 else 20.24
        else:
            g.z -= .82
        return g

    def enter(self, g, seat):
        self.room.handle(g, dict(kind="sit", seat=seat))

    def test_capacity_and_restraints(self):
        self.assertEqual(len(COASTER), 10)
        riders = {}
        for n in COASTER:
            g = self.passenger(n)
            riders[n] = g
            self.enter(g,n)
            self.assertEqual(g.hall,n)
        extra = self.passenger(200)
        self.enter(extra,200)
        self.assertEqual(extra.hall,0)
        self.room.departure = time.monotonic() - 193
        for n,g in riders.items():
            self.room.handle(g,dict(kind="leave"))
            self.assertEqual(g.hall,n)
        self.room.departure = time.monotonic() - 246
        for n,g in riders.items():
            self.room.handle(g,dict(kind="leave"))
            self.assertEqual(g.hall,n)
        self.room.release_terrace(252.99)
        self.assertTrue(all(g.hall for g in riders.values()))
        self.room.release_terrace(253.)
        for n,g in riders.items():
            self.assertEqual(g.hall,0)
            self.assertTrue(clear(g.x,g.z,True,253,WALK_CELLS))
        self.room.release_terrace(266.)
        self.assertTrue(all(g.x <= 7.12 for g in riders.values()))

    def test_aisle_and_time_window(self):
        g = self.passenger(200)
        g.x = 18.47
        self.enter(g,200)
        self.assertEqual(g.hall,0)
        g.x = 16.36
        for phase in (158,192,200,235,515):
            self.room.departure = time.monotonic()-phase
            self.enter(g,200)
            self.assertEqual(g.hall,0)

    def test_dwell_and_ride_ignore_hashrate(self):
        for rate in (.72,1.28):
            room = Room("",None)
            room.target = room.traction = rate
            room.progress, room.last_tick = 160.,100.
            for delta in (2,32,33,63,80,93,110):
                self.assertAlmostEqual(room.clock(100.+delta),160.+delta)

    def test_row_clearance(self):
        for n in list(range(1,101))+list(CINEMA):
            g = self.passenger(n)
            self.enter(g,n)
            self.assertEqual(g.hall,n)
            old = g.z
            self.room.handle(g,dict(kind="leave"))
            self.assertGreater(g.z,old+.65)
            self.assertTrue(clear(g.x,g.z,g.y>4,170,WALK_CELLS),n)

    def test_only_seated_host_can_project(self):
        host = self.passenger(192,True)
        guest = self.passenger(193)
        self.enter(guest,193)
        start = self.room.reel_start
        self.room.handle(host,dict(kind="project"))
        self.room.handle(guest,dict(kind="project",keeper=True))
        self.assertEqual(self.room.reel_start,start)
        self.enter(host,192)
        self.room.handle(host,dict(kind="project"))
        changed = self.room.reel_start
        self.assertGreater(start-changed,115)
        self.room.handle(host,dict(kind="project"))
        self.assertEqual(self.room.reel_start,changed)


if __name__ == "__main__":
    unittest.main()
