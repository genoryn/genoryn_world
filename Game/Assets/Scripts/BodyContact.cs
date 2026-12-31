using UnityEngine;
using static UnityEngine.Mathf;

public partial class Genoryn {
 Vector3 impulseAxis;
 float impulseRoll,bounce,contactSink,hitTime=-1,seatTime=-1;
 bool weightOnSeat;
 // Contact offsets only the camera and animated body. Never push a peer,
 // displace a network position, or let a stationary player block an aisle.
 void Bump(Vector3 direction,float speed,bool peer){
  if(Time.time-hitTime<.39f||speed<.74f||chair!=0||blend>0)return;
  float strength=SmoothStep(.14f,1,InverseLerp(.65f,3.3f,speed))*(peer?.76f:1);
  hitTime=Time.time;impulseAxis=direction*strength;
  impulseRoll=Vector3.Dot(impulseAxis,eye.transform.right);
  localRider?.Contact(direction,strength);
  storm.Touch(player,false,false,strength);
 }
 void Respond(float seatAmount){
  bool hasWeight=chair>0&&seatAmount>.76f;
  if(hasWeight&&!weightOnSeat){
   seatTime=Time.time;
   if(!District.IsRide(chair)||!city.InRun)storm.Touch(Physical,true,false,1);
  }
  weightOnSeat=hasWeight;
  float hit=Time.time-hitTime;
  bounce=hit>.55f?0:1.8f*Sin(hit*22)*Exp(-hit*11);
  float dt=Time.time-seatTime;
  contactSink=dt>.5f?0:1.78f*Sin(dt*21)*Exp(-dt*10);
 }
}

public sealed partial class Weather {
 readonly AudioClip[] touches=new AudioClip[2];
 static AudioClip ContactSound(bool cushion){
  const int rate=24000;
  var data=new float[7200];
  var rng=new System.Random(cushion?124:523);
  float rub=0;
  for(int i=0;i<data.Length;i++){
   float t=(float)i/rate;
   float n=(float)rng.NextDouble()*2-1;
   rub+=.24f*(n-rub);
   float body=Sin(2*PI*t*((cushion?88:119)-t*82))*Exp(-t*(cushion?19:26));
   float brush=(rub+.091f*n)*Exp(-t*15);
   float tick=Max(0,t-.056f);
   float latch=Sin(2*PI*tick*417)*Exp(-tick*69);
   data[i]=(.49f*body+.57f*brush+(cushion?.081f*latch:0))*Min(1,t*532)*Clamp01((.3f-t)*40);
  }
  var clip=AudioClip.Create(cushion?"Seat foam":"Shoulder contact",data.Length,1,rate,false);
  clip.SetData(data,0);
  return clip;
 }
 float lastTouch=-1;
 public void Touch(Vector3 pos,bool seat,bool remote,float strength){
  if(Time.time-lastTouch<.09f)return;
  float gain=remote?FootGain(transform.position,pos)*.65f:.152f;
  if(gain<.001f)return;
  for(int i=PoolCount-1;i>1;i--){
   var a=soleBus[i];
   if(!a||a.isPlaying)continue;
   lastTouch=Time.time;
   a.transform.position=remote?pos+Vector3.up*.57f:transform.position;
   a.pitch=1+.037f*Sin(pos.z+pos.x*2);
   a.PlayOneShot(touches[seat?1:0],strength*gain*(talking||Announcing?.34f:1));
   break;
  }
 }
}
