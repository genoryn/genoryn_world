"""Monochrome boarding desk. Only the signed release channel can enable the online room."""
import asyncio,os,sys,secrets,threading,queue,subprocess
from pathlib import Path
import tkinter as tk
from tkinter import messagebox
from PIL import Image,ImageTk,ImageOps
import trust,relay
ROOT=Path(sys.executable).parent if getattr(sys,'frozen',False) else Path(__file__).resolve().parents[1]/'work/bundle'
PLAYER=ROOT/'Game/GenorynWorld.exe'
BLACK='#080808'
GREY='#b2b2b2'
WHITE='#f9f9f9'

class Boarding:
    def __init__(self,window):
        self.events=queue.Queue()
        self.root=window
        self.busy=False
        window.title('Genoryn World     /     Meridian')
        icon=Path(__file__).with_name('app.ico')
        if icon.exists():window.iconbitmap(str(icon))
        window.configure(bg=BLACK)
        window.resizable(False,False)
        w,h=min(window.winfo_screenwidth()-24,1030),min(window.winfo_screenheight()-80,630)
        window.geometry(f'{w}x{h}+{(window.winfo_screenwidth()-w)//2}+{max(0,(window.winfo_screenheight()-h)//2-18)}')
        self.panel=tk.Frame(window,bg=BLACK)
        self.panel.place(x=w-424,y=0,width=424,height=h)
        canvas=tk.Canvas(window,bg=BLACK,bd=0,highlightthickness=0)
        canvas.place(x=0,y=0,width=w-424,height=h)
        self.photo=ImageTk.PhotoImage(ImageOps.fit(Image.open(Path(__file__).with_name('window.jpg')),(w-424,h),centering=(.34,.5)))
        canvas.create_image(0,0,anchor='nw',image=self.photo)
        canvas.create_text(31,41,anchor='w',text='Genoryn World',font=('Segoe UI',19,'bold'),fill='white')
        canvas.create_text(31,h-111,anchor='w',text='ORBITAL LINE    /    01',fill='white',font=('Consolas',11))
        canvas.create_text(28,h-63,anchor='w',text='Meridian',fill='white',font=('Segoe UI',34,'bold'))
        self.root.bind('<Escape>',lambda e:self.root.destroy())
        self.label(65,'Checking your copy',22,WHITE,True)
        self.status=self.label(136,'Verifying game files…',11)
        self.root.after(80,self.poll)
        threading.Thread(target=self.boot,daemon=True).start()
    def label(self,y,text,size=10,tint=GREY,bold=False):
        obj=tk.Label(self.panel,text=text,fg=tint,bg=BLACK,anchor='w',font=('Segoe UI',size,'bold' if bold else 'normal'),wraplength=343,justify='left')
        obj.place(x=35,y=y,width=351)
        return obj
    def button(self,x,y,w,caption,fn,primary=False):
        b=tk.Button(self.panel,text=caption,command=fn,bg=WHITE if primary else '#202020',fg=BLACK if primary else WHITE,activebackground='#d6d6d6',activeforeground='black',bd=0,relief='flat',cursor='hand2',font=('Segoe UI',11,'bold'))
        b.place(x=x,y=y,width=w,height=45 if primary else 34)
        return b
    def poll(self):
        while not self.events.empty():
            cmd,val=self.events.get()
            if cmd=='ready':
                self.root.withdraw()
            if cmd=='finished' and self.root.state()=='withdrawn':
                self.root.destroy()
                return
            if cmd=='exit':
                self.root.destroy()
                return
            if cmd=='error':
                self.busy=False
                self.status.config(text=val)
                if hasattr(self,'submit'):self.submit.config(state='normal')
            elif cmd=='form':self.form('login',val)
            elif cmd=='status':self.status.config(text=val)
        self.root.after(65,self.poll)
    def boot(self):
        try:
            self.build=trust.integrity(ROOT)
            pinned=trust.installed_room(ROOT)
        except Exception:
            self.events.put(('error','Game files changed or incomplete. Reinstall from the official GitHub release.'))
            return
        self.endpoint=None
        self.events.put(('status','Checking for a signed update…'))
        try:
            item=trust.channel()
        except Exception:
            self.endpoint=pinned
            self.events.put(('form','Official room   /   Update check offline' if pinned else 'Local play only'))
            return
        try:
            if trust.number(item['version'])>trust.number(trust.VERSION):
                path=trust.download(item,lambda n:self.events.put(('status',f'Downloading version {item["version"]}   /   {n}%')))
                if getattr(sys,'frozen',False):
                    import ctypes
                    ctypes.windll.kernel32.SetDllDirectoryW(None)
                subprocess.Popen([str(path),'/SILENT','/NORESTART','/UPDATE','/CLOSEAPPLICATIONS'],cwd=path.parent)
                self.events.put(('exit',None))
                return
            if trust.number(item['version'])<trust.number(trust.VERSION):
                # An already verified newer install never takes an endpoint from an earlier release.
                self.endpoint=pinned
                self.events.put(('form','Official room' if pinned else 'Local play only'))
                return
            if item['version']!=trust.VERSION or item['build']!=self.build:raise ValueError()
            self.endpoint=item.get('room')
            self.events.put(('form','Official room' if self.endpoint else 'Local play   /   Online room pending'))
        except Exception:
            self.events.put(('error','Unable to verify this update. Reopen the launcher or install the official release manually.'))
    def form(self,mode,note):
        if self.busy:return
        for it in self.panel.winfo_children():it.destroy()
        self.mode=mode
        if mode not in ('login','register'):raise ValueError('Unknown mode')
        self.label(35,'GENORYN WORLD     /     '+trust.VERSION,10)
        self.label(66,{'register':'Create account','login':'Welcome back'}[mode],25,WHITE,True)
        self.label(124,note,10)
        def field(y,title,secret=False):
            self.label(y,title,10,WHITE,True)
            f=tk.Entry(self.panel,show='•' if secret else '',relief='flat',bg='#191919',fg=WHITE,insertbackground=WHITE,font=('Segoe UI',12),highlightbackground='#383838',highlightcolor='#dedede',highlightthickness=1)
            f.place(x=36,y=y+26,width=348,height=39)
            return f
        self.name=field(168,'Username')
        self.password=field(251,'Password' if mode!='register' else 'Password    /    15+ characters',True)
        self.name.focus_set()
        def show():self.password.config(show='' if self.password.cget('show') else '•')
        self.button(289,326,95,'Show / hide',show)
        if mode=='register':
            def generate():
                self.password.delete(0,'end');self.password.insert(0,secrets.token_urlsafe(18));self.password.config(show='')
                self.status.config(text='Save this password before boarding.')
            self.button(36,326,142,'Generate',generate)
        self.status=self.label(364,'Online accounts are separate. Register on first use.' if self.endpoint and mode=='login' else 'Use a separate game password.',10)
        self.submit=self.button(36,416,348,'Create and board' if mode=='register' else 'Board train',self.enter,True)
        self.button(36,475,348,'Already registered?  Sign in' if mode=='register' else 'New passenger?  Register',lambda:self.form('login' if mode=='register' else 'register',note))
        self.root.bind('<Return>',lambda e:self.enter())
        if self.root.winfo_height()>567:self.label(self.root.winfo_height()-51,'SPACE   /   Passenger menu in the train',10)
    def enter(self):
        if self.busy:return
        self.busy=True
        self.submit.config(state='disabled')
        self.status.config(text='Opening your session…')
        name=self.name.get().strip()
        data=dict(mode=self.mode,name=name,password=self.password.get())
        self.password.delete(0,'end')
        def run():
            try:asyncio.run(relay.room(data,self.endpoint,self.build,PLAYER,lambda:self.events.put(('ready',None))))
            except Exception as error:
                msg=str(error) if not self.endpoint and isinstance(error,ValueError) else ('Access denied. Check your account or register first.' if isinstance(error,ValueError) else 'Unable to reach the room. Check your connection.')
                self.events.put(('error',msg))
        # A room owner stays alive until the last connected player leaves.
        def worker():
            run()
            self.events.put(('finished',None))
        threading.Thread(target=worker,daemon=False).start()
    def wait(self):
        self.root.mainloop()

if __name__=='__main__':
    if '--verify' in sys.argv:
        try:trust.integrity(ROOT)
        except Exception:sys.exit(3)
        sys.exit(0)
    Boarding(tk.Tk()).wait()

