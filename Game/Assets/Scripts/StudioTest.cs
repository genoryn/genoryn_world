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
   storm.ApplyLook(k,1,0,true,false);
   yield return View("Grade"+k,new(1.05f,1.72f,-22.4f),new(0,1.41f,-15),65);
   Debug.Log("STUDIO tier "+k+" tex "+Shader.GetGlobalTexture("_Steel").width+" AA "+QualitySettings.antiAliasing);
  }
  foreach(int rain in new[]{0,1,2}){
   storm.ApplyLook(3,rain,0,true,false);
   yield return View("World"+rain,new(24.79f,6.09f,-12.67f),new(330,3,0),56);
   yield return View("Terrace"+rain,new(10.02f,5.99f,-18.16f),new(15.56f,5.97f,-22.92f),66);
   yield return View("Room"+rain,new(4.28f,6.07f,8.07f),new(5.78f,5.55f,11.33f),69);
   yield return View("Pane"+rain,new(6.79f,1.58f,-10f),new(34,1,-10),55);
  }
  storm.ApplyLook(3,1,0,true,false);
  yield return View("Canopy",new(13.43f,5.82f,-19.53f),new(11.82f,5.44f,-23.32f),60);
  yield return View("Service",new(12.33f,5.74f,-22.25f),new(11.73f,5.16f,-23.32f),54);
  yield return View("Colonnade",new(9.03f,5.63f,-20.83f),new(16.7f,5.51f,-20.36f),63);
  yield return View("Meridian",new(20.2f,5.95f,-21.2f),new(240,2,22),66);
  yield return View("Tea",new(12.53f,5.54f,-22.73f),new(11.69f,5.21f,-23.39f),52);
  yield return View("Passage",new(11.27f,5.98f,-23.4f),new(25.4f,5.1f,-12.7f),64);
  yield return View("Halo",new(22.5f,5.96f,-24.1f),new(258,23,-20.4f),48);
  yield return View("Devices",new(4.85f,1.57f,-16.63f),new(6.24f,1.48f,-15.91f),60);
  yield return View("Compass",new(-1.18f,6.08f,39.62f),new(.11f,5.25f,43.1f),68);
  for(int k=0;k<8;k++)storm.PrintStep(k,new Vector3(14.8f+k*.51f,4.4f,-15),Vector3.right);
  yield return View("Soles",new(14.4f,5.87f,-15.04f),new(16.12f,4.4f,-15),58);
  foreach(int grade in new[]{0,2,1,3}){
   storm.RequestLook(grade,2,.25f,false);
   yield return null;yield return null;
   int wait=0;
   while(storm.LoadingMaps&&wait++<500)yield return null;
   int res=Shader.GetGlobalTexture("_Steel").width;
   if(storm.LoadingMaps||storm.GlassRain!=2||Shader.GetGlobalFloat("_WetGlass")<1.54f||storm.Tier!=grade||res!=(grade>=2?4096:2048)||storm.Motion||storm.Stops!=.25f)Debug.LogError("FAIL graphics transition "+grade);
   else Debug.Log("STUDIO async "+grade+" res "+res+" frames "+wait);
  }
  if(Env("SOUNDTEST")=="1")yield return AssemblyAudioChecks();
  Debug.Log("STUDIO finished");Application.Quit();
 }
}
