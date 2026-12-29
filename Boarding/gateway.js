"use strict";
const el=s=>document.querySelector(s);
const ui={key:el('#password'),name:el('#user'),keep:el('#keep'),go:el('#go'),msg:el('#error'),form:el('#auth')};
let active=0,phase=new Date().getHours()%4,seq=0,busy=false,mode='login',native=null;

function orbital(){
 const c=el('canvas'),g=c.getContext("2d"),tok=getComputedStyle(root);
 const white=tok.getPropertyValue('--canvas').trim(),black=tok.getPropertyValue('--black').trim();
 let seed=561;
 const r=()=> (seed=seed*16807%2147483647)/2147483647,turn=2*Math.PI;
 g.translate(620,540);g.fillStyle=black;g.fillRect(-620,-540,1240,1080);
 function disc(x,y,size,alpha,color=white){
  g.globalAlpha=alpha;g.beginPath();g.fillStyle=color;g.arc(x,y,size,0,turn);g.fill()
 }
 function flare(x,y,radius,alpha){
  g.globalAlpha=alpha;const spot=g.createRadialGradient(x,y,0,x,y,radius);
  spot.addColorStop(0,white);spot.addColorStop(.09,tok.getPropertyValue('--ash').trim());spot.addColorStop(.35,tok.getPropertyValue('--lead').trim());spot.addColorStop(1,black);
  g.globalCompositeOperation='screen';g.fillStyle=spot;g.fillRect(x-radius,y-radius,radius*2,radius*2);g.globalCompositeOperation='source-over';
 }
 function orbit(rx,ry,angle,alpha,lw=1,start=0,end=turn){
  g.beginPath();g.ellipse(0,0,rx,ry,angle,start,end);g.strokeStyle=white;g.lineWidth=lw;g.globalAlpha=alpha;g.stroke()
 }
 flare(0,0,528,.65);
 for(let k=0;k<1300;k++){
  const theta=turn*r(),d=190+r()*340;
  disc(d*Math.cos(theta),d*Math.sin(theta),.25+r()*1.5,r()*.62);
 }
 for(let k=0;k<4;k++)orbit([206,312,384,457][k],[206,312,384,457][k],0,k===1?.4:.2,1.3);
 for(let k=0;k<192;k++){
  const a=turn*k/192; g.globalAlpha=k%12?.22:.71;g.lineWidth=k%12?1:2;
  const l=k%12?461:469;g.beginPath();g.moveTo(453*Math.cos(a),453*Math.sin(a));g.lineTo(l*Math.cos(a),l*Math.sin(a));g.stroke()
 }
 // Meridian plane, thousands of discrete stars with denser filaments at the bright edge.
 const paths=[[-.435,592,174],[-.416,554,158],[.48,490,256],[-1.21,428,309],[.41,448,238]];
 paths.forEach(([a,rx,ry],i)=>{
  orbit(rx,ry,a,i===0?.56:.25,i===0?1.7:1);
  g.save();g.rotate(a);
  for(let j=0;j<(i===0?3800:130);j++){
   const t=turn*r(),n=(r()+r()+r()-1.5)*r()*(i===0?72:20);
   disc((rx+n)*Math.cos(t),(ry+n)*Math.sin(t),.34+r()*1.58,r()*.68)
  }
  g.restore()
 });
 for(let i=0;i<12500;i++){
  const t=turn*r(),f=Math.cos(t*3-.3)*.5+.5,rad=305+(r()+r()+r()-1.48)*(6+f*68);
  const x=rad*Math.cos(t),y=rad*Math.sin(t);
  disc(x,y,r()*1.54+.3,r()*.7);
  if(i%145===0){flare(x,y,14,.5);disc(x,y,2.4,.96)}
 }
 let nodes=[];
 for(let i=0;i<63;i++){
  const a=turn*r(),d=255+r()*153;
  let x=Math.cos(a)*d,y=Math.sin(a)*d;
  for(let [u,v] of nodes)if(Math.hypot(x-u,y-v)<188){
   g.globalAlpha=.15;g.lineWidth=1.18;g.beginPath();g.moveTo(x,y);g.lineTo(u,v);g.stroke()
  }
  nodes.push([x,y]);disc(x,y,r()*3+.7,.87)
 }
 for(let i=0;i<13;i++){
  const a=i*2.399,d=[384,312,457,312][i%4],x=Math.cos(a)*d,y=Math.sin(a)*d;
  flare(x,y,53,.7);flare(x,y,19,.95);disc(x,y,r()*4+3,.99);
 }
 for(let i=0;i<3;i++){
  const a=[-.54,2.68,-2.16][i],d=[312,312,384][i],x=Math.cos(a)*d,y=Math.sin(a)*d;
  flare(x,y,124,1);flare(x,y,51,.99);disc(x,y,8,1);
  g.save();g.translate(x,y);g.scale(1,.028);flare(0,0,234,.91);g.restore()
 }
 disc(0,0,187,.935,black);orbit(188,188,0,.4,1.6);orbit(194,194,0,.18);
}
orbital();
function updateAppearance(){
 el('#theme use').setAttribute('href',root.dataset.theme==='dark'?'#sun':'#moon');
 el('#fx span').textContent='Effects '+(root.dataset.fx==='full'?'on':'off');
 el('#fx').setAttribute('aria-pressed',root.dataset.fx==='full');
 try{localStorage.setItem('genoryn.display',JSON.stringify({theme:root.dataset.theme,fx:root.dataset.fx}))}catch(e){}
}
async function backdrop(next,manual=false){
 const id=++seq,imgs=document.querySelectorAll('#sky img'),pic=imgs[active];
 pic.src='assets/'+root.dataset.theme+next+'.webp';
 try{await pic.decode()}catch(e){return}
 if(id!==seq||(!manual&&(document.hidden||busy||root.dataset.fx==='low')))return;
 pic.classList.add('up');imgs[1-active].classList.remove('up');active=1-active;phase=next;
}
el('#theme').onclick=()=>{root.dataset.theme=root.dataset.theme==='dark'?'light':'dark';updateAppearance();backdrop(phase,true)};
el('#fx').disabled=reduced;
el('#fx').onclick=()=>{root.dataset.fx=root.dataset.fx==='full'?'low':'full';updateAppearance()};
setInterval(()=>{if(!busy&&!document.hidden&&root.dataset.fx==='full')backdrop((phase+1)%4)},45000);
updateAppearance();backdrop(phase,true);
function mask(show){
 ui.key.type=show?'text':'password';
 el('#show').setAttribute('aria-pressed',String(show));el('#show').setAttribute('aria-label',show?'Hide password':'Show password');
}
function select(action,focus=true){
 if(busy)return;
 mode=action;const reg=action==='register',owner=action==='keeper';
 el('.modes').hidden=el('#player').hidden=el('.remember').hidden=ui.name.disabled=owner;
 el('#login').setAttribute('aria-pressed',String(!reg));el('#register').setAttribute('aria-pressed',String(reg));
 el('#access').textContent=owner?'PRIVATE ACCESS':'PLAYER ACCESS';
 el('h1').textContent=owner?'Zarazi Sokani':reg?'Create account':'Welcome back';
 el('#subtitle').textContent=owner?'Enter your private one-time code.':reg?'Choose a name for the other passengers to see.':'Sign in to board the train.';
 el('#keyLabel').textContent=owner?'One-time code':'Password';
 el('#hostNote').hidden=!owner;el('#generate').hidden=!reg;
 ui.name.placeholder=reg?'3–16 letters, numbers or underscores':'Enter your username';
 ui.key.placeholder=owner?'Enter access code':reg?'At least 15 characters':'Enter your password';
 el('#go span').textContent=reg?'Create and enter':'Enter world';
 ui.msg.textContent='';ui.form.reset();mask(false);
 if(focus){ui.form.classList.remove('show');void ui.form.offsetWidth;ui.form.classList.add('show');(owner?ui.key:ui.name).focus()}
}
el('#register').onclick=()=>{if(mode==='login')select('register')};
el('#login').onclick=()=>{if(mode==='register')select('login')};
el('#show').onclick=()=>mask(ui.key.type==='password');
el('#generate').onclick=()=>{
 if(!native||busy||mode!=='register')return;
 native.generate(p=>{if(mode==='register'){ui.key.value=p;mask(true);ui.key.focus();ui.key.select();ui.msg.textContent='Save this password before you enter.'}})
};
function connect(api){
 native=api;
 api.initial(payload=>{
  const {owner,profile}=JSON.parse(payload);
  select(owner?'keeper':'login',false);
  if(!owner&&profile){ui.name.value=profile[0];ui.key.value=profile[1];ui.keep.checked=true}
  ui.go.disabled=false;
 });
}
if(window.qt&&window.QWebChannel)new QWebChannel(qt.webChannelTransport,c=>connect(c.objects.access));
else if(!window.qt)select(location.hash==='#host'?'keeper':'login',false);
ui.form.onsubmit=e=>{
 e.preventDefault();
 if(!native||busy)return;
 ui.msg.textContent='';busy=true;ui.go.disabled=true;
 native.submit(mode,ui.name.value.trim(),ui.key.value,ui.keep.checked,error=>{
  if(!error){ui.key.value='';el('#go span').textContent='Boarding…';return}
  busy=false;ui.go.disabled=false;ui.msg.textContent=error;
  if(mode!=='register'){ui.key.value='';mask(false)}
  ui.key.focus();
 });
};
document.addEventListener('keydown',e=>{if(e.key==='Escape'&&native&&!busy)native.close()});

