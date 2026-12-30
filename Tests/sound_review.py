"""Loopback integration checks for a dedicated Unity sound review build only."""
import asyncio, os, sys, subprocess, time
from pathlib import Path
root=Path(__file__).resolve().parents[1]
at=root/'work'/'sound048'
sys.path.insert(0,str(root))
from session import Room,seat_location,encode
class Guests:
 def redeem(self,ticket):
  if ticket=='fixture':return ('Zarazi',True)
class Suite(Room):
 chats=0
 frames=0
 def handle(self,g,m):
  if m['kind']=='chat':
   if m.get('detail')=='Retry sample':return g.send(encode(dict(kind='slow',detail='Please wait before sending another message.')))
   self.chats+=1
  if m['kind']=='voice':self.frames+=1
  super().handle(g,m)
async def run():
 s=Suite('loopcheck',Guests())
 async with await asyncio.start_server(s.connect,'127.0.0.1',0,limit=2048) as server:
  env={k:v for k,v in os.environ.items() if not k.startswith('GNRWORLD_') and not k.upper().endswith(('TOKEN','SECRET','PASSWORD','API_KEY'))}
  env.update(GNRWORLD_HOST='127.0.0.1',GNRWORLD_PORT=str(server.sockets[0].getsockname()[1]),GNRWORLD_TICKET='fixture',GNRWORLD_CODE='loopcheck',GNRWORLD_PROOF=str(at),GNRWORLD_TRANSITTEST='5')
  p=await asyncio.create_subprocess_exec(str(at/'bin/GenorynWorld.exe'),'-force-d3d11','-screen-fullscreen','0','-screen-width','1440','-screen-height','810','-logFile',str(at/'ui.log'),env=env,creationflags=subprocess.CREATE_NO_WINDOW,startupinfo=hide())
  try:
   # Show the QA surface outside the desktop work area so Unity renders IMGUI.
   import ctypes as ct
   api=ct.windll.user32
   @ct.WINFUNCTYPE(ct.c_bool, ct.c_void_p, ct.c_void_p)
   def windows(hwnd, param):
    pid=ct.c_uint()
    api.GetWindowThreadProcessId(ct.c_void_p(hwnd),ct.byref(pid))
    name=ct.create_unicode_buffer(300);api.GetClassNameW(ct.c_void_p(hwnd),name,300)
    if pid.value==p.pid and name.value=='UnityWndClass':
     api.SetWindowPos(ct.c_void_p(hwnd),0,-6200,-4600,0,0,0x55)
    return True
   for _ in range(600):
    if _%10==0:api.EnumWindows(windows,0)
    if s.clients:
     g=next(iter(s.clients.values()))
     g.x,g.y,g.z=seat_location(101);g.placed=True
     s.action(g,dict(kind='sit',seat=101),time.monotonic())
     break
    if p.returncode is not None:break
    await asyncio.sleep(.025)
   await asyncio.wait_for(p.wait(),36)
  finally:
   if p.returncode is None:p.terminate()
  lines=(at/'ui.log').read_text(errors='replace')
  print('\n'.join(x for x in lines.splitlines() if x.startswith(('PASS','FAIL','Devices','Output packets','SOUND REVIEW')) or 'Exception:' in x)[:1300])
  print('Room received',s.chats,'messages and',s.frames,'microphone test frames')
  assert 'SOUND REVIEW COMPLETE' in lines and 'FAIL ' not in lines and s.chats==2 and not s.frames
def hide():
 info=subprocess.STARTUPINFO()
 info.dwFlags|=subprocess.STARTF_USESHOWWINDOW
 info.wShowWindow=subprocess.SW_HIDE
 return info
if __name__=='__main__':asyncio.run(run())
