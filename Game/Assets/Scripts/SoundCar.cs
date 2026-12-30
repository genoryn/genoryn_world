using UnityEngine;
using static UnityEngine.Mathf;
public sealed partial class Weather {
 AudioSource breeze,brakes,departure,boarding,click,announcement;
 AudioClip hallGreeting,serverGreeting;
 public bool ServerArrival=>Announcing&&announcement&&announcement.clip==serverGreeting;
 public void ServerWelcome(){
  if(!announcement||!serverGreeting)return;
  if(boarding)boarding.Stop();
  arrivalStart=Time.time;
  announcement.Stop();announcement.clip=serverGreeting;
  announcement.priority=1;announcement.spatialBlend=0;announcement.volume=1;announcement.Play();
  Debug.Log("Server arrival announcement");
 }
 bool greeted;
 float lastClick=-1,lastBraking=-40,lastPull=-40;
 public int Departures{get;private set;}
 public float pace=1;
 public void Greet(){
  if(greeted)return;
  greeted=true;boarding.volume=.87f;boarding.PlayDelayed(.42f);
  Debug.Log("Private boarding greeting");
 }
 public void PresenceClick(bool entering){
  if(Time.unscaledTime-lastClick<.13f)return;
  lastClick=Time.unscaledTime;
  click.pitch=entering?1.16f:.76f;
  click.Play();
 }
 void MakeClick(){
  var samples=new float[2400];
  for(int i=0;i<samples.Length;i++){
   float t=i/24000f;
   samples[i]=(.52f*Sin(t*6800)+.27f*Sin(t*14175)+.14f*Sin(t*21660))*Exp(-t*106)*Min(1,t*1750);
  }
  click=Workshop.Object<AudioSource>("Presence",transform);
  click.clip=AudioClip.Create("Presence tick",samples.Length,1,24000,false);
  click.clip.SetData(samples,0);click.volume=.09f;click.priority=45;
 }
 readonly AudioClip[] foot=new AudioClip[4];
 float arrivalStart=-100,previous=-10;
 public int BrakeCount{get;private set;}
 public float servicePhase;
 public bool Announcing=>Time.time-arrivalStart<6.9f;
 public float Ceremony{get{
  float t=Time.time-arrivalStart;
  return SmoothStep(0,1,InverseLerp(0,.72f,t))*SmoothStep(0,1,InverseLerp(6.9f,4.55f,t));
 }}
 void PrepareFoley(){
  AudioSource Cue(string name,bool loop=false){
   var a=Workshop.Object<AudioSource>(name,transform);
   a.clip=Resources.Load<AudioClip>(name);a.playOnAwake=false;a.volume=0;a.loop=loop;
   if(loop)a.Play();
   return a;
  }
  breeze=Cue("Crosswind",true);brakes=Cue("Arrive");departure=Cue("PullAway");announcement=Cue("Assembly");hallGreeting=announcement.clip;serverGreeting=Resources.Load<AudioClip>("Onboard");
  boarding=Cue("Boarding");boarding.priority=6;departure.priority=10;brakes.priority=10;MakeClick();
  announcement.priority=4;
  BuildFootfalls();
  for(int i=0;i<4;i++)foot[i]=Resources.Load<AudioClip>("Heel"+i);
 }
 public void Welcome(float offset=0){
  arrivalStart=Time.time-offset;
  announcement.clip=hallGreeting;announcement.volume=.97f;announcement.time=offset;announcement.Play();
  Debug.Log("Assembly arrival cue • "+announcement.clip.length+" s");
 }
 void MixFoley(float duck){
  float t=Time.time;
  // Analytic integrals of the horizontal wind keep particles continuous as gusts change.
  float vx=2.22f+1.87f*Sin(t*.347f)+1.37f*Sin(t*.78f);
  float airX=2.22f*t-1.87f/.347f*Cos(t*.347f)-1.37f/.78f*Cos(t*.78f);
  float airZ=1.17f*t-.91f/.186f*Cos(t*.186f);
  float gust=SmoothStep(0,1,InverseLerp(1,5.26f,vx));
  Shader.SetGlobalVector("_Air",new(airX,airZ,vx,gust));
  Shader.SetGlobalFloat("_Assembly",Ceremony);
  float edge=SmoothStep(0,1,InverseLerp(2,7.4f,Abs(transform.position.x)));
  float exposed=1-cover;
  breeze.volume=duck*Lerp((.014f+.049f*train)*(.64f+.49f*edge),.136f*(1-.57f*canopy),exposed)*(.57f+.84f*gust);
  breeze.panStereo=.33f*Clamp(transform.position.x/7,-1,1)*cover+.13f*Sin(.51f*t);
  breeze.pitch=.72f+.27f*gust+.23f*train;
  // The service clock is shared by all clients. Detect a crossing, including 599 -> 0,
  // even on a slow frame. A new passenger joining en route must not trigger a false stop.
  float elapsed=Repeat(servicePhase-previous,600);
  bool passed(float at)=>previous>=0 && elapsed>0 && elapsed<12 && Repeat(at-previous,600)>0 && Repeat(at-previous,600)<=elapsed+.00001f;
  brakes.volume=.39f*duck;departure.volume=.44f*duck;
  if((passed(504.65f)||passed(154.65f))&&t-lastBraking>22){
   lastBraking=t;BrakeCount++;brakes.time=Clamp(servicePhase-(servicePhase<240?154.65f:504.65f),0,5.35f);brakes.Play();
   Debug.Log("Service brake • final approach");
  }
  if(brakes.isPlaying)brakes.pitch=servicePhase<160||servicePhase>=240&&servicePhase<510?Clamp(pace,.72f,1.28f):1;
  if((passed(0)||passed(240))&&t-lastPull>22){
   lastPull=t;Departures++;departure.time=0;departure.Play();
   Debug.Log("Train departure • relay and traction");
  }
  previous=servicePhase;
 }
}
