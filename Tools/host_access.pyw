"""Private Windows user only. Never run this viewer on a shared machine."""
import sys,asyncio,os,secrets,json
from pathlib import Path
from tkinter import Tk,Label,Button,Entry,StringVar,messagebox
import win32crypt
root=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(root))
vault=Path(os.environ['LOCALAPPDATA'])/'GenorynWorldOperator'
win=Tk()
win.title('Genoryn World   /   Operator')
win.configure(bg='#0b0b0b')
win.geometry('580x476')
win.resizable(False,False)
def title(text,y,size=11,color='#aaa'):
    Label(win,text=text,fg=color,bg='#0b0b0b',font=('Segoe UI',size),anchor='w').place(x=32,y=y,width=520)
title('GENORYN WORLD      /      PRIVATE',22)
title('Zarazi Sokani',52,23,'white')
try:
    data=json.loads(win32crypt.CryptUnprotectData((vault/'operator.dpapi').read_bytes(),None,None,None,1)[1])
except Exception:
    win.withdraw()
    messagebox.showerror('Operator','The protected credentials are unavailable for this Windows user.')
    raise SystemExit(1)
def box(y,value):
    v=StringVar(value=value)
    e=Entry(win,textvariable=v,show='*',fg='white',bg='#1e1e1e',font=('Consolas',13),bd=0)
    e.place(x=34,y=y,width=512,height=34)
    return v,e
title('Online account   /   Zarazi',109)
secret,field=box(141,data['password'])
title('One-time code   /   Discard after submitting',197)
otp,code=box(229,'')
def show():
    field.config(show='' if field.cget('show') else '*')
    code.config(show=field.cget('show'))
    win.after(30000,hide)
def hide():
    field.config(show='*');code.config(show='*')
def issue():
    for i,s in enumerate(data['codes']):
        try:
            with (vault/f'issued-{i:03d}').open('xb'):pass
        except FileExistsError:continue
        otp.set(s)
        field.config(show='*');code.config(show='')
        win.after(30000,hide)
        return
    messagebox.showerror('Codes','Reprovision your private host before attempting another login.')
def button(s,x,y,w,action):
    Button(win,text=s,command=action,font=('Segoe UI',11,'bold'),fg='black',bg='white',bd=0).place(x=x,y=y,width=w,height=40)
button('Reveal for 30 s',34,283,244,show)
button('Issue next code',292,283,254,issue)
title('Remote access requires an approved IP and a verified room.',343,10)
local=False
def launch():
    global local
    local=True
    win.destroy()
button('Board a private local train as Zarazi',34,393,512,46,launch)
win.mainloop()
if local:
    from identity import Accounts,digest
    from session import PORT,Room,open_game
    accounts=Accounts()
    value=secrets.token_urlsafe(32)
    with accounts.connect() as db:db.execute('INSERT INTO codes(fingerprint) VALUES(?)',(digest(value),))
    ticket=accounts.enter('keeper','',value)
    def start():open_game('127.0.0.1','',ticket)
    try:asyncio.run(Room('',accounts).run('127.0.0.1',PORT,start))
    except OSError as e:
        if e.errno not in (10048,98):raise
        start()

