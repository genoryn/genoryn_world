"""Bake the launcher's abstract monochrome light fields locally in Chromium."""
from playwright.sync_api import sync_playwright
from pathlib import Path
from base64 import b64decode
out=Path(__file__).resolve().parents[1]/'Boarding/assets'
shader="""index=>{
const c=document.createElement("canvas");c.width=1280;c.height=720;
let g=c.getContext("2d"),data=g.createImageData(1280,720);
const l=index>3;index%=4;let s=817;
function gaussian(x){return Math.exp(-x*x)}
for(let i=0;i<data.data.length;i+=4){
 const x=i/4%1280/1280,y=(i/5120|0)/720,u=x-.4,v=y-.4;
 let b=.42*gaussian(2.5*u)*gaussian(2*v);
 if(index===0)b+=.63*gaussian(4*(x-.14))*gaussian(3*(y-.22))+.75*gaussian(4*(x-.84))*gaussian(3*(y-.91));
 if(index===1)b+=.49*gaussian(6*(y-.53-.33*Math.cos(5*x+1)))+.36*gaussian(10*(y-.36-.26*Math.cos(5*x)));
 if(index===2)b+=.39*gaussian((x-.48*y-.15)*11)+.25*gaussian((x-.48*y-.3)*9)+.58*gaussian((y+.58*x-1.28)*6);
 if(index===3)b+=.65*gaussian((x+.28*y-.76)*10)*gaussian(y*1.9)+.24*gaussian((x+.27*y-.64)*18)+.37*gaussian((x+.44*y-.32)*11);
 let n=(s=(s*16807)%2147483647)/2147483647-.5;
 const value=(l?250-54*b:4+60*b)+n*1.85;
 data.data[i]=data.data[i+1]=data.data[i+2]=value;data.data[i+3]=255;
}
g.putImageData(data,0,0);return c.toDataURL("image/webp",.84).split(",")[1];
}"""
with sync_playwright() as p:
    b=p.chromium.launch(channel='chrome',headless=True)
    page=b.new_page()
    for i in range(8):
        data=b64decode(page.evaluate(shader,i))
        (out/('%s%d.webp'%('light' if i>=4 else 'dark',i%4))).write_bytes(data)
        print(i,len(data))
    b.close()
