using UnityEngine;
using static UnityEngine.Mathf;
public partial class Genoryn{
 static readonly string[] environments={"Midnight","Daybreak","Cycle"};
 static readonly string[] graphicsNotes={
  "2K surfaces  /  compact reflections",
  "2K surfaces  /  ambient shading",
  "4K surfaces  /  contact shadows  /  2x AA",
  "4K surfaces  /  full clouds  /  4x AA"
 };
 void DisplayControls(){
  GUI.BeginGroup(new Rect(728,97,532,557));
  int tier=storm.Tier,mode=storm.Cycle;
  float ev=storm.Stops;
  bool motion=storm.Motion;
  Words("Graphics",25,17,300,30,true);
  Words("01    /    DISPLAY",329,28,181,13,false,activeMint,true);
  Plate(new(25,74,482,1),stroke);
  Words("Render quality",25,89,270,18,true);
  for(int k=0;k<4;k++)if(DeckButton(new(25+k*122,129,115,42),Weather.Grades[k],tier==k))tier=k;
  Words(graphicsNotes[tier],25,179,487,14,false,mutedText);
  Words("Sky and lighting",25,218,303,18,true);
  for(int k=0;k<3;k++)if(DeckButton(new(25+k*163,256,156,42),environments[k],mode==k))mode=k;
  Words(mode==2?"One day every 24 minutes  /  UTC sync":mode==0?"Night service  /  changing rain":"First light  /  changing rain",25,308,483,14,false,mutedText);
  Plate(new(25,352,482,1),stroke);
  Words("Exposure",25,374,190,18,true);
  if(DeckButton(new(250,367,49,42),"−"))ev=Max(-1.5f,ev-.25f);
  Words(ev.ToString("+0.00;-0.00;0.00")+" EV",302,375,151,15,false,signal,true);
  if(DeckButton(new(459,367,49,42),"+"))ev=Min(1.5f,ev+.25f);
  Words("Camera motion blur",25,433,280,18,true);
  if(tier>=2){
   if(DeckButton(new(354,426,153,41),motion?"On":"Off",motion))motion=!motion;
  }else Words("High or Ultra",355,432,152,14,false,mutedText,true);
  Words(storm.LoadingMaps?"Streaming surfaces...":"Saved on this device",25,499,265,14,false,mutedText);
  if(DeckButton(new(354,490,153,43),"Reset")){tier=2;mode=0;ev=0;motion=true;}
  GUI.EndGroup();
  if(tier!=storm.Tier||mode!=storm.Cycle||motion!=storm.Motion||ev!=storm.Stops)storm.RequestLook(tier,mode,ev,motion);
 }
}
