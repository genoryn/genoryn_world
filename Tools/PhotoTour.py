"""Group full-resolution Unity captures into a locally browsable, self-contained folder."""
import html,sys
from pathlib import Path
from zipfile import ZipFile,ZIP_STORED
from struct import unpack
root=Path(sys.argv[1])
sets=[
 ('Night service',[44,57,59,21,51,58,43,53,54]),
 ('Network',[10,49,50,47,18]),
 ('Sky terrace',[22,32,23,33,35,46,36,31,28,9,48]),
 ('Into the clouds',[11,37,38,39,40,41,42,45,52,19,34,56]),
 ('On board',[1,2,55,24,20,3,4,5,6,7,8,12,14,25,26,27]),
 ('Passengers',[13,15,16,17]),
 ('Live test',[60,29,30])]
files={int(p.name[:2]):p for p in root.glob('[0-9][0-9]-*.png')}
ids=[n for title,group in sets for n in group]
assert sorted(ids)==list(range(1,61))==sorted(files)
titles="""Boarding Meridian|Network model|Assembly hall|Host chair|Staircase|Upper lounge|Forward view|Workstation|Terrace doors|Miner towers|Highline station|Aft view|Passengers|Window seat|Zarazi Sokani|Traveller|Simulated connection|Genesis|Rain on glass|Miner detail|Sky terrace|Under the canopy|Platform entrance|Server gallery|Marketing|Team room|Two-seat studio|Patrol drone|Passenger display|Host controls|Cloud layer|Covered seating|Wet basalt|Window light|Light rain|Lightning over Genesis|Descending|Entering cloud|Inside the cloud|Neon in the glass|Breaking through|Ascending|Above the clouds|The network at midnight|Banking turn|Lightning on the terrace|Miner and relay|Upper deck|Network skyline|Observation deck|Lights in the mist|Drifting clouds|Arrival lighting|Zarazi in the assembly hall|Server cabling|Windward window|Inspection drone|Miner tower lift|100 models · render test|Entrance cue · visitor view""".split('|')
nav=[];sections=[]
for idx,(title,group) in enumerate(sets):
 nav.append(f'<a href="#s{idx}">{title}</a>')
 cards=[]
 for n in group:
  p=files[n]
  with p.open('rb') as f:
   header=f.read(24)
  assert header.startswith(b'\x89PNG')
  w,h=unpack('>II',header[16:])
  assert (w,h)==((1600,900) if n in (29,30,60) else (3200,1800))
  label=html.escape(titles[n-1])
  cards.append(f'<a class="card" href="{p.name}" data-name="{label}"><img alt="{label}" loading="lazy" width="{w}" height="{h}" src="{p.name}"><span><i>{n:02}</i> {label}</span></a>')
 sections.append(f'<section id="s{idx}"><h2>{title}</h2><div class="grid">'+''.join(cards)+'</div></section>')
page="""<!doctype html><html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>Genoryn World / Midnight</title>
<style>
*{box-sizing:border-box}body{margin:0 auto;background:#060a0d;color:#f1f6f5;font:16px system-ui;max-width:1960px;padding:0 4vw 6vw}
a,button{color:inherit;text-decoration:none;transition:color .2s}a:hover,button:hover,i,small{color:#64edc2}header{padding:56px 0 20px}
small,i{font:13px monospace;letter-spacing:.13em}i{margin-right:8px}h1{font-size:clamp(36px,5vw,90px);font-weight:520;letter-spacing:-.054em;margin:.2em 0}
p{max-width:760px;line-height:1.6;color:#abbabb}nav{position:sticky;top:0;background:#060a0df5;display:flex;gap:25px;overflow:auto;padding:16px 0;border-bottom:1px solid #293634;white-space:nowrap;font-size:14px}
section{scroll-margin-top:66px;margin:46px auto}h2{font-size:26px;font-weight:470} .grid{display:grid;gap:26px 20px;grid-template-columns:repeat(auto-fit,minmax(min(100%,370px),1fr))}
img{width:100%;height:auto;display:block;background:#101619}.card span{display:block;margin-top:10px}
dialog{background:#050909;color:white;border:0;width:100%;max-width:100%;height:100%;max-height:100%;padding:14px}
dialog img{height:calc(100% - 57px);object-fit:contain}footer{display:flex;align-items:center;justify-content:center;gap:14px;height:54px;font-size:14px}
button{font:inherit;border:1px solid #34514c;background:transparent;padding:.5em .9em;cursor:pointer}#caption{flex:1}body:has(dialog[open]){overflow:hidden}
</style><header><small>GENORYN WORLD &nbsp; / &nbsp; MERIDIAN &nbsp; / &nbsp; 0.3.3</small><h1>Midnight above the network</h1>
<p>60 Unity captures. Open a frame and use the arrow keys to move through the gallery. The tour uses an archived network snapshot, staged passengers and controlled weather. Frame 59 is a local rendering test with 100 animated figures. The last three frames show two clients connected to a live node.</p></header>
<nav>"""+''.join(nav)+'</nav>'+''.join(sections)+"""
<dialog id="view"><img alt="" id="large"><footer><span id="caption"></span><a id="full">Original</a><button id="prev" aria-label="Previous">←</button><button id="next" aria-label="Next">→</button><button id="close">Close</button></footer></dialog>
<script>
const cards=Array.from(document.querySelectorAll('.card')),get=id=>document.getElementById(id),dialog=get('view')
let current=0
function go(i){
 current=(i+cards.length)%cards.length
 const c=cards[current]
 get('large').src=c.href
 get('large').alt=c.dataset.name
 get('full').href=c.href
 get('caption').textContent=(current+1)+' / '+cards.length+'　'+c.dataset.name
 if(!dialog.open)dialog.showModal()
}
cards.forEach((c,i)=>c.onclick=e=>{e.preventDefault();go(i)})
get('prev').onclick=()=>go(current-1)
get('next').onclick=()=>go(current+1)
get('close').onclick=()=>dialog.close()
dialog.onkeydown=e=>{if(e.key==='ArrowRight')go(current+1);if(e.key==='ArrowLeft')go(current-1)}
</script></html>"""
index=root/'index.html'
index.write_text(page,encoding='utf8')
archive=root.with_name(root.name+'-Screens.zip')
with ZipFile(archive,'w',compression=ZIP_STORED) as z:
 for f in [index]+[files[n] for n in ids]:z.write(f,f.name)
with ZipFile(archive) as z:assert z.testzip() is None
print(len(files),'verified frames and gallery',archive.stat().st_size)
