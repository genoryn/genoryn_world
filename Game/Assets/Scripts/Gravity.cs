using UnityEngine;
using static UnityEngine.Mathf;
using static Workshop;

public sealed partial class District {
 const float SummitX=332;
 public bool RideDocked=>phase>162&&phase<236;
 public bool BoardingRide=>RideDocked&&phase<192;
 public bool InRun=>phase>=193&&phase<223;
 public bool Stopped=>phase>=160&&phase<240||phase>=510;
 public static bool IsRide(int n)=>n>=200&&n<=209;
 public static Vector3 RideSeat(int n)=>new(18.3f+(n%2==0?-.62f:.62f),Deck,-12-1.5f*((n-200)/2));
 public static Vector3 RampExit(int n)=>new(18.3f+(n%2==0?-1.94f:1.94f),Deck,RideSeat(n).z);
 public float RideSpeed{get;private set;}
 public Transform sled;
 Transform platform,restraint;
 TextMesh dispatch,identifier;
 static readonly Vector3 dock=new(18.3f,Deck,-15);
 // Time-parametrized Hermite spline. Positions are expressed in the station frame.
 // The end tangents stop at the loading bay; the physical track continues straight through.
 static readonly (float s,Vector3 p,Vector3 v,float bank)[] keys={
  (0,dock,Vector3.zero,0),
  (1.6f,new(18.3f,4.4f,1),new(0,0,20),0),
  (3.6f,new(21,34,43),new(5,41,19),-6),
  (6.1f,new(47,145,88),new(18,31,15),-19),
  (7.65f,new(79,171,99),new(19,0,0),-22),
  (8.6f,new(97,155,95),new(19,-33,-9),-12),
  (10.7f,new(133,19,56),new(17,-70,-32),-5),
  (12.45f,new(159,-52,-19),new(17,0,-52),-21),
  (14.35f,new(191,-25,-112),new(26,23,-37),26),
  (16.9f,new(290,57,-126),new(31,32,30),46),
  (18.5f,new(303,82,-60),new(-16,0,47),56),
  (20.65f,new(219,-4,30),new(-52,-46,25),24),
  (22.25f,new(139,-39,31),new(-31,7,-33),-57),
  (24.5f,new(99,9,-65),new(-31,18,-26),43),
  (26.45f,new(38,24,-78),new(-24,-7,18),36),
  (28.35f,new(18.3f,4.4f,-34),new(0,0,19),0),
  (30,dock,Vector3.zero,0)
 };
 public static Vector3 RunPoint(float t,out float bank){
  t=Clamp(t,0,30);int k=0;
  while(k<keys.Length-2&&t>keys[k+1].s)k++;
  var a=keys[k];var b=keys[k+1];float dt=b.s-a.s,u=(t-a.s)/dt;
  bank=SmoothStep(a.bank,b.bank,u);
  return Vector3.Lerp(a.p,b.p,u*u*(3-2*u))+dt*u*(1-u)*((1-u)*a.v-u*b.v);
 }
 public static Quaternion RunOrientation(float t){
  RunPoint(t,out float bank);
  return Quaternion.LookRotation(RunPoint(t+.035f,out _)-RunPoint(t-.035f,out _),up)*Quaternion.Euler(0,0,bank);
 }
 public static bool NearGravity(Vector3 at){
  if(at.x<23||Abs(at.z)>169)return false;
  Vector3 p=new(SummitX-at.x,0,-at.z);
  for(int k=0;k<=150;k++){
   var d=RunPoint(.2f*k,out _)-p;
   if(d.x*d.x+d.z*d.z<22*22)return true;
  }
  return false;
 }
 void GravityWorks(){
  platform=Node("Gravity Run • Summit terminal",outside).transform;
  platform.SetLocalPositionAndRotation(TrackPoint(GravityStop),Heading(GravityStop));
  var pad=new Workshop();
  pad.Box(15.27f,4.18f,-15,15.84f,.44f,15.5f,.073f,4);
  pad.Box(18.3f,4.405f,-15,3.13f,.019f,8.42f,.06f,4);
  for(int i=-1;i<=1;i+=2){
   float z=-15+i*7.57f;
   pad.Beam(new(7.71f,5.49f,z),new(16.61f,5.49f,z),.063f,.063f,.33f,15,.65f);
   pad.Beam(new(20,5.49f,z),new(23,5.49f,z),.063f,.063f,.33f,15,.7f);
   for(int k=0;k<16;k++){
    float x=7.72f+k;
    if(Abs(x-18.3f)>1.6f)pad.Box(x,4.94f,z,.06f,1.09f,.06f,.31f,24);
    pad.Box(23,4.94f,-22.5f+k,.06f,1.09f,.06f,.31f,24);
   }
   pad.Box(18.3f+i*1.67f,4.416f,-15,.067f,.017f,8.3f,.27f,9,.89f);
   pad.Box(16.4f,6.22f,-15+i*4.35f,.138f,3.64f,.138f,.31f,24);
   pad.Box(16.315f,6.22f,-15+i*4.35f,.02f,3.59f,.041f,.32f,8,1.25f);
  }
  pad.Box(23,5.49f,-15,.07f,.09f,15.24f,.29f,15,.83f);
  pad.Box(16.4f,7.59f,-15,.2f,1.09f,8.82f,.087f,4);
  Sign("GRAVITY RUN    /    10",new(16.27f,7.755f,-15),.31f,90,platform);
  dispatch=Sign("BOARDING",new(16.27f,7.328f,-15),.166f,90,platform);
  for(int k=0;k<10;k++){
   var p=RideSeat(k+200);
   float x=18.3f+Sign(p.x-18.3f)*2.02f;
   pad.Box(x,4.41f,p.z,.39f,.012f,.051f,.25f,15,.92f);
  }
  for(int i=-7;i<=7;i++){
   float z=-15+i;
   pad.Box(15.3f,4.401f,z,15.61f,.009f,.014f,.027f,4);
   for(int j=0;j<14;j++){
    float x=8.6f+j;
    pad.Box(x,4.402f,z,.012f,.011f,.985f,.033f,4);
    if(Abs(i)==7||j==13)pad.Box(x,4.409f,z,.615f,.01f,.042f,.26f,15,.64f);
   }
   if(i%2==0)for(int j=-1;j<=1;j+=2){
    float x=18.3f+j*2.42f;
    pad.Box(x,4.409f,z,.091f,.012f,1.89f,.12f,4);
    pad.Box(x,4.421f,z,.029f,.012f,1.84f,.24f,9,.66f);
   }
  }
  for(int k=0;k<6;k++)for(int j=-1;j<=1;j+=2){
   float x=9.3f+k,z=-15+j*1.37f;
   pad.Box(x,4.433f,z,.86f,.078f,.135f,.23f,4);
   pad.Box(x,4.476f,z,.61f,.014f,.039f,.27f,15,.85f);
   pad.Beam(new(x,4.414f,-15+j*.31f),new(x+.32f,4.414f,-15),.038f,.012f,.31f,9,.74f);
  }
  pad.Build("Summit platform",platform,glassCity);
  var rail=new Workshop();
  Vector3 last=dock;var prev=Quaternion.identity;
  for(int i=1;i<=960;i++){
   float t=i/32f;
   Vector3 now=RunPoint(t,out _);var q=RunOrientation(t);
   if((now-last).sqrMagnitude>.00001f){
    for(int j=-1;j<=1;j+=2){
     Vector3 e=new(j*.79f,-.36f,0);
     rail.Beam(last+prev*e,now+q*e,.134f,.185f,.48f,24);
     e+=up*.094f;
     rail.Beam(last+prev*e,now+q*e,.067f,.037f,.23f,9,1.25f);
    }
    rail.Beam(last-prev*up*.82f,now-q*up*.82f,.46f,.49f,.2f,4);
    if(i%3==0){
     for(int j=-1;j<=1;j+=2)rail.Beam(now-q*up*.77f,now+q*new Vector3(j*.88f,-.42f,0),.113f,.15f,.28f,24);
    }
   }
   prev=q;last=now;
  }
  rail.Build("Torsion spine and induction strips",platform,glassCity);
  ThroughTower(12.45f,true);ThroughTower(20.65f,false);
  sled=Node("Open train",platform).transform;
  var frame=new Workshop();var bars=new Workshop();
  for(int row=0;row<5;row++){
   float z=3-row*1.5f;
   frame.Box(0,.025f,z,2.53f,.18f,1.44f,.21f,4);
   frame.Box(0,.118f,z+.62f,2.45f,.035f,.079f,.35f,9,.94f);
   for(int side=-1;side<=1;side+=2){
    float x=side*.62f;
    frame.Box(x,.324f,z,.984f,.429f,.77f,.129f,4);
    frame.Box(x,.94f,z-.36f,.814f,1.06f,.175f,.15f,4);
    frame.Beam(new(x,.91f,z-.322f),new(x,1.539f,z-.43f),.586f,.22f,.23f,24);
    for(int i=0;i<7;i++){
     frame.Box(x,.662f+i*.082f,z-.187f-i*.012f,.51f,.073f,.095f,.124f,22);
    }
    for(int j=-1;j<=1;j+=2){
     float s=x+.365f*j;
     frame.Beam(new(s,.58f,z-.19f),new(s,1.18f,z-.234f),.153f,.208f,.37f,24);
     frame.Beam(new(s,1.18f,z-.234f),new(x+j*.253f,1.554f,z-.404f),.131f,.18f,.41f,24);
     frame.Beam(new(s+j*.071f,.63f,z-.194f),new(s+j*.071f,1.21f,z-.239f),.026f,.079f,.28f,9,1.17f);
     frame.Beam(new(s,1.1f,z-.449f),new(x+j*.245f,1.51f,z-.548f),.024f,.028f,.33f,15,1.18f);
    }
    frame.Box(x,1.554f,z-.421f,.572f,.053f,.161f,.47f,24);
    frame.Box(x,1.578f,z-.421f,.38f,.016f,.094f,.36f,9,1.12f);
    frame.Box(side*1.24f,.21f,z, .105f,.235f,1.36f,.23f,24);
    frame.Box(side*1.299f,.209f,z,.019f,.036f,1.25f,.37f,15,1.21f);
    for(int m=0;m<3;m++)frame.Box(side*1.297f,.264f,z-.42f+m*.134f,.023f,.026f,.079f,.18f,9,.86f);
    frame.Box(x,1.369f,z-.469f,.741f,.03f,.019f,.28f,9,1.25f);
    frame.Box(x,.568f,z,.84f,.087f,.63f,.17f,22);
    frame.Box(x,1.35f,z-.235f,.51f,.39f,.14f,.11f,22);
    for(int j=-1;j<=1;j+=2){
     frame.Box(x+j*.42f,.74f,z-.14f,.103f,.43f,.532f,.27f,24);
     bars.Beam(new(x+j*.32f,.492f,z+.43f),new(x+j*.32f,.89f,z+.385f),.057f,.071f,.35f,24);
    }
    bars.Box(x,.89f,z+.383f,.736f,.124f,.128f,.168f,4);
    bars.Box(x,.948f,z+.34f,.39f,.014f,.027f,.28f,15,.82f);
   }
  }
  frame.Build("Open bucket seats",sled,glassCity);
  restraint=bars.Build("Safety bars",sled,glassCity).transform;
  RollerMotion();
 }
 void ThroughTower(float t,bool first){
  var origin=RunPoint(t,out _);
  var gate=Node("Miner transit aperture",platform).transform;
  gate.localPosition=origin;
  var forward=RunOrientation(t)*Vector3.forward;forward.y=0;
  gate.localRotation=Quaternion.LookRotation(forward);
  var b=new Workshop();
  float top=first?103:92,limit=first?9:15;
  // The centre stays empty. Each wing spans the entire height on either side of the track.
  for(int j=-1;j<=1;j+=2){
   b.Box(j*9.2f,top*.5f-58,0,6.2f,top+116,12,.197f,4);
   for(int i=-18;i<=15;i++){
    float h=i*6;
    b.Box(j*9.27f,h,0,6.45f,3.44f,12.5f,.31f,24);
    b.Box(j*9.27f,h+.41f,-6.28f,5.71f,.114f,.09f,.37f,i%4==0?9:15,1.05f);
   }
   b.Box(j*6.05f,0,0,.123f,2*limit,12,.21f,9,1.39f);
  }
  b.Box(0,(top+limit)*.5f,0,12.25f,top-limit,11.95f,.21f,4);
  b.Box(0,-limit-50,0,12.25f,100,11.95f,.21f,4);
  for(int i=0;i<9;i++){
   float z=-6+i*1.5f;
   for(int j=-1;j<=1;j+=2){
    b.Box(j*5.79f,0,z,.11f,limit*2,.14f,.33f,i%3==0?9:15,1.3f);
    b.Box(0,j*(limit-.1f),z,11.74f,.13f,.14f,.33f,15,1.43f);
   }
  }
  b.Build("Split mining core",gate,glassCity);
  if(first)identifier=Sign("MINER LINK",new(0,limit+1.36f,-6.2f),.87f,0,gate);
 }
 public Vector3 PassengerPoint(int n)=>sled.TransformPoint(RideSeat(n)-dock);
 void RollerMotion(){
  float t=Clamp(phase-193,0,30);
  sled.SetLocalPositionAndRotation(RunPoint(t,out _),RunOrientation(t));
  restraint.localPosition=up*(.37f*(1-SmoothStep(0,1,InverseLerp(191.99f,192.88f,phase)))+.37f*SmoothStep(0,1,InverseLerp(222.23f,223,phase)));
  RideSpeed=(RunPoint(t+.01f,out _)-RunPoint(t-.01f,out _)).magnitude*50;
  if(RideDocked){
   string label=BoardingRide?"BOARD NOW   /   E      "+CeilToInt(192-phase)+" s":InRun?"IN FLIGHT":"RETURN TO MERIDIAN";
   if(dispatch.text!=label)dispatch.text=label;
   if(current!=null&&current.towers.Length>0){
    var token=current.towers[0].id;
    if(!identifier.text.EndsWith(token.Substring(0,8)))identifier.text="MINER   /   "+token.Substring(0,8);
   }
  }
 }
}
