using UnityEngine;
using static UnityEngine.Mathf;
using static Workshop;

public sealed partial class District {
 const float SummitX=332;
 public bool RideDocked=>phase>162&&phase<266;
 public bool BoardingRide=>RideDocked&&phase<192;
 public bool InRun=>phase>=193&&phase<253;
 public bool Stopped=>phase>=160&&phase<270||phase>=510;
 public static bool IsRide(int n)=>n>=200&&n<=209;
 public static Vector3 RideSeat(int n)=>new(18.3f+(n%2==0?-.62f:.62f),Deck,-12-1.5f*((n-200)/2));
 public static Vector3 RampExit(int n)=>new(18.3f+(n%2==0?-1.94f:1.94f),Deck,RideSeat(n).z);
 public float RideSpeed{get;private set;}
 public Transform sled;
 Transform platform;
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
  (24.1f,new(80,-61,-7),new(-25,-13,22),-62),
  (25.7f,new(79,-68,54),new(27,14,44),-55),
  (27.6f,new(143,14,111),new(32,57,20),37),
  (29.3f,new(187,106,122),new(15,46,18),53),
  (31,new(192,145,160),new(0,0,64.627f),-49),
  (31.583f,new(201.646f,143.896f,196),new(32.314f,-3.731f,55.969f),-49.239f),
  (32.167f,new(228,140.711f,222.354f),new(55.969f,-7.137f,32.314f),-49.938f),
  (32.75f,new(264,135.633f,232),new(64.627f,-10.219f,0),-51.05f),
  (33.333f,new(300,128.852f,222.354f),new(55.969f,-12.976f,-32.314f),-52.5f),
  (33.917f,new(326.354f,120.557f,196),new(32.314f,-15.409f,-55.969f),-54.188f),
  (34.5f,new(336,110.938f,160),new(0,-17.518f,-64.627f),-56),
  (35.083f,new(326.354f,100.183f,124),new(-32.314f,-19.302f,-55.969f),-57.812f),
  (35.667f,new(300,88.481f,97.646f),new(-55.969f,-20.762f,-32.314f),-59.5f),
  (36.25f,new(264,76.023f,88),new(-64.627f,-21.897f,0),-60.95f),
  (36.833f,new(228,62.998f,97.646f),new(-55.969f,-22.708f,32.314f),-62.062f),
  (37.417f,new(201.646f,49.593f,124),new(-32.314f,-23.195f,55.969f),-62.761f),
  (38,new(192,36,160),new(0,-23.357f,64.627f),-63),
  (38.583f,new(201.646f,22.407f,196),new(32.314f,-23.195f,55.969f),-62.761f),
  (39.167f,new(228,9.002f,222.354f),new(55.969f,-22.708f,32.314f),-62.062f),
  (39.75f,new(264,-4.023f,232),new(64.627f,-21.897f,0),-60.95f),
  (40.333f,new(300,-16.481f,222.354f),new(55.969f,-20.762f,-32.314f),-59.5f),
  (40.917f,new(326.354f,-28.183f,196),new(32.314f,-19.302f,-55.969f),-57.812f),
  (41.5f,new(336,-38.938f,160),new(0,-17.518f,-64.627f),-56),
  (42.083f,new(326.354f,-48.557f,124),new(-32.314f,-15.409f,-55.969f),-54.188f),
  (42.667f,new(300,-56.852f,97.646f),new(-55.969f,-12.976f,-32.314f),-52.5f),
  (43.25f,new(264,-63.633f,88),new(-64.627f,-10.219f,0),-51.05f),
  (43.833f,new(228,-68.711f,97.646f),new(-55.969f,-7.137f,32.314f),-36),
  (44.417f,new(201.646f,-71.896f,124),new(-32.314f,-3.731f,55.969f),9),
  (45,new(192,-73,160),new(0,0,64.627f),49),
  (47,new(134,-58,218),new(-47,12,-13),61),
  (49,new(81,-38,144),new(6,17,-46),31),
  (51.5f,new(128,48,37),new(15,11,-39),2),
  (53,new(133,11,-23),new(-10,-36,-32),48),
  (54.5f,new(99,9,-65),new(-31,18,-26),43),
  (56.45f,new(38,24,-78),new(-24,-7,18),36),
  (58.35f,new(18.3f,4.4f,-34),new(0,0,19),0),
  (60,dock,Vector3.zero,0)
 };
 public static Vector3 RunPoint(float t,out float bank){
  t=Clamp(t,0,60);int k=0;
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
  if(at.x< -30||Abs(at.z)>259)return false;
  Vector3 p=new(SummitX-at.x,0,-at.z);
  for(int k=0;k<=300;k++){
   var d=RunPoint(.2f*k,out _)-p;
   if(d.x*d.x+d.z*d.z<22*22)return true;
  }
  return false;
 }
 void GravityWorks(){
  platform=Node("Gravity Run • Summit terminal",outside).transform;
  platform.SetLocalPositionAndRotation(TrackPoint(GravityStop),Heading(GravityStop));
  var pad=new Workshop();
  // Recess the wheel channel. Only the two pedestrian crossing plates
  // bridge the rails at the ends of the loading bay.
  var wet=new Workshop();
  void Apron(float a,float b,float z,float len){
   pad.Box((a+b)*.5f,4.159f,z,b-a,.47f,len,.081f,4);
   wet.Quad(new(a,4.4f,z-len*.5f),new(a,4.4f,z+len*.5f),new(b,4.4f,z+len*.5f),new(b,4.4f,z-len*.5f),.12f);
  }
  Apron(7.35f,16.89f,-15,15.5f);Apron(19.71f,23.19f,-15,15.5f);
  pad.Box(18.3f,3.1f,-15,2.82f,.12f,15.5f,.051f,4);
  for(int i=-1;i<=1;i+=2){
   float z=-15+5.55f*i;
   pad.Box(18.3f,4.368f,z,2.824f,.055f,2.47f,.092f,4);
   for(int k=-8;k<=8;k++)pad.Box(18.3f,4.396f,z+k*.141f,2.819f,.01f,.022f,.17f,24);
   pad.Box(18.3f+i*1.425f,4.27f,-15,.052f,.27f,15.5f,.24f,24);
   pad.Box(18.3f+i*1.399f,4.318f,-15,.015f,.042f,15.5f,.39f,9,1.13f);
  }
  wet.Build("Rain • platform",platform,Workshop.pavement);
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
   pad.Box(15.45f,6.22f,-15+i*5.38f,.138f,3.64f,.138f,.31f,24);
   pad.Box(15.37f,6.22f,-15+i*5.38f,.02f,3.59f,.041f,.32f,8,1.25f);
  }
  pad.Box(23,5.49f,-15,.07f,.09f,15.24f,.29f,15,.83f);
  pad.Box(15.45f,7.59f,-15,.2f,1.09f,10.91f,.087f,4);
  Sign("GRAVITY RUN    /    10",new(15.32f,7.755f,-15),.31f,90,platform);
  dispatch=Sign("BOARDING",new(15.32f,7.328f,-15),.166f,90,platform);
  for(int k=0;k<10;k++){
   var p=RideSeat(k+200);
   float x=18.3f+Sign(p.x-18.3f)*2.02f;
   pad.Box(x,4.41f,p.z,.39f,.012f,.051f,.25f,15,.92f);
  }
  for(int i=-7;i<=7;i++){
   float z=-15+i;
   pad.Box(12.12f,4.401f,z,9.51f,.009f,.014f,.027f,4);
   for(int j=0;j<14;j++){
    float x=8.6f+j;
    if(Abs(x-18.3f)<1.41f)continue;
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
  Railway();
  ThroughTower(12.45f,true);ThroughTower(20.65f,false);
  BuildCars();BuildInduction();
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
 void RollerMotion(){
  float t=Clamp(phase-193,0,60);
  AlignCars(t);
  RideSpeed=(RunPoint(t+.01f,out _)-RunPoint(t-.01f,out _)).magnitude*50;
  InductionMotion(t);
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
