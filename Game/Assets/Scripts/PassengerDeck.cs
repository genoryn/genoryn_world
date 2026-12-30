using System;
using UnityEngine;
using static UnityEngine.Mathf;
public partial class Genoryn{
 Texture2D coachPhoto,shade;
 Texture2D Shade(){
  if(shade)return shade;
  shade=new Texture2D(256,1,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
  for(int i=0;i<256;i++)shade.SetPixel(i,0,new(.019f,.019f,.019f,.97f*Pow(1-i/255f,1.84f)));
  shade.Apply(false,true);return shade;
 }
 float deckOpened;
 bool displayOpen;
 static readonly Color activeMint=new(.53f,.747f,.644f);
 static readonly Color ink=new(.023f,.023f,.023f),card=new(.065f,.065f,.065f),stroke=new(.219f,.219f,.219f),mutedText=new(.73f,.73f,.73f),signal=new(.986f,.986f,.986f);
 readonly System.Collections.Generic.Dictionary<int,GUIStyle> captions=new();
 GUIStyle Caption(int size,bool strong,TextAnchor align,bool flush){
  int key=size*64+(strong?32:0)+(flush?16:0)+(int)align;
  if(captions.TryGetValue(key,out var style))return style;
  style=new GUIStyle(GUI.skin.label){font=strong?title:mono,fontSize=size,richText=false,alignment=align,clipping=TextClipping.Clip};
  if(flush)style.padding=new RectOffset();
  captions.Add(key,style);return style;
 }
 void Words(string s,float x,float y,float w,int size=15,bool strong=false,Color? tint=null,bool center=false){
  var style=Caption(size,strong,center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft,true);
  style.normal.textColor=tint??Color.white;GUI.Label(new Rect(x,y,w,size+12),s,style);
 }
 bool DeckButton(Rect r,string text,bool main=false){
  bool hot=r.Contains(Event.current.mousePosition);
  Plate(r,main?signal:hot?signal:stroke);
  Plate(new(r.x+1,r.y+1,r.width-2,r.height-2),main?(hot?Color.white:signal):hot?new(.23f,.23f,.23f):new(.102f,.102f,.102f));
  Words(text,r.x,r.y+r.height/2-14,r.width,16,true,main?ink:Color.white,true);
  return GUI.Button(r,GUIContent.none,GUIStyle.none);
 }
 void PassengerDeck(float w,float h,string status){
  Plate(new(0,0,w,h),new(.008f,.008f,.008f,.73f));
  float enter=SmoothStep(0,1,Clamp01((Time.unscaledTime-deckOpened)*6));
  GUI.BeginGroup(new(w/2-646,h/2-371+(1-enter)*10,1292,742));
  Plate(new(0,0,1292,742),stroke);Plate(new(1,1,1290,740),ink);
  Plate(new(0,0,190,3),signal);
  GUI.DrawTexture(new Rect(31,18,37,37),brand);
  Words("Genoryn",79,16,150,31,true);
  Words("World",215,16,118,31,true,mutedText);
  Words("MERIDIAN    /    v"+Application.version,342,26,365,13,false,mutedText);
  Words((self==0?"OFFLINE":(guests.Count+1)+" ONLINE")+"    /    "+status,952,25,311,14,false,signal,true);
  Plate(new(32,75,1228,1),stroke);
  if(self!=0)Plate(new(969,34,6,6),activeMint);
  GUI.BeginGroup(new(32,97,675,247));
  if(coachPhoto)GUI.DrawTexture(new(0,0,675,247),coachPhoto,ScaleMode.ScaleAndCrop);
  GUI.DrawTexture(new(0,0,675,247),Shade());
  Words("MERIDIAN  /  "+(Physical.y>=4.3f?"DECK  02":"DECK  01"),24,16,300,13,false,signal);
  Words(city.phase<270?"Gravity Run":city.Docked?"At the terrace":"Sky Terrace",23,48,365,36,true);
  Words((city.phase>=160&&city.phase<192?"Boarding ends  ":city.phase>=192&&city.phase<253?"Ride ends  ":city.Stopped?"Departure  ":"Arrival    ")+Countdown(),25,97,334,17);
  Words(city.Speed.ToString("0.0")+" km/h",24,188,250,26,true);
  GUI.EndGroup();
  Plate(new(32,358,675,121),card);
  var snap=city.current;
  Words("BLOCK   "+snap.height,51,367,250,14,false,signal);
  Words("SHARES   /   "+snap.history.Length+" BLOCKS",431,367,253,13,false,mutedText);
  int peak=1;foreach(var b in snap.history)peak=Max(peak,b.units);
  int cnt=Min(96,snap.history.Length);float bar=256f/Max(1,cnt);
  for(int j=0;j<cnt;j++){
   float value=Max(3,48f*snap.history[cnt-j-1].units/peak);
   Plate(new(432+j*bar,457-value,bar*.69f,value),j>=cnt-6&&snap.live?activeMint:Color.Lerp(new(.274f,.274f,.274f),signal,(j+1f)/cnt));
  }
  void Readout(float x,string k,string v,float width){
   Words(v,x,399,width,21,true);Words(k,x,432,width,12,false,mutedText);
  }
  Readout(51,"HASHRATE",city.Hashrate,148);
  Readout(209,"MINERS",snap.towers.Length.ToString(),92);
  Readout(312,"SHARES",snap.total.ToString(),114);
  void Key(float x,int row,string key,string action){
   float y=507+row*40;
   Plate(new(x,y,65,28),stroke);Plate(new(x+1,y+1,63,26),card);
   Words(key,x,y+1,65,13,false,signal,true);Words(action,x+75,y,148,15,true);
  }
  Key(32,0,"WASD","Walk");Key(32,1,"MOUSE","Look around");Key(32,2,"E","Use or sit");Key(32,3,"R","Platform route");
  Key(253,0,"F",OnAir?"All decks":"Hold to talk");Key(253,1,"Y","World chat");Key(253,2,"M",storm.muted?"Enable music":"Mute music");Key(253,3,"1 2 3","Gestures");
  if(OnAir&&assemblyControl)Key(485,0,"G","Hall · All rise");else if(AtLaptop)Key(485,0,"SHIFT E","Laptop website");else Key(485,0,"SHIFT","Walk faster");Key(485,1,"SPACE","Schedule");Key(485,2,"TAB","Voice & crew");Key(485,3,"ESC","Back");
  Plate(new(728,97,532,557),card);
  if(soundOpen)SoundPanel();else if(displayOpen)DisplayControls();else if(agendaOpen)Calendar();else VoiceDeck();
  Plate(new(32,670,1228,1),stroke);
  if(DeckButton(new(32,682,204,45),displayOpen?"Back to deck":"Graphics   /   "+Weather.Grades[storm.Tier],displayOpen)){CloseSound();PauseMic();btnTalk=false;displayOpen=!displayOpen;}
  if(DeckButton(new(250,682,222,45),soundOpen?"Back to deck":"Audio devices",soundOpen)){
   PauseMic();displayOpen=false;agendaOpen=false;
   if(soundOpen)CloseSound();else{soundOpen=true;RefreshSound();}
  }
  if(DeckButton(new(490,682,217,45),agendaOpen?"Voice & passengers":"Schedule   /   "+agenda.Length/4)){CloseSound();PauseMic();btnTalk=false;displayOpen=false;agendaOpen=!agendaOpen;}
  if(DeckButton(new(748,682,199,45),"Leave world"))Application.Quit();
  if(DeckButton(new(961,682,299,45),"Resume     /     Space",true)){CloseSound();PauseMic();menu=false;Lock(true);}
  GUI.EndGroup();
 }
 void VoiceDeck(){
  const float x=749;
  Words(OnAir?"Public address":HallQuestion?"Assembly question":"Nearby voice",x,115,400,28,true);
  Words(storm.muted?"RADIO OFF":"RADIO ON",x+360,124,136,13,false,mutedText,true);
  Words(self==0?"Offline":(keeper?"Zarazi Sokani    /    HOST":alias+"   /   #"+self),x,158,477,15,false,signal);
  Words(OnAir?"Hold F in the world to speak to the entire train.":HallQuestion?"Zarazi and people nearby can hear your question.":District.Meeting(Physical)!=null?"Voice stays inside this room.":"Full volume to 4 m. Fades to silence at 12 m.",x,198,496,15,true,mutedText);
  int percent=RoundToInt(Visitor.ListeningLevel*100);
  Words("Voice volume",x,225,200,14,true,mutedText);
  if(DeckButton(new(x+296,222,44,28),"-"))SetVoiceLevel(percent-25);
  Words(percent+"%",x+340,222,105,15,true,signal,true);
  if(DeckButton(new(x+445,222,44,28),"+"))SetVoiceLevel(percent+25);
  Rect hold=new(x,272,keeper?285:489,43);
  if(Event.current.type==EventType.MouseDown&&Event.current.button==0&&hold.Contains(Event.current.mousePosition)&&self!=0)btnTalk=true;
  if(Event.current.rawType==EventType.MouseUp||!hold.Contains(Event.current.mousePosition))btnTalk=false;
  Plate(hold,recording?activeMint:new(.176f,.176f,.176f));
  Words(self==0?"Voice offline":!micAvailable?"Select microphone":recording?(OnAir?"Live on all decks":"Speaking"):Time.time<deviceFail?"Microphone unavailable":OnAir?"Hold to address all":"Hold to speak",x,279,hold.width,16,true,recording?ink:signal,true);
  if(keeper&&Moderation(x-34))return;
  Words("PASSENGERS    /    "+guests.Count,x,336,336,13,false,mutedText);
  if(guests.Count==0){
   for(int i=0;i<53;i++){
    float r=2+Pow(Sin(.29f*i+Time.unscaledTime*.51f),2)*Sin(PI*i/52)*19;
    Plate(new(x+87+i*6,448-r,2,2*r),new(.47f,.47f,.47f,.84f));
   }
   Words(self==0?"Start a session to join other passengers.":"Waiting for other passengers",x,483,489,18,true,Color.white,true);
   Words("Y   /   WORLD CHAT",x,525,489,13,false,mutedText,true);
   return;
  }
  const int size=6;int pages=Max(1,(guests.Count+size-1)/size);
  voicePage=Clamp(voicePage,0,pages-1);
  if(pages>1){
   if(DeckButton(new(x,606,108,32),"Previous"))voicePage=Max(0,voicePage-1);
   Words((voicePage+1)+" / "+pages,x+140,608,202,14,false,silver,true);
   if(DeckButton(new(x+381,606,108,32),"Next"))voicePage=Min(pages-1,voicePage+1);
  }
  int row=0,skip=voicePage*size;
  foreach(var g in guests.Values){
   if(skip-->0)continue;if(row==size)break;
   float b=369+row++*38;
   Words(g.alias,x,b,keeper?216:356,14,true,g.keeper?signal:Color.white);
   if(keeper&&!g.keeper){
    if(DeckButton(new(x+313,b,75,30),"Kick"))Confirm("kick",g.alias,g.id);
    if(DeckButton(new(x+394,b,95,30),"Block"))Confirm("block",g.alias,g.id);
   }
   if(DeckButton(new(x+(keeper?218:396),b,89,30),g.muted?"Unmute":"Mute")){
    g.muted=!g.muted;if(g.muted){g.Stop();ForgetMessages(g.id);}
    room.Send(new Envelope("mute"){id=g.id,muted=g.muted});
   }
  }
 }
}
