"""Exercise the compiled executable and the actual loopback host. No microphone use."""
import sys, os, asyncio, subprocess, pathlib, time, json
from contextlib import suppress
sys.path.insert(0,str(pathlib.Path(__file__).resolve().parents[1]))
from session import Room, EXE, ROOT, encode
async def exercise():
 import tempfile
 from identity import Accounts,digest
 import secrets
 temp=tempfile.TemporaryDirectory()
 accounts=Accounts(pathlib.Path(temp.name))
 code=secrets.token_urlsafe(24)
 with accounts.connect() as db:db.execute('INSERT INTO codes(fingerprint) VALUES(?)',(digest(code),))
 tickets=[accounts.enter('keeper','',code),accounts.enter('register','CloudWalker',secrets.token_urlsafe(18))]
 room=Room('', accounts)
 stop='--stop' in sys.argv
 window='--window' in sys.argv
 salon='--salon' in sys.argv
 if stop:room.departure-=12
 port=47531
 paths=[ROOT/'work'/('play%d.log'%i) for i in range(2)]
 started=time.time()
 children=[]
 task=asyncio.create_task(room.run('127.0.0.1',port))
 await asyncio.sleep(.45)
 try:
  for i,log in enumerate(paths):
   env=dict(os.environ,GNRWORLD_HOST='127.0.0.1',GNRWORLD_PORT=str(port),GNRWORLD_CODE='',GNRWORLD_TICKET=tickets[i],GNRWORLD_WALKTEST=str(i+1) if not window and not salon and not stop and '--ride' not in sys.argv else '',GNRWORLD_TRANSITTEST='4' if salon else '3' if window else '2' if stop else '1' if '--ride' in sys.argv else '')
   proof='--proof' in sys.argv and '--ride' in sys.argv
   if proof:env['GNRWORLD_PROOF']=str(ROOT/'work')
   si=subprocess.STARTUPINFO();si.dwFlags=subprocess.STARTF_USESHOWWINDOW;si.wShowWindow=0
   children.append(subprocess.Popen([str(EXE),*(['-force-d3d11','-disable-flip-model'] if proof else []),'-screen-fullscreen','0','-screen-width','1600','-screen-height','900','-logFile',str(log)],cwd=EXE.parent,env=env,startupinfo=si))
   if proof:
    # A hidden swapchain has no usable UI pixels. Render these two disposable
    # clients off-screen, behind other windows and without taking focus.
    import win32gui,win32process,win32con,win32api
    x=win32api.GetSystemMetrics(win32con.SM_XVIRTUALSCREEN)-3000
    def place(hwnd,_):
     if win32process.GetWindowThreadProcessId(hwnd)[1]==children[-1].pid and win32gui.GetClassName(hwnd)=='UnityWndClass':
      win32gui.SetWindowPos(hwnd,win32con.HWND_BOTTOM,x,-3500,0,0,win32con.SWP_NOACTIVATE|win32con.SWP_NOSIZE|win32con.SWP_SHOWWINDOW)
    for step in range(8):
     await asyncio.sleep(.18)
     win32gui.EnumWindows(place,None)
   else:await asyncio.sleep(1.1)
  for j in range(56):
   await asyncio.sleep(.35)
   if len(room.clients)==2 and all(x.placed for x in room.clients.values()) and room.state:break
  assert len(room.clients)==2 and all(x.placed for x in room.clients.values())
  assert sum(x.keeper for x in room.clients.values())==1
  # Windows may start the second process faster than the first. Only a
  # passenger already online at the host's arrival hears that announcement.
  guest_first=not min(room.clients.values(),key=lambda client:client.ident).keeper
  if proof:
   import ipaddress
   from management import Console
   console=Console(room,ipaddress.ip_address('127.0.0.1'),dict(codes=[]),local=True)
   async def announce():
    await asyncio.sleep(5)
    console.change(dict(action='schedule',scope='selected',confirm='selected',invited=['CloudWalker'],title='Marketing team briefing',room='Assembly Hall',starts=int(time.time()//3600)*3600+86400))
   asyncio.create_task(announce())
  print('Connected both 3D clients to block',room.state['height'],'| characters',[(x.ident,x.keeper) for x in room.clients.values()])
  if stop or window or salon or '--ride' in sys.argv:
   for _ in range(168 if stop else 94):
    await asyncio.sleep(1)
    if all(p.poll() is not None for p in children):break
  else:await asyncio.sleep(4)
  for f in paths:
   txt=f.read_text(errors='replace')
   for line in txt.splitlines():
    if any(k in line for k in ['Room connected','Genoryn World |','Exception','Error:','walk-test','WARNING:','Ride proof','transit FAIL','Service brake','Window seated','Salon seated','Terrace test','Route corrected']):print(line[:170])
   # The host triggers the system announcement on entry. Only the
   # regular passenger receives the private boarding greeting.
   host=f==paths[0]
   assert txt.count('Private boarding greeting')==int(not host)
   assert txt.count('Server arrival announcement')==int(host or guest_first)
   assert ('Room connected as Zarazi' if host else 'Room connected as visitor') in txt
   assert 'live True' in txt and 'Room connected' in txt
   if stop:
    assert 'transit finished' in txt and 'transit FAIL' not in txt and 'Route corrected' not in txt
    assert 'Terrace test returned' in txt and txt.count('Service brake')==1 and txt.count('Train departure')==1
   elif salon:
    assert 'transit finished' in txt and 'transit FAIL' not in txt and 'Route corrected' not in txt
    assert ('Salon seated 172' if f==paths[0] else 'Salon seated 181') in txt
   elif window:
    assert 'transit finished' in txt and 'transit FAIL' not in txt and 'Route corrected' not in txt
    assert ('Window seated 163' if f==paths[0] else 'Window seated 169') in txt
   elif '--ride' in sys.argv:
    assert 'transit finished' in txt and 'transit FAIL' not in txt
    assert 'Route corrected' not in txt and txt.count('Assembly arrival cue')==1
   elif f==paths[0]:
    assert "walk-test completed" in txt and "walk-test failed" not in txt
   assert 'Exception' not in txt and 'Error:' not in txt
  if proof:
   for image in ('29-Live.png','30-HostControls.png','60-GuestArrival.png','61-Chat.png','62-Meetings.png'):
    f=ROOT/'work'/image
    assert f.stat().st_mtime>=started-1 and f.stat().st_size>50000
  print("PASS native Unity clients, roles, chain, pose relay")
 finally:
  for p in children:
   if p.poll() is None:p.terminate()
   p.wait(4)
  task.cancel()
  with suppress(asyncio.CancelledError):await task
if __name__=='__main__':asyncio.run(exercise())
