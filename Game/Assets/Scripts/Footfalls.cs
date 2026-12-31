using UnityEngine;
using static UnityEngine.Mathf;
public sealed partial class Weather {
 public static Weather Listener{get;private set;}
 const int PoolCount=12;
 readonly AudioSource[] soleBus=new AudioSource[PoolCount];
 readonly AudioClip[,] contact=new AudioClip[4,2];
 int nextFoot;
 // Excite a damped resonator with a shoe impact. Reflections are early and discrete,
 // baked only into the contact, never the audio listener or the speech channel.
 static AudioClip Strike(int surface,int variant){
  const int rate=24000;
  var rng=new System.Random(933+variant+surface*811);
  float Noise()=>(float)rng.NextDouble()*2-1;
  float[] a=new float[10560];float tail=0;
  float pitch=variant==0?.965f:1.037f;
  int echo=surface==1?0:surface==2?621:432;
  for(int j=0;j<a.Length;j++){
   float t=(float)j/rate;float n=Noise();tail+=.28f*(n-tail);
   float heel=.43f*Sin(2*PI*pitch*t*(87+59*Exp(-t*65)))*Exp(-t*32);
   float s;
   if(surface==1){
    s=heel*.75f+(tail*1.8f+.25f*n)*Exp(-t*29);
   }else if(surface==2){
    s=heel+.62f*tail*Exp(-t*37)+.21f*Sin(t*1938*pitch)*Exp(-t*21)
      +.148f*Sin(t*3635*pitch)*Exp(-t*33)+.08f*Sin(t*6830*pitch)*Exp(-t*40);
   }else if(surface==3)s=(heel+.64f*tail*Exp(-t*47))*.83f;
   else s=heel+.77f*(n-tail)*Exp(-t*89)+.14f*Sin(t*1490*pitch)*Exp(-t*36);
   a[j]=s*Min(1,t*850);
  }
  if(surface==1)for(int drop=0;drop<24;drop++){
   int onset=rng.Next(60,2700);float hz=rng.Next(520,2920);
   for(int j=0;j<890;j++){
    float t=j/(float)rate;
    a[onset+j]+=.088f*Sin(2*PI*t*hz*(1+t*9))*Exp(-t*152)*Min(1,t*1700);
   }
  }
  for(int j=a.Length-1;j>=0;j--){
   float v=a[j];
   if(echo>0&&j>echo*3)v+=(.138f*a[j-echo]+.071f*a[j-3*echo])*(surface==3?.26f:1);
   else if(echo>0&&j>echo)v+=.138f*a[j-echo];
   a[j]=Clamp(v,-.97f,.97f)*Clamp01((a.Length-j)/152f);
  }
  var sound=AudioClip.Create("Contact "+surface+" / "+variant,a.Length,1,rate,false);sound.SetData(a,0);return sound;
 }
 void BuildFootfalls(){
  Listener=this;
  touches[0]=ContactSound(false);touches[1]=ContactSound(true);
  for(int i=0;i<4;i++)for(int j=0;j<2;j++)contact[i,j]=Strike(i,j);
  for(int i=0;i<PoolCount;i++){
   var a=soleBus[i]=Workshop.Object<AudioSource>("Footfall");
   a.playOnAwake=false;a.spatialBlend=i<2?1:.86f;a.dopplerLevel=0;
   // Use exactly one distance curve. Reserve the first two channels for the listener.
   a.minDistance=1.7f;a.maxDistance=10;a.priority=i<2?127:155;
   a.rolloffMode=AudioRolloffMode.Custom;
   a.SetCustomCurve(AudioSourceCurveType.CustomRolloff,AnimationCurve.Linear(0,1,1,1));
  }
 }
 public void CheckFootfalls(){
  var samples=new float[10560];
  float previous=-1;
  for(int k=0;k<4;k++){
   float power=0,peak=0;
   if(!contact[k,0].GetData(samples,0))Debug.LogError("FAIL contact buffer");
   foreach(var s in samples){power+=s*s;peak=Max(peak,Abs(s));}
   if(power<.4f||peak>=1||Abs(previous-power)<.01f)Debug.LogError("FAIL contact spectrum "+k);
   previous=power;
   Debug.Log($"STUDIO contact {k} rms {Sqrt(power/samples.Length):F4} peak {peak:F3}");
  }
 }
 void EndFootfalls(){
  if(Listener==this)Listener=null;
  foreach(var a in soleBus)if(a)Destroy(a.gameObject);
  foreach(var c in contact)if(c)Destroy(c);
  foreach(var c in touches)if(c)Destroy(c);
 }
 public void Step(int index,bool wet,bool stair){
  Shoe(index,transform.position-Vector3.up*1.59f,transform.right,wet,stair,false);
 }
 public static float FootGain(Vector3 listenerEye,Vector3 source){
  var feet=listenerEye-Vector3.up*1.55f;
  var d=feet-source;
  if(Abs(d.y)>2.4f||d.sqrMagnitude>=100)return 0;
  // Avoid transmitting sound through the wall of a private meeting suite.
  if(District.Meeting(feet)!=District.Meeting(source))return 0;
  float t=InverseLerp(1.7f,10,d.magnitude);
  return .092f*(1-SmoothStep(0,1,t))/(1+.049f*d.sqrMagnitude);
 }
 public void Shoe(int index,Vector3 pos,Vector3 right,bool wet,bool stair,bool remote){
  float level=remote?FootGain(transform.position,pos):.077f;
  if(level<.0004f)return;
  int surface=wet?1:stair?2:pos.z< -34||pos.y>4&&Abs(pos.x)>3.5f?3:0;
  int bus=index&1;
  if(remote){
   int left=PoolCount-2;
   do{
    bus=2+nextFoot;nextFoot=(nextFoot+1)%(PoolCount-2);
   }while(soleBus[bus].isPlaying&&--left>0);
   if(soleBus[bus].isPlaying)return;
  }
  var a=soleBus[bus];
  a.transform.position=pos+right*((index&1)==0?-.127f:.127f)+Vector3.up*.08f;
  a.pitch=(stair?1.07f:wet?.94f:1)+.038f*Sin(index*4.38f);
  float gain=(Announcing||talking?.40f:1)*level;
  a.PlayOneShot(contact[surface,index&1],gain*(wet?.87f:.73f));
  if(foot[index%4])a.PlayOneShot(foot[index%4],gain*(surface==3?.31f:.59f));
 }
}
