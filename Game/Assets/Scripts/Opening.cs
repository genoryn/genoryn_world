using System.Collections;
using UnityEngine;

// The player uses its own first frame and the same mark as the Windows shell.
public partial class Genoryn {
 Texture2D brand;
 bool ready,intro;
 float opened,unveil=-1;
 IEnumerator Opening(){
  brand=Resources.Load<Texture2D>("GenorynMark");
  if(review||Env("PERF")!=""||Env("WALKTEST")!=""||Env("TRANSITTEST")!="")yield break;
  intro=true;
  opened=Time.realtimeSinceStartup;
  if(!Application.isEditor){
   var display=Display.main;
   int x=display.systemWidth,y=display.systemHeight;
   if(x>0&&y>0&&(Screen.fullScreenMode!=FullScreenMode.FullScreenWindow||Screen.width!=x||Screen.height!=y))
    Screen.SetResolution(x,y,FullScreenMode.FullScreenWindow);
  }
  // Render the mark before world generation, even if generation blocks the main thread.
  yield return null;
  yield return new WaitForEndOfFrame();
  if(Env("PROOF")!="")yield return Proof("Opening.png");
 }
 IEnumerator RevealTrain(){
  yield return null;
  Debug.Log("Genoryn display | "+Screen.fullScreenMode+" | "+Screen.width+"x"+Screen.height+" | monitor "+Display.main.systemWidth+"x"+Display.main.systemHeight);
  while(Time.realtimeSinceStartup-opened<1.35f)yield return null;
  unveil=Time.realtimeSinceStartup;
  while(Time.realtimeSinceStartup-unveil<.48f)yield return null;
  intro=false;
  if(Env("PROOF")!=""){
   yield return new WaitForSecondsRealtime(.45f);
   yield return Proof("FullScreen.png");
  }
 }
 void OpeningFrame(){
  float t=Time.realtimeSinceStartup;
  float a=unveil<0?1:1-Mathf.SmoothStep(0,1,(t-unveil)/.48f);
  var saved=GUI.matrix;var tint=GUI.color;
  float scale=Mathf.Min(Screen.width/1440f,Screen.height/810f);
  GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
  float w=Screen.width/scale,h=Screen.height/scale,x=w/2,y=h/2;
  Plate(new Rect(0,0,w,h),new Color(0,0,0,a));
  GUI.color=new Color(1,1,1,a);
  GUI.DrawTexture(new Rect(x-67,y-121,134,134),brand,ScaleMode.ScaleToFit);
  Words("Genoryn World",x-300,y+32,600,47,true,Color.white,true);
  Words("M E R I D I A N     /     0 1",x-280,y+105,560,13,false,new Color(.72f,.74f,.74f),true);
  float u=Mathf.PingPong((t-opened)*.81f,1);
  Plate(new Rect(x-93,y+156,186,2),new Color(.15f,.16f,.16f,a));
  Plate(new Rect(x-93+Mathf.SmoothStep(0,1,u)*144,y+156,42,2),new Color(.61f,.85f,.73f,a));
  GUI.color=tint;GUI.matrix=saved;
 }
}
