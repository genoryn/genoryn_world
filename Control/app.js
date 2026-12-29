'use strict';
const key=location.hash.slice(1), $=id=>document.getElementById(id);
history.replaceState(null,'','/');
let token=false,page=0,pending=null,requesting=false,notice;
const labels={admission:'New arrivals',registration:'Registration',chat:'World chat',voice:'Voice relay',ban:'Block',unban:'Unblock',kick:'Disconnect',delete:'Delete',rename:'Rename',disconnect:'End passenger sessions',restart:'Restart game service',revoke:'Revoke admin session'};
function say(msg){$('toast').textContent=msg;clearTimeout(notice);notice=setTimeout(()=>$('toast').textContent='',3600)}
function item(tag,text,cls){const n=document.createElement(tag);if(cls)n.className=cls;n.textContent=text;return n}
function button(text,fn,cls){const b=item('button',text,cls);b.onclick=fn;return b}
async function call(obj){
 const r=await fetch('/call',{method:'POST',headers:{'Content-Type':'application/json','X-Board':key},body:JSON.stringify(obj),cache:'no-store'});
 if(!r.ok)throw Error('Request denied');
 return r.json()
}
function signedOut(){
 closeComposer();$('calendar').replaceChildren();pending=null;
 token=false;$('login').hidden=false;$('panel').hidden=$('exit').hidden=true;
 $('clock').textContent='';$('people').replaceChildren();$('events').replaceChildren();$('auth').reset();$('verify').close()
}
function confirmAction(action,name='',extra={}){
 if(requesting)return;
 pending={action,name,...extra};
 $('intent').textContent=labels[action]+(name?' · '+name:'');
 const phrase=action==='delete'?name:['disconnect','restart','revoke'].includes(action)?action:'';
 $('answer').hidden=!(phrase||action==='rename');$('answer').required=!$('answer').hidden;$('answer').value='';
 $('hint').textContent=action==='delete'?'This permanently removes the game account and its block. Type the exact username to continue.':
 action==='rename'?'Enter the new username. The current session will close.':phrase?'Type '+phrase+' to continue.':
 'enabled' in extra?(extra.enabled?'Enable this setting?':'Disable this setting?'):'Apply this action to the selected passenger?';
 $('verify').showModal()
}
$('cancel').onclick=()=>$('verify').close();
$('confirm').onsubmit=async e=>{
 e.preventDefault();const req=pending;
 if(req.action==='rename')req.new=$('answer').value;
 else if(req.action==='schedule' && req.scope==='website' && $('answer').value!=='website'){say('Type website to publish.');return}
 else if(!['schedule','cancel'].includes(req.action))req.confirm=$('answer').value;
 $('verify').close();
 try{requesting=true;await call(req);requesting=false;if(req.action==='schedule')closeComposer();say('Action saved');if(['revoke','restart'].includes(req.action))signedOut();else await refresh()}catch{say('Check the date, account names and your session.')}finally{requesting=false}
};
function draw(s){
 board(s);
 $('clock').textContent='ZARAZI   /   '+Math.floor(s.remaining/60)+'m '+s.remaining%60+'s';
 $('running').textContent='UPTIME   '+Math.floor(s.uptime/3600)+'h '+Math.floor(s.uptime%3600/60)+'m';
 $('metrics').replaceChildren();
 for(const [k,v] of [['ONLINE',s.online+' / 100'],['ACCOUNTS',s.total],['BLOCKED',s.blocked],['NETWORK',s.live?'#'+s.height:'Archive']]){
  const el=item('div','','metric');el.append(item('small',k),item('strong',v));$('metrics').append(el)
 }
 $('people').replaceChildren();
 for(const p of s.players){
  const row=item('div','','person'),who=item('b',p.name);
  if(!$('composer').hidden && $('scope').value==='selected')row.append(button(picked.has(p.name)?'Selected':'Invite',()=>pick(p.name),picked.has(p.name)?'on':''));
  who.append(item('small',p.blocked?'BLOCKED':p.online?'CONNECTED':'OFFLINE'));row.append(who);
  for(const op of [...(p.online?['kick']:[]),p.blocked?'unban':'ban','rename','delete'])row.append(button(labels[op],()=>confirmAction(op,p.name)));
  $('people').append(row)
 }
 if(!s.players.length)$('people').append(item('p','No matching accounts.'));
 page=s.page;$('pages').textContent=(page+1)+' / '+s.pages;$('prev').disabled=page===0;$('next').disabled=page+1>=s.pages;
 $('switches').replaceChildren();
 for(const [flag,on] of Object.entries(s.flags)){
  const row=item('div','','action');row.append(item('span',labels[flag]),button(on?'On':'Off',()=>confirmAction(flag,'',{enabled:!on}),on?'on':''));$('switches').append(row)
 }
 $('ops').replaceChildren();
 for(const a of s.local?['disconnect','revoke']:['disconnect','revoke','restart'])$('ops').append(button(labels[a],()=>confirmAction(a)));
 $('events').replaceChildren();
 for(const [stamp,act,id] of s.trail)$('events').append(item('p',new Date(stamp*1000).toLocaleTimeString()+'  '+act+'  '+id))
}
async function refresh(){
 if(!token||requesting||$('verify').open)return;
 requesting=true;
 try{draw(await call({action:'state',query:$('search').value.replace(/[^a-z0-9_]/ig,''),page}))}
 catch{signedOut();$('error').textContent='Session ended. Sign in again.'}
 finally{requesting=false}
}
$('exit').onclick=async()=>{try{await call({action:'logout'})}finally{signedOut()}};
$('auth').onsubmit=async e=>{
 e.preventDefault();$('error').textContent='';
 try{
  const check=await call({action:'login',password:$('pass').value,otp:$('otp').value.trim()});
  if(!check.ok)throw Error();token=true;$('panel').hidden=$('exit').hidden=false;$('login').hidden=true;await refresh()
 }catch{$('error').textContent='Access denied. Verify your details and connection.'}
 finally{$('auth').reset()}
};
$('prev').onclick=()=>{page--;refresh()};$('next').onclick=()=>{page++;refresh()};
let delay;$('search').oninput=()=>{clearTimeout(delay);delay=setTimeout(()=>{page=0;refresh()},260)};
setInterval(refresh,8000);
call({action:'mode'}).then(v=>$('mode').textContent=v.local?'LOCAL ROOM':'ONLINE ROOM').catch(()=>$('error').textContent='Reopen the private console launcher.');

const picked=new Set();
let boardState=null;
const utc=stamp=>new Date(stamp*1000).toISOString().slice(0,16).replace('T',' ')+' UTC';
const audiences={selected:'Private invitation',train:'All passengers',website:'Public · Game + website API'};
function timestamp(){
 return Date.parse($('when').value+'Z')/1000-3600*Number($('zone').value)
}
function preview(){
 const t=timestamp();
 $('zone-preview').textContent=Number.isFinite(t)?utc(t):'Choose the start time';
 const sel=$('scope').value==='selected';
 $('selection').replaceChildren();
 $('privacy').textContent=sel?'IN GAME ONLY':$('scope').value==='website'?'PUBLIC / EXPORTED':'GAME ONLY / NO EXPORT';
 if(sel)for(const n of picked)$('selection').append(button(n+'  ×',e=>{e.preventDefault();pick(n)}));
 $('help').textContent=sel?picked.size+' / 24 invited. Use Invite in the passenger list below.':'No names or chat messages are exported.'
}
function board(s){
 boardState=s;
 if(!$('location').options.length)for(const name of s.rooms)$('location').add(new Option(name,name));
 $('feed').textContent='ANNOUNCEMENTS    /    '+(s.feed?'EXPORT ACTIVE':'EXPORT OFFLINE');
 $('calendar').replaceChildren();
 if(!s.meetings.length)$('calendar').append(item('p','No upcoming meetings.'));
 for(const m of s.meetings){
  const row=item('div','','action'),desc=item('div','');
  desc.append(item('b',m.title+'   /   '+m.room),item('small',utc(m.starts)+'   ·   '+audiences[m.scope]));
  if(m.scope==='selected')desc.append(item('p',m.invited.join(', ')));
  row.append(desc,button('Cancel meeting',()=>review({action:'cancel',id:m.id,confirm:m.id},'Cancel meeting?',m.title+' · '+utc(m.starts)+' · This will notify the original audience.')));
  $('calendar').append(row)
 }
}
function pick(name){
 if(picked.has(name))picked.delete(name);
 else if(picked.size<24)picked.add(name);else return say('Maximum 24 invitees');
 preview();draw(boardState)
}
function closeComposer(){
 $('composer').hidden=true;$('composer').reset();picked.clear();$('selection').replaceChildren();$('new').textContent='+ Schedule meeting';boardState=null
}
$('new').onclick=()=>{
 if($('composer').hidden){$('composer').hidden=false;$('new').textContent='Discard draft';preview();draw(boardState);$('subject').focus()}
 else{const s=boardState;closeComposer();draw(s)}
};
$('when').oninput=$('zone').onchange=preview;
$('scope').onchange=()=>{picked.clear();preview();draw(boardState)};
function review(req,name,hint){
 if(requesting)return say('Please try again in a moment.');
 pending=req;
 const pub=req.scope==='website';
 $('answer').hidden=!pub;$('answer').required=pub;$('answer').value='';
 $('intent').textContent=name;
 $('hint').textContent=hint+(pub?' This title, time and location can be published outside the game. Type website to confirm.':'');
 $('verify').showModal()
}
$('composer').onsubmit=e=>{
 e.preventDefault();
 const scope=$('scope').value,t=timestamp(),title=$('subject').value.trim(),room=$('location').value;
 if(!Number.isFinite(t)||t<Date.now()/1000+20||t>Date.now()/1000+366*86400)return say('Choose a future time within one year.');
 if(scope==='selected'&&!picked.size)return say('Select passengers below before sending.');
 const invited=scope==='selected'?[...picked]:[];
 review({action:'schedule',title,room,starts:t,scope,invited,confirm:scope},audiences[scope],title+' · '+room+' · '+utc(t)+' · '+(invited.join(', ')||'Everyone aboard'))
};
