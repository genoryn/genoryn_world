"""Rasterize the setup sidebar and icon from the boarding mark and a Unity frame."""
from pathlib import Path
from PIL import Image,ImageDraw,ImageOps,ImageFont
import os
root=Path('Release')
fonts=Path('Game/Assets/Resources')
out=Path('work/wizard')
out.mkdir(exist_ok=True,parents=True)
def mark(w):
    t=Image.new('RGB',(256,256),'black')
    d=ImageDraw.Draw(t)
    d.arc((32,32,224,224),0,319,fill='white',width=36)
    d.rectangle((130,121,224,146),'white')
    for x in (99,142):
        d.rectangle((x,12,x+14,42),'white')
        d.rectangle((x,214,x+14,244),'white')
    return t.resize((w,w),Image.Resampling.LANCZOS)
# Reuse the same Genoryn silhouette in the player, desktop launcher and installer.
mark(256).save(fonts/'GenorynMark.png')
mark(256).save(out/'app.ico',sizes=[(16,16),(24,24),(32,32),(48,48),(64,64),(128,128),(256,256)])
mark(110).save(out/'symbol.bmp')
img=ImageOps.fit(Image.open(root/'window.jpg').convert('RGB'),(492,942),centering=(.32,.5))
d=ImageDraw.Draw(img,'RGBA')
for i in range(942):
    a=max(0,1-i/421,(i-511)/431)
    d.line((0,i,492,i),(3,3,3,int(a*250)))
img.paste(mark(86),(36,46))
d.text((34,147),'Genoryn',font=ImageFont.truetype(str(fonts/'Grotesk.ttf'),68),fill='white')
d.text((34,221),'World',font=ImageFont.truetype(str(fonts/'Grotesk.ttf'),68),fill='#bfbfbf')
d.line((38,800,450,800),fill='#737373',width=2)
d.text((34,834),'MERIDIAN  /  LINE 01',font=ImageFont.truetype(str(fonts/'Plex.ttf'),30),fill='white')
img.save(out/'side.bmp')
