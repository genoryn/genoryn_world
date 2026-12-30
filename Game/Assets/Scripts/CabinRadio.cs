using UnityEngine;
using static UnityEngine.Mathf;
using static Workshop;

public sealed partial class District {
 // Each speaker grille and the corresponding sound emitter share one position.
 public const int SpeakerCount=28;
 public static Vector3 Speaker(int i)=>new((i%2==0?-1:1)*3.28f,3.254f+Deck*(i/14),((i/2)%7-3)*12.32f);
 void AcousticTrim(Transform t){
  var b=new Workshop();
  for(int i=0;i<SpeakerCount;i++){
   var p=Speaker(i);
   float y=p.y+.21f;
   b.Box(p.x,y+.349f,p.z,.077f,.38f,.103f,.24f,4);
   b.Box(p.x,y,p.z,.386f,.39f,.511f,.37f,24);
   b.Box(p.x,y-.062f,p.z,.398f,.26f,.523f,.21f,4);
   b.Box(p.x,y-.193f,p.z,.338f,.025f,.48f,.12f,7);
   for(int j=-8;j<=8;j++)b.Box(p.x,p.y,p.z+j*.026f,.314f,.012f,.011f,.32f,24);
   b.Box(p.x,p.y-.002f,p.z-.244f,.093f,.009f,.009f,.24f,9,.69f);
  }
  b.Build("Meridian • distributed sound",t);
 }
}

public sealed partial class Weather {
 // Four phase-aligned streams serve all 28 speaker positions. A channel
 // changes positions only after fading to silence, never during a handoff.
 readonly AudioClip[] records=new AudioClip[10];
 readonly AudioSource[] channels=new AudioSource[4];
 readonly int[] sites={-1,-1,-1,-1};
 readonly float[] levels=new float[District.SpeakerCount];
 GameObject radio;
 double nextTrack;
 float level;
 int track=-1;
 public static float Attenuation(float distance){
  float d=Max(0,distance-1.35f);
  return (1-SmoothStep(0,1,InverseLerp(7,12,distance)))/(1+.095f*d*d);
 }
 public static float SpeakerGain(Vector3 listener,int i){
  Vector3 p=District.Speaker(i);
  float top=SmoothStep(0,1,InverseLerp(1.91f,5.4f,listener.y));
  float coupling=i<14?1-top:top;
  float glass=1-.966f*SmoothStep(0,1,InverseLerp(7.32f,9.37f,listener.x));
  var room=District.Meeting(listener);
  return Attenuation(Vector3.Distance(listener,p))*coupling*glass*(room==null?1:.36f);
 }
 void SetupRadio(){
  radio=Node("Meridian • local PA");
  for(int j=0;j<records.Length;j++)records[j]=Resources.Load<AudioClip>("Licensed/Night"+(j+1));
  for(int k=0;k<channels.Length;k++){
   var a=Object<AudioSource>("Ceiling monitor",radio.transform);
   a.playOnAwake=false;a.loop=false;a.spatialBlend=1;a.dopplerLevel=0;a.spread=28;
   a.priority=159;a.volume=0;a.minDistance=1;a.maxDistance=16;
   a.rolloffMode=AudioRolloffMode.Custom;
   a.SetCustomCurve(AudioSourceCurveType.CustomRolloff,AnimationCurve.Linear(0,1,1,1));
   var filter=a.gameObject.AddComponent<AudioLowPassFilter>();
   filter.cutoffFrequency=13200;
   channels[k]=a;
  }
 }
 void Tune(){
  // UTC playlist position lets late arrivals hear the same section. Muting
  // or leaving a room never restarts the mix. No music data crosses the network.
  double length=0;
  foreach(var a in records)if(a)length+=a.length;
  if(length<1){nextTrack=double.PositiveInfinity;return;}
  const double lead=.24;
  double offset=(System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()*.001+lead)%length;
  double start=AudioSettings.dspTime+lead;
  for(int j=0;j<records.Length;j++){
   var clip=records[j];if(!clip)continue;
   if(offset>=clip.length){offset-=clip.length;continue;}
   track=j;
   nextTrack=start+clip.length-offset;
   foreach(var a in channels){
    a.Stop();a.clip=clip;a.timeSamples=Clamp((int)(offset*clip.frequency),0,clip.samples-1);a.PlayScheduled(start);
   }
   Debug.Log("Cabin radio track "+(j+1)+" • "+channels.Length+" synchronized monitor channels");
   return;
  }
 }
 void MixRadio(){
  if(AudioSettings.dspTime>=nextTrack)Tune();
  if(track<0)return;
  var ear=transform.position;
  float gain=muted?0:talking||Announcing||boarding.isPlaying?.0023f:.014f;
  level=Lerp(level,gain,1-Exp(-Time.deltaTime*(gain<level?15:4)));
  int[] selected=nearest;
  for(int j=0;j<4;j++)selected[j]=-1;
  float total=0;
  for(int i=0;i<levels.Length;i++){
   float w=levels[i]=SpeakerGain(ear,i);
   if(w<.0001f)continue;
   for(int j=0;j<4;j++)if(selected[j]<0||w>levels[selected[j]]){
    for(int n=3;n>j;n--)selected[n]=selected[n-1];
    selected[j]=i;break;
   }
  }
  for(int j=0;j<4;j++)if(selected[j]>=0)total+=levels[selected[j]];
  for(int k=0;k<4;k++){
   var a=channels[k];
   if(sites[k]>=0&&System.Array.IndexOf(selected,sites[k])<0){
    a.volume=MoveTowards(a.volume,0,.064f*Time.deltaTime);
    if(a.volume>.00001f)continue;
    sites[k]=-1;
   }
   if(sites[k]<0)foreach(int i in selected)if(i>=0&&System.Array.IndexOf(sites,i)<0){
    sites[k]=i;a.transform.position=District.Speaker(i);break;
   }
   float target=sites[k]<0?0:level*levels[sites[k]]/Max(1,total);
   a.volume=Lerp(a.volume,target,1-Exp(-Time.deltaTime*18));
  }
 }
 readonly int[] nearest=new int[4];
 // Inspect Unity's own emitter bus in the offline test. No microphone access.
 public float MonitorLevel(float[] buffer,out float weight){
  float peak=0;weight=0;
  foreach(var a in channels){
   if(!a||!a.isPlaying||a.volume<.000001f)continue;
   weight+=a.volume;
   a.GetOutputData(buffer,0);
   for(int j=0;j<buffer.Length;j++)peak=Max(peak,Abs(buffer[j]));
  }
  return peak;
 }
}
