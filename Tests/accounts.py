"""Use only a short-lived test database. Never open the operator's store."""
from pathlib import Path
import sys,secrets,tempfile,unittest,concurrent.futures
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from identity import Accounts,digest

class Login(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory()
        self.accounts=Accounts(Path(self.temp.name))
    def tearDown(self):
        self.temp.cleanup()
    def test_player(self):
        p=secrets.token_urlsafe(20)
        t=self.accounts.enter("register","Player88",p)
        self.assertEqual(self.accounts.redeem(t),("Player88",False))
        self.assertIsNone(self.accounts.redeem(t))
        self.assertRaises(ValueError,self.accounts.enter,"register","player88",p)
        self.assertRaises(ValueError,self.accounts.enter,"login","Player88","incorrect")
        t=self.accounts.enter('login','PLAYER88',p)
        self.assertEqual(self.accounts.redeem(t),('Player88',False))
        self.assertNotIn(p.encode(),self.accounts.db.read_bytes())
        for n in ('ZARazi','ZARAZI_SOKANI','gEnoryn','admin'):
            self.assertRaises(ValueError,self.accounts.enter,'register',n,p)
    def test_single_use(self):
        one=secrets.token_urlsafe(24)
        with self.accounts.connect() as db:
            db.execute('INSERT INTO codes(fingerprint) VALUES(?)',(digest(one),))
        def attempt(_):
            try:return self.accounts.enter('keeper','',one)
            except ValueError:return None
        with concurrent.futures.ThreadPoolExecutor(4) as pool:
            good=[v for v in pool.map(attempt,range(4)) if v]
        self.assertEqual(len(good),1)
        self.assertEqual(self.accounts.redeem(good[0]),('Zarazi',True))
        self.assertIsNone(self.accounts.redeem(good[0]))
    def test_expiry(self):
        t=self.accounts.enter('register','Rider',secrets.token_urlsafe(25))
        with self.accounts.connect() as db:db.execute('UPDATE tickets SET expires=0')
        self.assertIsNone(self.accounts.redeem(t))
    def test_attempt_limit(self):
        for i in range(5):
            self.assertRaises(ValueError,self.accounts.enter,'keeper','',secrets.token_urlsafe(24))
        with self.assertRaisesRegex(ValueError,'Too many'):
            self.accounts.enter('keeper','',secrets.token_urlsafe(24))
if __name__=='__main__':unittest.main()
