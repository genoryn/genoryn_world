"""Voice gain, privacy boundaries and conferencing. Synthetic 20 ms packets only."""
import math
import pathlib
import random
import sys
import unittest

sys.path.insert(0, str(pathlib.Path(__file__).resolve().parents[1]))
from session import Guest, HOST_SEAT, VoiceLevel, _FRAME, seat_location


def tone(peak, hz=250, frame=0):
    return _FRAME.pack(*(round(peak * math.sin((i+320*frame)*hz*math.tau/16000))
                         for i in range(320)))


def rms(raw):
    return math.sqrt(sum(s*s for s in _FRAME.unpack(raw)) / 320)


class VoiceTests(unittest.TestCase):
    def test_quiet_normal_and_loud(self):
        for peak in (160, 400, 1600, 8300, 32000):
            level = VoiceLevel()
            raw = tone(peak)
            for n in range(20):
                out = level.process(raw, 1+n/50)
                self.assertEqual(len(out), 640)
                self.assertLessEqual(max(map(abs,_FRAME.unpack(out))),26000)
            self.assertGreater(rms(out), min(4800, rms(raw)*18))
            self.assertLess(rms(out), 5800)

    def test_shout_after_whisper_and_new_press(self):
        level = VoiceLevel()
        for n in range(20):
            level.process(tone(240), 1+n/50)
        for raw in (tone(32767), _FRAME.pack(*([-32768,32767]*160))):
            out = level.process(raw, 1.41)
            self.assertLessEqual(max(map(abs,_FRAME.unpack(out))),26000)
        raw = tone(370)
        self.assertEqual(level.process(raw, 2), VoiceLevel().process(raw, 2))

    def test_silence_hum_and_hiss(self):
        rng = random.Random(829)
        for hz in (50,60):
            level = VoiceLevel()
            for n in range(24):
                raw=tone(170,hz,n)
                self.assertEqual(level.process(raw,1+n/50),raw)
        for raw in (bytes(640), tone(34), _FRAME.pack(*([80]*320)),
                    _FRAME.pack(*(rng.randrange(-300,300) for _ in range(320)))):
            self.assertEqual(VoiceLevel().process(raw, 1), raw)

    def test_one_speaker_does_not_change_another(self):
        left, right = Guest(1,None,False), Guest(2,None,False)
        for n in range(20):
            left.voice.process(tone(200),n/50)
        self.assertEqual(right.voice.gain,1.)
        self.assertGreater(left.voice.gain,15.)

    def test_only_the_host_receives_the_extra_feed(self):
        def place(g, n):
            g.hall=n
            g.x,g.y,g.z=seat_location(n)
            g.placed=True
        host = Guest(1,None,True)
        guest = Guest(2,None,False)
        other = Guest(3,None,False)
        place(host,HOST_SEAT)
        place(guest,1)
        place(other,2)
        self.assertTrue(host.accepts(guest))
        self.assertTrue(other.accepts(guest))
        place(other,146)
        self.assertFalse(other.accepts(guest))
        self.assertTrue(other.accepts(host))
        host.muted.add(guest.ident)
        self.assertFalse(host.accepts(guest))
        host.muted.clear()
        for n in (112,146,172):
            place(guest,n)
            self.assertFalse(host.accepts(guest))
        place(guest,1)
        host.stand()
        self.assertFalse(host.accepts(guest))
        self.assertFalse(other.accepts(host))
        place(host,172)
        place(guest,177)
        self.assertTrue(host.accepts(guest))
        self.assertFalse(other.accepts(host))
        place(host,112)
        place(guest,113)
        self.assertFalse(host.accepts(guest))
        place(guest,130)
        self.assertTrue(host.accepts(guest))
        host.hall=0
        guest.hall=0
        guest.x, guest.y, guest.z=0.,0.,0.
        host.x, host.y, host.z=0.,0.,12.
        self.assertFalse(host.accepts(guest))
        host.z=11.9
        self.assertTrue(host.accepts(guest))


if __name__ == '__main__':
    unittest.main()
