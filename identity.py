"""Accounts for a private Windows host. No wallet credentials and no chain mutations."""
from contextlib import contextmanager
import hashlib
import os
import re
import secrets
import sqlite3
import time
from pathlib import Path
from argon2 import PasswordHasher
from argon2.exceptions import VerifyMismatchError
from argon2.low_level import Type

ROOT=Path(os.environ['LOCALAPPDATA'])/'GenorynWorldPrivate' if os.name=='nt' else Path('/var/lib/genoryn-world')
PH=PasswordHasher(time_cost=3,memory_cost=65536,parallelism=2,type=Type.ID)
def digest(text):
    return hashlib.sha256(text.encode('utf8')).hexdigest()

def private_directory(path):
    if os.name!='nt':
        path.mkdir(mode=0o700,exist_ok=True,parents=True)
        if path.is_symlink() or path.stat().st_uid!=os.geteuid() or path.stat().st_mode & 0o077:
            raise PermissionError('Private service account directory required')
        return
    import win32api,win32con,win32security as sec,ntsecuritycon
    path.mkdir(exist_ok=True,parents=True)
    if path.is_symlink() or path.is_junction():
        raise RuntimeError('Choose a regular private folder')
    sid=sec.GetTokenInformation(sec.OpenProcessToken(win32api.GetCurrentProcess(),win32con.TOKEN_QUERY),sec.TokenUser)[0]
    acl=sec.ACL()
    acl.AddAccessAllowedAceEx(sec.ACL_REVISION,3,ntsecuritycon.FILE_ALL_ACCESS,sid)
    sec.SetNamedSecurityInfo(str(path),sec.SE_FILE_OBJECT,sec.DACL_SECURITY_INFORMATION|sec.PROTECTED_DACL_SECURITY_INFORMATION,None,None,acl,None)

class Accounts:
    def __init__(self,root=ROOT):
        private_directory(root)
        self.db=root/'players.db'
        with self.connect() as c:
            c.executescript("""
            CREATE TABLE IF NOT EXISTS players (name TEXT PRIMARY KEY COLLATE NOCASE, verifier TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS codes (fingerprint TEXT PRIMARY KEY, used INTEGER);
            CREATE TABLE IF NOT EXISTS tickets (fingerprint TEXT PRIMARY KEY, name TEXT, keeper INTEGER, expires REAL);
            CREATE TABLE IF NOT EXISTS room_blocks (name TEXT PRIMARY KEY COLLATE NOCASE);
            CREATE TABLE IF NOT EXISTS attempts (subject TEXT PRIMARY KEY, fails INTEGER, cooldown REAL);
            """)
    @contextmanager
    def connect(self):
        c=sqlite3.connect(self.db,timeout=10)
        try:
            c.execute("BEGIN IMMEDIATE")
            yield c
            c.commit()
        finally:
            c.close()
    def enter(self,action,name,password):
        if action not in ('register','login','keeper'):
            raise ValueError('Unknown action')
        keeper=action=='keeper'
        name='Zarazi' if keeper else name.strip()
        if not keeper and (not re.fullmatch('[A-Za-z][A-Za-z0-9_]{2,15}',name)
           or any(k in name.lower() for k in ('zarazi','sokani','admin','system','moderator','genoryn','owner'))):
            raise ValueError('Choose 3–16 letters, digits or underscores. Start with a letter. Reserved names cannot be used.')
        if action=='register' and not 15<=len(password)<=128:
            raise ValueError('Use a passphrase of 15–128 characters.')
        if not password or len(password)>128:
            raise ValueError('Invalid credentials.')
        ticket=None
        with self.connect() as c:
            now=time.time()
            c.execute('DELETE FROM tickets WHERE expires<?',(now,))
            subject=name.lower()
            fails,until=c.execute('SELECT fails,cooldown FROM attempts WHERE subject=?',(subject,)).fetchone() or (0,0)
            if until>now:
                raise ValueError('Too many attempts. Wait a moment and try again.')
            ok=False
            if keeper:
                ok=c.execute('UPDATE codes SET used=? WHERE fingerprint=? AND used IS NULL',
                       (int(now),digest(password.strip()))).rowcount==1
            elif action=='register':
                ok=c.execute('INSERT OR IGNORE INTO players VALUES(?,?)',(name,PH.hash(password))).rowcount==1
                if not ok:
                    raise ValueError('That name is unavailable. Sign in or choose another.')
            else:
                existing=c.execute('SELECT name,verifier FROM players WHERE name=?',(name,)).fetchone()
                if existing:
                    name,verifier=existing
                    try:ok=PH.verify(verifier,password)
                    except VerifyMismatchError:pass
                else:
                    PH.hash(password)
            if ok:
                c.execute('DELETE FROM attempts WHERE subject=?',(subject,))
                ticket=secrets.token_urlsafe(32)
                c.execute('INSERT INTO tickets VALUES(?,?,?,?)',(digest(ticket),name,int(keeper),now+75))
            else:
                fails+=1
                c.execute('INSERT OR REPLACE INTO attempts VALUES(?,?,?)',(subject,fails,now+min(120,2**min(7,fails-5)) if fails>=5 else 0))
        if not ticket:
            raise ValueError('Invalid or already used code.' if keeper else 'Incorrect name or passphrase.')
        return ticket
    def blocked_players(self):
        with self.connect() as c:
            return [row[0] for row in c.execute('SELECT name FROM room_blocks ORDER BY name')]

    def block_player(self,name,blocked):
        with self.connect() as c:
            if blocked:
                c.execute('INSERT OR IGNORE INTO room_blocks VALUES(?)',(name,))
            else:
                c.execute('DELETE FROM room_blocks WHERE name=?',(name,))

    def redeem(self,ticket):
        if not isinstance(ticket,str) or len(ticket)!=43:
            return None
        with self.connect() as c:
            row=c.execute('DELETE FROM tickets WHERE fingerprint=? AND expires>=? RETURNING name,keeper',(digest(ticket),time.time())).fetchone()
            return (row[0],bool(row[1])) if row else None

