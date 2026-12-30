using System;
using System.Globalization;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Genoryn {
 // Only the four fields approved by the server for this passenger are sent.
 string[] agenda=Array.Empty<string>();
 int agendaPage;
 bool agendaOpen;
 Font agendaFont;
 void ReceiveAgenda(Envelope e){
  if(self==0||e.names==null||e.names.Length%4!=0||e.names.Length>96)return;
  agenda=e.names;
  agendaPage=Clamp(agendaPage,0,Max(0,(agenda.Length-1)/12));
  if(!string.IsNullOrEmpty(e.detail)){
   chat.Add(new Message{who=-1,host=true,author="MEETING",line=e.detail,time=Time.unscaledTime});
   if(chat.Count>32)chat.RemoveAt(0);
  }
 }
 void ScheduleTitle(string line,Rect area){
  if(!agendaFont)agendaFont=Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI","Noto Sans Georgian","Sylfaen","Arial"},19);
  var style=new GUIStyle(GUI.skin.label){font=agendaFont,fontSize=19,fontStyle=FontStyle.Bold,
   alignment=TextAnchor.MiddleLeft,richText=false,wordWrap=true,clipping=TextClipping.Clip,padding=new RectOffset()};
  style.normal.textColor=signal;
  var text=new GUIContent(line);
  while(style.fontSize>12&&style.CalcHeight(text,area.width)>area.height)style.fontSize--;
  GUI.Label(area,text,style);
 }
 void Calendar(){
  const float x=749;
  int count=agenda.Length/4,pages=Max(1,(count+2)/3);
  var now=DateTimeOffset.Now;
  Words("Schedule",x,111,250,29,true);
  Words(count==1?"1 MEETING":count+" MEETINGS",x+331,119,158,13,false,signal,true);
  Words("LOCAL TIME   /   UTC"+now.ToString("zzz")+"     "+now.ToString("ddd, dd MMM yyyy",CultureInfo.InvariantCulture).ToUpperInvariant(),x,153,489,13,false,mutedText);
  if(count==0){
   float cx=x+244;
   Plate(new(cx-31,306,62,56),mutedText);Plate(new(cx-29,308,58,52),card);
   Plate(new(cx-29,320,58,2),mutedText);
   for(int i=-1;i<=1;i++)for(int j=0;j<2;j++)Plate(new(cx-3+i*14,330+j*13,6,6),i==0&&j==0?activeMint:mutedText);
   for(int side=-1;side<=1;side+=2)Plate(new(cx+side*16-2,301,4,12),signal);
   Words(self==0?"Connect to see meetings":"No meetings scheduled",x,385,489,21,true,signal,true);
   Words(self==0?"The schedule is available in the online room.":"Invitations and train announcements appear here.",x,424,489,14,false,mutedText,true);
   return;
  }
  if(Event.current.type==EventType.ScrollWheel&&new Rect(728,97,532,557).Contains(Event.current.mousePosition)){
   agendaPage+=Math.Sign(Event.current.delta.y);Event.current.Use();
  }
  if(Event.current.type==EventType.KeyDown&&(Event.current.keyCode==KeyCode.RightArrow||Event.current.keyCode==KeyCode.LeftArrow)){
   agendaPage+=Event.current.keyCode==KeyCode.RightArrow?1:-1;Event.current.Use();
  }
  agendaPage=Clamp(agendaPage,0,pages-1);
  for(int j=0;j<3;j++){
   int i=(agendaPage*3+j)*4;
   if(i>=agenda.Length)break;
   if(!long.TryParse(agenda[i],out long stamp)||stamp<0||stamp>253402300799L)continue;
   var time=DateTimeOffset.FromUnixTimeSeconds(stamp).ToLocalTime();
   var span=time-now;bool live=span.TotalSeconds<=0;
   bool urgent=span.TotalMinutes<60;
   string day=time.Date==now.Date?"TODAY":time.Date==now.Date.AddDays(1)?"TOMORROW":time.ToString("ddd",CultureInfo.InvariantCulture).ToUpperInvariant();
   string when=live?"STARTED":span.TotalSeconds<60?"IN <1 MIN":span.TotalMinutes<60?"IN "+CeilToInt((float)span.TotalMinutes)+" MIN":span.TotalHours<24?"IN "+span.Hours+"H "+span.Minutes+"M":time.ToString("yyyy");
   string roomName=agenda[i+1],area=roomName=="Assembly Hall"?"01":roomName=="Sky Terrace"?"TERRACE":"02";
   string access=agenda[i+3]=="INVITATION"?"INVITED":agenda[i+3]=="PUBLIC"?"PUBLIC":"ALL ABOARD";
   float y=193+j*132;
   Color accent=urgent?activeMint:signal;
   Plate(new(x,y,489,121),new Color(.103f,.103f,.107f));
   Plate(new(x,y,2,121),urgent?activeMint:stroke);
   Plate(new(x+111,y+14,1,93),stroke);
   Words(day,x+3,y+8,106,12,false,accent,true);
   Words(time.ToString("HH:mm",CultureInfo.InvariantCulture),x+3,y+30,106,27,true,signal,true);
   Words(time.ToString("dd MMM",CultureInfo.InvariantCulture).ToUpperInvariant(),x+3,y+76,106,13,false,mutedText,true);
   Words(when,x+129,y+6,197,12,false,accent);
   Words(access,x+351,y+6,126,12,false,mutedText,true);
   ScheduleTitle(agenda[i+2],new Rect(x+129,y+30,346,53));
   Words(area=="TERRACE"?"Sky Terrace    /    Outside":roomName+"    /    Deck "+area,x+129,y+85,350,14,false,mutedText);
  }
  if(pages>1){
   if(agendaPage>0&&DeckButton(new(x,596,105,40),"Previous"))agendaPage--;
   Words("PAGE "+(agendaPage+1)+" / "+pages,x+108,602,273,13,false,mutedText,true);
   if(agendaPage+1<pages&&DeckButton(new(x+384,596,105,40),"Next"))agendaPage++;
  }else Words("Updated by the host   /   Times shown on this device",x,602,489,13,false,mutedText,true);
 }
}
