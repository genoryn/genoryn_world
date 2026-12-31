using UnityEngine;
using static UnityEngine.Mathf;
public partial class Genoryn {
 AudioSource chain,slipstream;
 void RideSound(){
  AudioSource Layer(string id,bool loop){
   var a=Workshop.Object<AudioSource>(id,eye.transform);
   a.clip=Resources.Load<AudioClip>(id);
   a.spatialBlend=0;a.loop=loop;a.playOnAwake=false;a.priority=54;
   return a;
  }
  chain=Layer("GravityRun",false);slipstream=Layer("Crosswind",true);
 }
 void RideView(){
  if(city.BoardingRide&&!chain)RideSound();
  int n=District.IsRide(chair)?chair:seatFocus;
  bool aboard=District.IsRide(chair);
  bool onRide=aboard&&city.InRun;
  float k=onRide?SmoothStep(0,1,Clamp01(city.RideSpeed/78)):0;
  var velocity=Vector3.zero;
  if(District.IsRide(n)&&(aboard||blend>0)){
   var roll=city.CarAttitude(n);
   float rideTime=Clamp(city.phase-193,0,60);
   float weight=onRide||review?1:SmoothStep(0,1,InverseLerp(.59f,1,blend));
   var load=city.Acceleration(n);
   float settle=aboard&&!onRide?.011f*Sin(PI*InverseLerp(.76f,1,blend)):.008f*load.y;
   float lean=(n%2==0?-1:1)*(n<202?.052f:.234f);
   var pos=city.PassengerPoint(n)+roll*new Vector3(lean-.018f*load.x+.005f*k*Sin(rideTime*33),(n<202?1.474f:1.55f)-settle+.007f*k*Sin(rideTime*51),.138f);
   var turn=Quaternion.Euler(pitch+(n<202?6.1f:3.6f)+.18f*k*Sin(rideTime*39),yaw,1.05f*load.x+.19f*k*Cos(rideTime*16));
   eye.transform.SetPositionAndRotation(Vector3.Lerp(eye.transform.position,pos,weight),Quaternion.Slerp(eye.transform.rotation,roll*turn,weight));
   eye.fieldOfView=Lerp(eye.fieldOfView,70+15*k,weight);
   velocity=roll*Vector3.forward*city.RideSpeed;
  }
  Shader.SetGlobalVector("_CoasterWind",velocity);
  Shader.SetGlobalFloat("_RideSpray",onRide?k:0);
  if(!onRide){
   if(chain&&slipstream.isPlaying){chain.Stop();slipstream.Stop();}
   return;
  }
  if(!chain)RideSound();
  float t=city.phase-193;

  float level=storm.Announcing?.09f:storm.talking?.31f:1;
  chain.volume=level*.84f;
  slipstream.volume=level*(.027f+k*.63f);
  slipstream.pitch=.81f+.61f*k;
  if(!slipstream.isPlaying){
   slipstream.Play();
   if(chain.clip&&t<chain.clip.length){chain.time=t;chain.Play();}
  }
 }
}
