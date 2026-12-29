using System;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Genoryn {
 // Each row carries a UTC timestamp, room, title and visibility. No recipient list.
 string[] agenda=Array.Empty<string>();
 int agendaPage;
 bool agendaOpen;
 Font agendaFont;
 void ReceiveAgenda(Envelope e){
  if(self==0 || e.names==null || e.names.Length%4!=0 || e.names.Length>96)return;
  agenda=e.names;
  agendaPage=0;
  if(!string.IsNullOrEmpty(e.detail)){
   chat.Add(new Message{who=-1,host=true,author="MEETING",line=e.detail,time=Time.unscaledTime});
   if(chat.Count>32)chat.RemoveAt(0);
  }
 }
 void Calendar(){
  const float x=749;
  Words("Meetings",x,115,306,28,true);
  if(DeckButton(new(x+337,118,152,37),"Back to voice"))agendaOpen=false;
  Words("YOUR LOCAL TIME    /    "+TimeZoneInfo.Local.Id,x,159,486,13,false,mutedText);
  int count=agenda.Length/4;
  if(count==0){
   Words("No upcoming meetings",x,373,489,19,true,signal,true);
   return;
  }
  if(!agendaFont)agendaFont=Font.CreateDynamicFontFromOSFont(new string[]{"Segoe UI","Noto Sans Georgian","Sylfaen","Arial"},17);
  var style=new GUIStyle(GUI.skin.label){font=agendaFont,fontSize=17,richText=false,wordWrap=true,clipping=TextClipping.Clip};
  style.normal.textColor=signal;
  int pages=(count+2)/3;
  agendaPage=Clamp(agendaPage,0,pages-1);
  for(int j=0;j<3;j++){
   int i=(agendaPage*3+j)*4;
   if(i>=agenda.Length)break;
   float y=208+126*j;
   if(!long.TryParse(agenda[i],out long stamp)||stamp<0||stamp>253402300799L)continue;
   var t=DateTimeOffset.FromUnixTimeSeconds(stamp).ToLocalTime();
   Plate(new(x,y,489,1),stroke);
   Words(t.ToString("dd MMM yyyy   HH:mm", System.Globalization.CultureInfo.InvariantCulture),x,y+7,258,16,true);
   Words(agenda[i+3],x+304,y+8,185,13,false,mutedText);
   GUI.Label(new Rect(x-2,y+36,492,51),agenda[i+2],style);
   Words(agenda[i+1],x,y+88,486,14,false,mutedText);
  }
  if(pages>1){
   if(DeckButton(new(x,606,108,32),"Previous"))agendaPage=Max(0,agendaPage-1);
   Words((agendaPage+1)+" / "+pages,x+140,608,202,14,false,signal,true);
   if(DeckButton(new(x+381,606,108,32),"Next"))agendaPage=Min(pages-1,agendaPage+1);
  }
 }
}
