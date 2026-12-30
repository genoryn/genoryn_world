using System.Collections;
using UnityEngine;
using System.IO;
public partial class Genoryn{
 IEnumerator StudioTest(){
  city.phase=540;city.Animate();
  storm.CheckFootfalls();
  Directory.CreateDirectory(reviewDir);
  storm.muted=true;storm.flashAt=Time.time+999;storm.reviewRain=1.03f;
  for(int k=0;k<4;k++){
   storm.ApplyLook(k,0,0,true,false);
   yield return View("Grade"+k,new(1.05f,1.72f,-22.4f),new(0,1.41f,-15),65);
   Debug.Log("STUDIO tier "+k+" tex "+Shader.GetGlobalTexture("_Steel").width+" AA "+QualitySettings.antiAliasing);
  }
  storm.FixedHour=true;
  foreach(var hr in new float[]{1,6.84f,12,17.18f}){
   storm.CheckHour=hr;
   yield return View("World"+(int)hr,new(24.79f,6.09f,-12.67f),new(330,3,0),56);
   yield return View("Terrace"+(int)hr,new(10.02f,5.99f,-18.16f),new(15.56f,5.97f,-22.92f),66);
   yield return View("Room"+(int)hr,new(4.28f,6.07f,8.07f),new(5.78f,5.55f,11.33f),69);
  }
  storm.CheckHour=6.84f;
  for(int k=0;k<8;k++)storm.PrintStep(k,new Vector3(14.8f+k*.51f,4.4f,-15),Vector3.right);
  yield return View("Soles",new(14.4f,5.87f,-15.04f),new(16.12f,4.4f,-15),58);
  foreach(int grade in new[]{0,2,1,3}){
   storm.RequestLook(grade,2,.25f,false);
   yield return null;yield return null;
   int wait=0;
   while(storm.LoadingMaps&&wait++<500)yield return null;
   int res=Shader.GetGlobalTexture("_Steel").width;
   if(storm.LoadingMaps||storm.Tier!=grade||res!=(grade>=2?4096:2048)||storm.Motion||storm.Stops!=.25f)Debug.LogError("FAIL graphics transition "+grade);
   else Debug.Log("STUDIO async "+grade+" res "+res+" frames "+wait);
  }
  Debug.Log("STUDIO finished");Application.Quit();
 }
}
