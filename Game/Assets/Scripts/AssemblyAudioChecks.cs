using UnityEngine;
using System.Collections;
using static UnityEngine.Mathf;
using System;

public partial class Genoryn{
 // An isolated player test with two synthetic visitors. It never opens a microphone.
 IEnumerator AssemblyAudioChecks(){
  void Require(bool condition,string detail){if(!condition)Debug.LogError("FAIL "+detail);}
  float speed1=WalkTarget(Vector3.forward,0,false,false).magnitude;
  float speed2=WalkTarget(new Vector3(-1,0,1),73,false,true).magnitude;
  Require(Abs(speed1-2.15f)<.001f&&Abs(speed2-2.84f)<.001f,"walking pace or diagonal boost");
  Require(WalkTarget(Vector3.back,0,false,true).magnitude<speed1&&WalkTarget(Vector3.forward,0,true,true).magnitude<speed1,"cautious pace");
  Require(speed2/StepLength(speed2)>1.14f*speed1/StepLength(speed1),"brisk step cadence");
  var pos=new Vector3(0,0,12);
  eye.transform.position=pos+Vector3.up*1.64f;
  var signal=new byte[640];var samples=new float[320];var channel=new AddressVoice();
  for(int i=0;i<320;i++){
   short s=(short)(6200f*Sin(i*.09817477f)+1750f*Sin(i*.78539816f));
   signal[i*2]=(byte)s;signal[i*2+1]=(byte)(s>>8);
  }
  float Power(bool pa){
   channel.Clear();
   for(int i=0;i<6;i++)channel.Decode(signal,samples,pa,1);
   float sum=0;
   foreach(float v in samples)sum+=v*v;
   return Sqrt(sum/samples.Length);
  }
  float normal=Power(false),loud=Power(true);
  Require(loud>normal*1.62f,"address gain");
  channel.Clear();channel.Decode(new byte[640],samples,true,1);
  Require(Array.TrueForAll(samples,v=>v==0),"speech tail");
  var shout=new byte[640];for(int i=0;i<shout.Length;i+=2)shout[i+1]=(byte)((i&2)==0?127:128);
  channel.Decode(shout,samples,true,1.5f);
  Require(Array.TrueForAll(samples,v=>Abs(v)<.93f),"address limiter");
  Debug.Log($"ASSEMBLY speech normal {normal:F4} PA {loud:F4} boost {20*Log10(loud/normal):F2} dB");
  float near=Weather.FootGain(eye.transform.position,pos+Vector3.right);
  float far=Weather.FootGain(eye.transform.position,pos+Vector3.right*8);
  Require(near>far*6&&far>0&&Weather.FootGain(eye.transform.position,pos+Vector3.right*10)==0&&Weather.FootGain(eye.transform.position,pos+Vector3.up*4.4f)==0,"footstep range");
  var person=new Visitor(new Person{id=34,x=1,z=12});
  var speaker=person.body.GetComponent<AudioSource>();
  var data=new float[512];
  float steps=0,spoken=0;
  string packet=Convert.ToBase64String(signal);
  int tick=0;float start=Time.time;
  while(Time.time-start<1.8f){
   float elapsed=Time.time-start;
   person.dest=pos+new Vector3(1,0,elapsed*WalkingSpeed);
   while(tick<elapsed*50){
    if(tick>29&&tick<74)person.Receive(packet);
    tick++;
   }
   person.Tick(pos);
   if(speaker.isPlaying){
    speaker.GetOutputData(data,0);
    foreach(float value in data)spoken=Max(spoken,Abs(value));
   }
   steps=Max(steps,storm.RemoteFootPeak(data));
   yield return null;
  }
  Debug.Log($"ASSEMBLY walking voice PCM {spoken:F6} foot PCM {steps:F6} near {near:F4} far {far:F4}");
  Require(steps>0&&spoken>0,"moving passenger audio");
  person.Stop();person.Receive(packet,true);person.Tick(new Vector3(25,4.4f,-16));
  Require(speaker.volume==1&&speaker.spatialBlend==0&&speaker.isPlaying,"PA on terrace");
  person.muted=true;person.Tick(pos);
  Require(!speaker.isPlaying,"mute");
  person.Destroy();
 }
}
public sealed partial class Weather{
 public float RemoteFootPeak(float[] data){
  float peak=0;
  for(int i=2;i<soleBus.Length;i++){
   var source=soleBus[i];if(!source.isPlaying)continue;
   source.GetOutputData(data,0);
   foreach(float value in data)peak=Max(peak,Abs(value));
  }
  return peak;
 }
}
