using UnityEngine;
using System;
public partial class Genoryn {
 bool OnAir=>keeper&&chair==101;
 string removal,moderationStatus="",decision,subject;
 int targetId,blockedPage,blockCount;
 bool showBlocks;
 string[] blockedNames=Array.Empty<string>();
 void LoadBlocks(int page)=>room.Send(new Envelope("blocked"){id=page});
 void Confirm(string action,string name,int id){
  decision=action;targetId=id;subject=name;moderationStatus="";
 }
 bool Moderation(float x){
  float a=x+34;
  if(DeckButton(new(a+300,272,190,43),showBlocks?"Back to people":"Blocked players")){
   decision=null;showBlocks=!showBlocks;moderationStatus="";
   if(showBlocks)LoadBlocks(0);
  }
  Label(moderationStatus,new(a,249,480,20),13,false,false,green);
  if(decision!=null){
   Label(decision.ToUpperInvariant()+"    /    "+subject,new(a,340,483,40),20,true);
   string prompt=decision=="kick"?"They may rejoin with a new sign-in.":decision=="unblock"?"Allow this player to rejoin?":subject.StartsWith("LAN Guest")?"Block anonymous joins from this network address\nfor the rest of this session?":"Prevent this account from joining until unblocked?";
   Label(prompt,new(a,398,495,80),16);
   if(DeckButton(new(a,502,209,44),"Confirm")){
    room.Send(new Envelope(decision){id=targetId,alias=subject});decision=null;
   }
   if(DeckButton(new(a+224,502,169,44),"Cancel"))decision=null;
   return true;
  }
  if(!showBlocks)return false;
  if(blockCount==0)Label("No blocked players",new(a,336,411,31),16);
  for(int j=0;j<blockedNames.Length;j++){
   float y=324+24*j;
   Label(blockedNames[j],new(a,y,310,28),15);
   if(DeckButton(new(a+316,y,141,23),"Unblock"))Confirm("unblock",blockedNames[j],0);
  }
  if(blockedPage>0&&DeckButton(new(a,617,141,30),"Previous"))LoadBlocks(blockedPage-1);
  if((blockedPage+1)*12<blockCount&&DeckButton(new(a+316,617,141,30),"Next"))LoadBlocks(blockedPage+1);
  return true;
 }
}
