using UnityEngine;
using System.Collections;
using System.IO;
using static UnityEngine.Mathf;

public partial class Genoryn {
 // Isolated screenshots and motion measurements. Never joins the public room.
 IEnumerator SalonReview(){
  Directory.CreateDirectory(reviewDir);
  storm.flashAt=Time.time+600;storm.reviewRain=1.05f;storm.sheltered=true;
  void At(float t){city.phase=t;city.Animate();storm.servicePhase=t;storm.train=city.velocity;}
  At(210);
  for(int i=0;i<20;i++)yield return null;
  yield return Walktest();
  Shader.SetGlobalFloat("_Resolve",0);
  At(240);
  var samples=new float[1024];
  eye.transform.position=District.Speaker(0)-Vector3.up*1.6f;
  float peakRadio=0,full=0,quiet=0;
  for(int j=0;j<140;j++){
   storm.talking=j>=79;
   yield return null;
   peakRadio=Max(peakRadio,storm.MonitorLevel(samples,out float w));
   if(j==78)full=w;if(j==139)quiet=w;
  }
  Debug.Log("Cabin monitor PCM peak "+peakRadio+" normal "+full+" ducked "+quiet);
  storm.talking=false;
  Debug.Log("Monitor gain check "+Weather.SpeakerGain(District.Speaker(0)-Vector3.up*1.6f,0)+" / "+Weather.SpeakerGain(District.Speaker(0)-Vector3.up*1.6f+Vector3.forward*6,0)+" / "+Weather.SpeakerGain(District.Speaker(0)+Vector3.up*3,0));
  yield return View("Aft",new(.014f,1.73f,-36.91f),new(0,1.08f,-41.71f),79);
  yield return View("Table",new(3.46f,2.31f,-38.81f),new(-.5f,.98f,-42.2f),77);
  yield return View("Salon",new(-.18f,1.57f,-46.88f),new(.45f,1.43f,-41),74);
  yield return View("Steps",new(0,2.679f,-2.54f),new(1.6f,4.94f,4.65f),68);
  yield return View("Stairhead",new(.05f,5.97f,5.68f),new(-.58f,2.14f,-2.31f),76);
  foreach(var r in District.Suites.all){
   var c=r.Table;
   yield return View(r.title.Replace(" ",""),new(4.81f*r.side,5.96f,r.z-2.82f),c+new Vector3(.04f*r.side,1.34f,.43f),73);
  }
  float drop=0,lowPoint=0;
  for(int j=0;j<1700;j++){
   float t=30+j*.21f;
   float slope=District.TrackPoint(District.Travel(t+.5f)).y-District.TrackPoint(District.Travel(t)).y;
   if(slope<drop){drop=slope;lowPoint=t;}
  }
  Debug.Log("Aft glass descent test at "+lowPoint+" height delta "+drop);
  At(lowPoint);
  yield return View("RearDescent",new(.1f,1.603f,-51.01f),new(0,.33f,-59.93f),77);
  yield return View("Descent",new(1.42f,1.69f,-44.65f),new(0,.371f,-56),77);
  At(183);
  yield return View("AftGlass",new(-3.86f,1.63f,-42.61f),new(-.64f,1.51f,-50),74);
  At(111);
  var actors=new Rider[10];
  for(int j=0;j<actors.Length;j++){
   int n=172+j;
   actors[j]=new Rider(false,j);
   actors[j].transform.SetPositionAndRotation(District.Chair(n),Quaternion.Euler(0,District.Facing(n),0));
  }
  for(int i=0;i<53;i++){for(int j=0;j<actors.Length;j++)actors[j].Animate(0,172+j,0,j==4?.88f:0);yield return null;}
  yield return View("Gathering",new(.24f,1.91f,-36.96f),new(-.11f,1.07f,-41.94f),80);
  yield return View("Discussion",new(.063f,1.34f,-39.28f),new(.38f,1.09f,-44.16f),67);
  yield return View("Seated",new(4.39f,1.23f,-40.01f),new(2.39f,.96f,-41.7f),59);
  for(int j=0;j<actors.Length;j++){actors[j].Dispose();Destroy(actors[j].transform.gameObject);}
  var traveller=new Rider(false,3);
  var companion=new Rider(true,2);
  companion.transform.SetPositionAndRotation(new Vector3(1.06f,0,-24.39f),Quaternion.Euler(0,206,0));
  traveller.transform.SetPositionAndRotation(new Vector3(-.41f,0,-24.3f),Quaternion.Euler(0,163,0));
  eye.transform.position=new Vector3(.36f,1.19f,-27.68f);
  for(int i=0;i<35;i++){traveller.Animate(0,0,0);companion.Animate(0,0,0);yield return null;}
  yield return View("Wayfarers",new(.36f,1.19f,-27.68f),new(.24f,.976f,-24.31f),42);
  companion.Dispose();Destroy(companion.transform.gameObject);
  traveller.transform.rotation=Quaternion.Euler(0,175,0);
  float peak=0,stepHeight=0;var before=traveller.Wrist(0);float elapsed=0;
  Vector3 start=traveller.transform.position;
  Time.captureFramerate=60;
  for(int i=0;i<161;i++){
   float dt=Min(Time.deltaTime,.04f);
   elapsed+=dt;
   traveller.transform.position=start+traveller.transform.forward*(elapsed*1.85f);
   traveller.Animate(1.85f,0,0);
   if(i>4)peak=Max(peak,Vector3.Distance(before,traveller.Wrist(0)));
   before=traveller.Wrist(0);
   stepHeight=Max(stepHeight,traveller.Boot(0).y);
   if(i==51||i==84||i==113||i==141){
    Vector3 p=traveller.transform.position;
    Debug.Log("Rider sample "+(traveller.Wrist(0)-p)+" heel "+(traveller.Boot(0)-p));
    yield return View("Walk"+i,p+new Vector3(i==51?-.68f:2.82f,1.12f,-1.93f),p+Vector3.up*.953f,i==51?55:39);
   }
   yield return null;
  }
  Debug.Log("Rider max frame wrist displacement "+peak+" / ankle height "+stepHeight);
  if(Env("MOTION")=="1")yield return MotionStudy(traveller);
  traveller.Dispose();Destroy(traveller.transform.gameObject);
  Debug.Log("Salon review complete");
  Application.Quit();
 }
 // A reproducible silent take from the player, without recording a network session.
 IEnumerator MotionStudy(Rider a){
  var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
  var pixels=new Texture2D(1280,720,TextureFormat.RGB24,false);
  string dir=Path.Combine(reviewDir,"motion");Directory.CreateDirectory(dir);
  Time.captureFramerate=60;eye.enabled=false;eye.targetTexture=target;
  const int n=175;var point=District.Chair(n);var face=Quaternion.Euler(0,District.Facing(n),0);
  var outer=point+face*new Vector3(.816f,0,-.914f);
  float peak=0,ankle=0;
  Vector3 last=a.Wrist(0);
  for(int j=0;j<600;j++){
   float t=j/60f;
   if(j<270){
    Vector3 p=new(-.75f,0,-34f+t*1.92f);
    a.transform.SetPositionAndRotation(p,Quaternion.identity);a.Animate(1.92f,0,0);
    var travel=Quaternion.Euler(0,104-t*16,0)*Vector3.forward;
    eye.transform.position=p+travel*3.04f+Vector3.up*1.18f;eye.fieldOfView=41;
    eye.transform.LookAt(p+Vector3.up*.96f);
    if(j>30){
     peak=Max(peak,Vector3.Distance(last,a.Wrist(0)));ankle=Max(ankle,a.Boot(0).y);
    }
    last=a.Wrist(0);
   }else{
    float u=Clamp01((t-4.72f)/District.SeatDuration(n)),v=Clamp01((t-8.42f)/District.SeatDuration(n));
    a.transform.SetPositionAndRotation(District.SeatPath(n,outer,u-v),face);
    a.Animate(0,t>=4.72f&&t<8.42f?n:0,0,t>6&&t<8.32f?.92f:0,District.Lowering(n,u-v));
    eye.transform.position=point+face*new Vector3(1.37f,1.51f,1.87f);
    eye.transform.LookAt(point+face*new Vector3(.28f,1.24f,-.19f));eye.fieldOfView=43;
   }
   city.phase=185+t;city.Animate();
   eye.Render();RenderTexture.active=target;pixels.ReadPixels(new Rect(0,0,1280,720),0,0);pixels.Apply();RenderTexture.active=null;
   File.WriteAllBytes(Path.Combine(dir,j.ToString("0000")+".jpg"),pixels.EncodeToJPG(95));
   yield return null;
  }
  Debug.Log("60Hz continuous walk peak wrist delta "+peak+" max ankle height "+ankle);
  eye.targetTexture=null;eye.enabled=true;RenderTexture.ReleaseTemporary(target);Destroy(pixels);
 }
}
