using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public sealed partial class District {
 // Hanging lamps have a short, damped swing around a ceiling bearing.
 // The train's travelled distance drives both acceleration and lateral load.
 readonly List<Transform> luminaires=new();
 readonly Vector2[] deflect=new Vector2[3],rate=new Vector2[3];
 float lastSpeed,accel;
 int bearingFrame=-1;
 void Pendant(Transform t,Vector3 basePoint){
  var swivel=Workshop.Node("Ceiling bearing",t).transform;
  swivel.localPosition=basePoint+.82f*Vector3.up;
  Fittings.Put("Pendant",swivel,Vector3.down*.82f,.82f,0,"wall_light");
  luminaires.Add(swivel);
 }
 void SettleLamps(float distance){
  if(bearingFrame==Time.frameCount||luminaires.Count==0)return;
  float dt=Clamp(Time.deltaTime,.001f,.06f);
  float speed=velocity*Cruise;
  if(bearingFrame<0)lastSpeed=speed;
  bearingFrame=Time.frameCount;
  accel=Lerp(accel,Clamp((speed-lastSpeed)/dt,-1.55f,1.55f),1-Exp(-dt*4.1f));
  lastSpeed=speed;
  float turn=Min(1.01f,speed*speed/330f);
  float shock=.057f*velocity*Sin(distance*.85f);
  int steps=CeilToInt(dt*120);
  float h=dt/steps;
  for(int k=0;k<3;k++){
   float len=.51f+.08f*k;
   var load=new Vector2(accel+shock,-turn+shock*.38f);
   for(int j=0;j<steps;j++){
    var a=deflect[k];
    var gravity=new Vector2(Sin(a.x),Sin(a.y))*9.81f;
    rate[k]+=h*((load-gravity)/len-rate[k]*(1.81f+.12f*k));
    deflect[k]=Vector2.ClampMagnitude(a+h*rate[k],.134f);
   }
   var rot=Quaternion.Euler(deflect[k].x*Rad2Deg,0,deflect[k].y*Rad2Deg);
   for(int i=k;i<luminaires.Count;i+=3)luminaires[i].localRotation=rot;
  }
 }
}
