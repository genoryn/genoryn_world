using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class Genoryn{
 // Run the production camera through a crowded hall and exposed stop. Render explicitly
 // so a minimized Windows swapchain cannot return a misleading idle framerate.
 IEnumerator MotionStudy(){
  storm.muted=true;storm.flashAt=Time.time+100;
  eye.enabled=false;
  var rt=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB){
    antiAliasing=Mathf.Max(1,QualitySettings.antiAliasing)};
  eye.targetTexture=rt;
  Application.targetFrameRate=180;
  var actors=new Rider[Env("FULLHALL")=="1"?100:65];
  for(int i=0;i<actors.Length;i++){
   int seat=i==0?101:i;
   var a=actors[i]=new Rider(i==0,i);
   a.transform.SetPositionAndRotation(District.Chair(seat),Quaternion.Euler(0,District.Facing(seat),0));
   a.Animate(0,seat,0);
   if(i%3==0)yield return null;
  }
  var stats=new List<float>(720);
  bool shortTest=Env("TIMING")=="1";
  int n=shortTest?70:300;
  for(int k=0;k<4;k++){
   double prev=Time.realtimeSinceStartupAsDouble;stats.Clear();
   for(int j=shortTest?-18:-52;j<n;j++){
    float t=j/(float)n;
    city.phase=k==3?535:207+3*t;city.Animate();
    var pos=k==0?new Vector3(.62f*t,1.7f,-25+3*t):k==1?new Vector3(.12f,1.79f,9+6*t):k==2?new Vector3(0,6.03f,41+t*4):new Vector3(10+t*12,6.03f,-15);
    var aim=k==0?new Vector3(.1f,1.4f,-16):k==1?new Vector3(0,1.5f,30):k==2?new Vector3(24*t-10,4,75):new Vector3(134,2,-15+50*t);
    eye.transform.position=pos;eye.transform.LookAt(aim);
    for(int i=0;i<actors.Length;i++)actors[i].Animate(0,i==0?101:i,0,i==0?.65f:0);
    eye.Render();
    yield return null;
    double now=Time.realtimeSinceStartupAsDouble;
    if(j>=0)stats.Add((float)((now-prev)*1000.0));prev=now;
   }
   stats.Sort();double sum=0;foreach(var v in stats)sum+=v;
   Debug.Log($"STUDIO route {k} {rt.width}x{rt.height} {Weather.Grades[storm.Tier]} {actors.Length} cast fps {n*1000/sum:F1} median {stats[n/2]:F2} p99 {stats[n*99/100]:F2} worst {stats[n-1]:F2} missed {stats.FindAll(x=>x>16.67f).Count}");
  }
  foreach(var a in actors)a.Dispose();
  eye.targetTexture=null;rt.Release();Destroy(rt);Application.Quit();
 }
}
