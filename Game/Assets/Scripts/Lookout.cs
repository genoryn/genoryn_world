using UnityEngine;
using static Workshop;
using static UnityEngine.Mathf;

public sealed partial class District{
 // Preserve the meeting, terrace and assembly addresses. Pair even/odd = port/starboard.
 public static bool IsPanorama(int n)=>n==108||n==109||n==126||n==127||n==144||n==145||n>=162&&n<=171;
 public static int ObservationSeat(bool upper,int place){
  if(place<2)return (upper?126:108)+place;
  if(place<4)return (upper?144:166)+place-2;
  return (upper?162:168)+place-4;
 }
 static string PanoramaLabel(int n){
  bool sky=Chair(n).y>2;
  int i=0;while(i<8&&ObservationSeat(sky,i)!=n)i++;
  return (sky?"Sky window  S":"Forward lounge  F")+(i+1).ToString("00");
 }
 static (Vector3 point,float yaw) OutlookPlace(int n){
  float side=n%2==0?-1:1;
  if(n==108||n==109||n==126||n==127)return (new Vector3(side*5.39f,n<110?0:Deck,40.69f),side*81);
  if(n==144||n==145||n==166||n==167)return (new Vector3(side*5.24f,n<166?Deck:0,42.65f),side*62);
  bool upper=n<166,outer=n==164||n==165||n==170||n==171;
  float z=upper?(outer?44.33f:44.96f):(outer?48.68f:49.76f);
  return(new Vector3(side*(outer?3.48f:1.77f),upper?Deck:0,z),side*(outer?33:13));
 }
 static float Rounded(float v,float power)=>Sign(v)*Pow(Abs(v),power);
 // One shared upholstered recliner. Local +Z is the view, the seat pan is at 48 cm.
 static Mesh ClubSeat(){
  var m=new Loft();
  const int pearl=27,hide=28;
  // Rounded superellipsoid cushions with a pressure crease along the edge.
  void Pad(Vector3 at,Vector3 r,float tilt,float curve,float light,int mat,float power=.56f,int flutes=0){
   Quaternion q=Quaternion.Euler(tilt,0,0);
   m.Grid(40,flutes>0?64:16,(u,v)=>{
    float a=PI*2*u,b=(v-.5f)*PI;
    float c=Rounded(Cos(b),power);
    float x=c*Rounded(Sin(a),power),y=Rounded(Sin(b),power),z=c*Rounded(Cos(a),power);
    float furrow=flutes==0?0:.012f*Pow(.5f+.5f*Cos(PI*(y+1)*flutes),7)*SmoothStep(0,1,Clamp01(z*2))*(1-Pow(x,4));
    return at+q*new Vector3(x*r.x,y*r.y,z*r.z+curve*x*x-furrow);
   },light,mat);
  }
  // Swept wraparound back shell, lower tips curl into the arms.
  Vector3 Back(float u,float v,float offset){
   float a=(u-.5f)*PI*1.053f;
   float wing=Pow(Abs(Sin(a)),5);
   float y=Lerp(.26f+.096f*wing,1.435f-.662f*wing,v);
   float w=.464f+.044f*Sin(v*PI)-.027f*v+offset;
   return new(w*Sin(a),y,-.009f-(.396f+offset)*Cos(a)-.145f*v+.102f*wing);
  }
  foreach(float offset in new[]{0f,-.041f})
   m.Grid(48,14,(u,v)=>Back(u,v,offset),offset==0?.91f:.17f,offset==0?pearl:hide);
  foreach(float v in new[]{0f,1f})m.Grid(48,2,(a,b)=>Back(a,v,-.041f*b),.7f,pearl);
  foreach(float u in new[]{0f,1f})m.Grid(2,14,(a,b)=>Back(u,b,-.041f*a),.6f,pearl);
  // Brushed spinal insert tapers into the pedestal, with fine stainless stripes.
  Vector3 Insert(float u,float v,float lift){
   float y=.055f+.739f*v;
   float half=.073f+.078f*Pow(v,3)+.023f*Pow(1-v,4);
   return Back(.5f+(u*2-1)*half,y,lift);
  }
  m.Grid(24,24,(u,v)=>Insert(u,v,.003f),.113f,hide);
  m.Grid(18,20,(u,v)=>Insert(.06f+.88f*u,v,.004f),.30f,24);
  m.Grid(16,12,(u,v)=>Insert(.11f+.78f*u,.545f+.42f*v,.006f),.087f,hide);
  for(int j=0;j<9;j++){
   float row=.14f+.039f*j;
   m.Grid(12,1,(u,v)=>Insert(.18f+.64f*u,row+.008f*v,.006f),.07f,hide);
  }
  m.Grid(22,1,(u,v)=>Insert(.21f+.58f*u,.94f+.009f*v,.007f),.15f,9,.63f);
  m.Grid(48,2,(u,v)=>Back(u,.834f+.093f*v,.002f),.08f,28);
  m.Grid(48,1,(u,v)=>Back(u,.869f+.015f*v,.004f),.14f,9,.74f);
  m.Grid(48,1,(u,v)=>Back(u,.116f+.012f*v,.003f),.14f,15,.48f);
  Pad(new(0,.303f,.031f),new(.44f,.083f,.417f),-3,0,.74f,pearl);
  Pad(new(0,.425f,.059f),new(.387f,.079f,.365f),-4,0,.24f,hide);
  Pad(new(0,.817f,-.266f),new(.36f,.384f,.096f),-10,.093f,.26f,hide,.61f,7);
  Pad(new(0,.574f,-.21f),new(.299f,.09f,.073f),-11,.044f,.22f,hide,.77f);
  Pad(new(0,1.257f,-.355f),new(.314f,.132f,.103f),-10,.068f,.22f,hide,.6f);
  for(int s=-1;s<=1;s+=2){
   Pad(new(s*.42f,.513f,.127f),new(.061f,.188f,.275f),-7,0,.92f,pearl);
   Pad(new(s*.418f,.7f,.122f),new(.079f,.042f,.302f),2,0,.19f,hide);
   Pad(new(s*.479f,.565f,.208f),new(.009f,.012f,.108f),7,0,.16f,15);
   Pad(new(s*.328f,.785f,-.147f),new(.06f,.282f,.083f),-11,0,.16f,hide,.72f);
  }
  return m.Bake("Meridian club • stitched graphite with ceramic shell");
 }
 void ObservationChairs(Transform t){
  var model=ClubSeat();var trim=new Workshop();
  RoundSalon(t,trim,model);RoundSalon(t,trim,model,true);ScreeningRoom(t,trim,model);
  for(int i=0;i<16;i++){
   int n=ObservationSeat(i>=8,i%8);
   var (p,angle)=OutlookPlace(n);
   var seat=Part("Panorama • "+n,model,skin,t);
   seat.transform.localPosition=p;seat.transform.localRotation=Quaternion.Euler(0,angle,0);
   int label=i%8+1;
   var tag=Sign((i>=8?"S":"F")+label.ToString("00"),new(0,1.003f,-.511f),.071f,0,seat.transform);
   tag.transform.localRotation=Quaternion.Euler(-7,0,0);
   PanoramaInlay(trim,p,angle);
   trim.Disk(p+up*.013f,.62f,.59f,.009f,.015f,7);
   trim.Disk(p+up*.022f,.396f,.326f,.054f,.32f,24);
   trim.Disk(p+up*.076f,.218f,.14f,.176f,.18f,4);
   trim.Ring(p+up*.038f,.376f,.015f,.016f,.06f,9,.82f,48);
   trim.Ring(p+up*.025f,.581f,.014f,.009f,.06f,15,.34f,64);
  }
  SalonRose(trim,0,45.39f,1.35f);
  SalonRose(trim,Deck,41.66f,1.26f);
  trim.Build("Forward lounge • satin plinths",t);
 }
}
