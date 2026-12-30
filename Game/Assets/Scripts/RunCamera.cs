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
  if(!District.IsRide(chair)||!city.InRun){
   if(chain&&slipstream.isPlaying){chain.Stop();slipstream.Stop();}
   return;
  }
  if(!chain)RideSound();
  float t=city.phase-193;
  float k=SmoothStep(0,1,Clamp01(city.RideSpeed/78));
  float level=storm.Announcing?.09f:storm.talking?.31f:1;
  chain.volume=level*.84f;
  slipstream.volume=level*(.027f+k*.63f);
  slipstream.pitch=.81f+.61f*k;
  if(!slipstream.isPlaying){
   slipstream.Play();
   if(chain.clip&&t<chain.clip.length){chain.time=t;chain.Play();}
  }
  var roll=city.sled.rotation;
  var pos=city.PassengerPoint(chair)+roll*new Vector3(.007f*k*Sin(t*33),1.255f+.011f*k*Sin(t*51),.11f);
  float extent=SmoothStep(0,1,Min(t,30-t)*2);
  var turn=Quaternion.Euler(pitch+.26f*k*Sin(t*39),yaw,.22f*k*Cos(t*16));
  eye.transform.SetPositionAndRotation(Vector3.Lerp(eye.transform.position,pos,extent),Quaternion.Slerp(eye.transform.rotation,roll*turn,extent));
  eye.fieldOfView=65+21*k;
 }
}
