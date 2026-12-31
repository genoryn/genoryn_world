using UnityEngine;
using static UnityEngine.Mathf;
using static Workshop;
using static Fittings;

public sealed partial class District {
 public const float RoundZ=-41.7f;
 public static bool IsRound(int n)=>n>=172&&n<=191;
 static readonly Vector3 RoundCentre=new(0,0,RoundZ);
 static float RoundAngle(int n)=>36*((n-172)%10+.5f);
 static Vector3 RoundPosition(int n)=>roundPlaces[(n-172)%10]+up*(n>=182?Deck:0);
 static readonly Vector3[] roundPlaces=RoundLayout();
 static Vector3[] RoundLayout(){
  var q=new Vector3[10];
  for(int i=0;i<10;i++)q[i]=new Vector3(0,0,RoundZ)+Quaternion.Euler(0,RoundAngle(172+i),0)*Vector3.forward*2.69f;
  return q;
 }
 public static bool RowSeat(int n)=>n>=1&&n<=100||IsCinema(n);
 public static Vector3 Landing(int n)=>Chair(n)+Vector3.forward*(IsCinema(n)?.89f:.704f);
 public static float SeatDuration(int n)=>IsRide(n)?1.46f:IsRound(n)?1.32f:RowSeat(n)?.99f:.74f;
 public static float Lowering(int n,float progress)=>InverseLerp(IsRide(n)?.52f:IsRound(n)?.48f:RowSeat(n)?.31f:.08f,1,progress);
 public const float StepIn=.416f;
 public static Vector3 SeatPath(int n,Vector3 approach,float progress){
  Vector3 seat=Chair(n);
  if(IsRide(n)){
   // Match the row, step over the retracted sill, then lower vertically.
   // The reverse uses exactly the same route, including on automatic unload.
   float align=SmoothStep(0,1,progress/.28f);
   Vector3 exit=RampExit(n);
   Vector3 start=Vector3.Lerp(approach,exit,align);
   float cross=SmoothStep(0,1,InverseLerp(.21f,.625f,progress));
   float rise=SmoothStep(0,1,InverseLerp(.19f,.515f,progress));
   float weight=SmoothStep(0,1,Lowering(n,progress));
   // Enter the footwell in front of the cushion. Move the hips back on
   // contact, leaving both ankles planted instead of pulling them backwards.
   return Vector3.Lerp(start,seat,cross)+Vector3.up*(rise*(LiftOf(n)+Footwell*(1-weight)))
       +Vector3.forward*(StepIn*SmoothStep(0,1,InverseLerp(.03f,.33f,progress))*(1-weight));
  }
  if(RowSeat(n)){
   // Knees extend over the front cushion before the feet step clear.
   float k=SmoothStep(0,1,InverseLerp(.24f,.89f,progress));
   float approachK=SmoothStep(0,1,progress/.28f);
   var entryPoint=Vector3.Lerp(approach,Landing(n),approachK);
   return Vector3.Lerp(entryPoint,seat,k);
  }
  if(!IsRound(n))return Vector3.Lerp(approach,seat,SmoothStep(0,1,progress));
  // Walk around the seat back via the gap between two armchairs before sitting.
  Quaternion q=Quaternion.Euler(0,Facing(n),0);
  Vector3 entry=Quaternion.Inverse(q)*(approach-seat);
  float side=entry.x<0?-1:1;
  Vector3 aisle=new(.91f*side,0,Min(-.55f,entry.z));
  Vector3 gap=new(.774f*side,0,.303f);
  if(Abs(entry.x)>.67f&&entry.z>-.55f)aisle=entry;
  Vector3 pos;
  if(progress<.28f)pos=Vector3.Lerp(entry,aisle,SmoothStep(0,1,progress/.28f));
  else if(progress<.54f)pos=Vector3.Lerp(aisle,gap,SmoothStep(0,1,(progress-.28f)/.26f));
  else pos=Vector3.Lerp(gap,Vector3.zero,SmoothStep(0,1,(progress-.54f)/.46f));
  return seat+q*pos;
 }
 void RoundSalon(Transform root,Workshop b,Mesh model,bool upper=false){
  float elevation=upper?Deck:0;var c=RoundCentre+up*elevation;
  // Floating black glass, concentric satin rims and a fluted pedestal.
  b.Disk(c+up*.003f,3.61f,3.6f,.013f,.19f,22,0,96);
  foreach(float r in new[]{3.58f,3.46f,2.04f})b.Ring(c+up*.018f,r,.015f,.009f,.34f,15,r>3.5f?.42f:.11f);
  b.Disk(c+up*.018f,1.31f,1.14f,.089f,.29f,24);
  b.Disk(c+up*.107f,1.08f,.81f,.517f,.11f,4);
  b.Disk(c+up*.624f,1.57f,1.95f,.088f,.47f,24,0,96);
  b.Disk(c+up*.712f,1.95f,1.95f,.056f,.2f,4,0,96);
  b.Disk(c+up*.768f,1.946f,1.93f,.024f,.26f,29,0,96);
  b.Ring(c+up*.726f,1.951f,.014f,.011f,.27f,9,.71f);
  b.Ring(c+up*.794f,1.878f,.009f,.004f,.32f,15,.32f);
  for(int i=0;i<60;i++){
   var dir=Quaternion.Euler(0,i*6,0)*Vector3.forward;
   b.Beam(c+up*.112f+dir*1.085f,c+up*.624f+dir*.817f,.019f,.014f,.33f,24);
   var start=c+dir*1.05f+up*.795f;
   b.Beam(start,start+dir*(i%5==0?.103f:.039f),.012f,.005f,.3f,i%5==0?9:15,.5f);
  }
  b.Disk(c+up*.795f,.69f,.679f,.04f,.2f,4);
  // A miniature orrery under the suspended ring light.
  for(int k=0;k<3;k++){
   float r=.33f+k*.145f;
   Vector3 Orb(int j){
    float a=j*PI/32;
    return c+up*1.015f+new Vector3(r*Sin(a),.157f*Cos(a+k*2),r*Cos(a));
   }
   for(int j=0;j<64;j++)b.Beam(Orb(j),Orb(j+1),.009f,.009f,.36f,k==1?9:15,.86f);
   var p=Orb(k*17);
   b.Disk(p-up*.023f,.03f,.03f,.046f,.24f,15,1.24f,12);
  }
  for(int i=0;i<10;i++){
   int n=(upper?182:172)+i;var p=Chair(n);
   var seat=Part("Salon • "+(i+1),model,skin,root);
   var q=Quaternion.Euler(0,Facing(n),0);
   seat.transform.SetLocalPositionAndRotation(p,q);
   b.Disk(p+up*.02f,.46f,.384f,.052f,.27f,24);
   b.Disk(p+up*.072f,.25f,.14f,.19f,.25f,4);
   b.Ring(p+up*.059f,.422f,.019f,.012f,.18f,9,.51f,40);
   var v=(p-c).normalized;
   var pad=c+v*1.58f+up*.8f;
   b.Box(pad.x,pad.y,pad.z,.584f,.013f,.342f,.16f,25,0,RoundAngle(n)*Deg2Rad);
   var key=pad-v*.19f;
   b.Box(key.x,key.y,key.z,.095f,.008f,.013f,.16f,15,.47f,RoundAngle(n)*Deg2Rad);
   var cup=pad+Vector3.Cross(up,v)*.412f;
   b.Disk(cup,.087f,.087f,.009f,.28f,24,0,24);
   b.Disk(cup+up*.008f,.052f,.071f,.118f,.46f,24,0,24);
   b.Disk(cup+up*.127f,.063f,.063f,.002f,.05f,7,0,24);
   if(i%2==0)b.Beam(c+v*1.564f+up*3.067f,c+v*1.564f+up*3.99f,.018f,.018f,.28f,24);
  }
  foreach(float r in new[]{1.56f,1.409f,.82f}){
   var pos=c+up*(2.77f+r*.158f);
   b.Ring(pos,r,.066f,.086f,.27f,4);
   b.Ring(pos-up*.046f,r,.049f,.014f,.38f,15,1.19f);
  }
  b.Box(0,3.46f+elevation,-36.47f,4.38f,.478f,.087f,.12f,4);
  Sign(upper?"SKY COUNCIL    /    10":"AFT SALON     /     10",new(0,3.46f+elevation,-36.408f),.213f,180,root);
 }
 // Four distinct work tables plus two recording booths. Decorations stay within
 // the existing collision footprints so the usable aisles stay unobstructed.
 void FitSuite(Transform root,Workshop b,Suite r){
  var c=r.Table;
  bool market=r.title=="MARKETING",ops=r.title=="OPERATIONS",community=r.title=="COMMUNITY";
  bool sound=r.title=="STUDIO  01";
  int s=r.side;
  void Halo(Vector3 a,float radius,float elevation,int material,float bright){
   b.Ring(a+up*elevation,radius,.044f,.056f,.26f,4,0,52);
   b.Ring(a+up*(elevation-.032f),radius,.027f,.011f,.17f,material,bright,52);
   for(int i=-1;i<=1;i+=2)b.Beam(a+new Vector3(radius*i,elevation,0),a+new Vector3(radius*i,3.95f,0),.012f,.012f,.32f,24);
  }
  if(community||!r.Four){
   float radius=community?.85f:.53f;
   b.Disk(c,.34f,.205f,.091f,.31f,24);
   b.Disk(c+up*.091f,.17f,.128f,.572f,.24f,4);
   b.Disk(c+up*.663f,radius*.67f,radius,.081f,.24f,24);
   b.Disk(c+up*.744f,radius,radius,.021f,community?.51f:.22f,community?29:2);
   b.Ring(c+up*.741f,radius,.011f,.013f,.24f,9,.65f,60);
   if(community){
    for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
     Vector3 p=c+new Vector3(.433f*i,.766f,.447f*j);
     b.Disk(p,.078f,.079f,.014f,.27f,4,0,20);
     b.Disk(p+up*.015f,.047f,.058f,.107f,.48f,24,0,20);
    }
    Halo(c,.91f,2.69f,15,.87f);Halo(c,.65f,2.49f,15,.62f);
   }else if(sound){
    for(int i=-1;i<=1;i+=2){
     var q=c+new Vector3(.345f*i,.769f,.153f*i);
     b.Disk(q,.09f,.085f,.017f,.3f,4);
     b.Beam(q,q+up*.365f,.025f,.025f,.36f,24);
     b.Beam(q+up*.365f,q+up*.31f+Vector3.forward*(i*.154f),.063f,.059f,.15f,4);
     b.Ring(q+up*.25f,.019f,.009f,.012f,.22f,9,.96f,16);
    }
    for(int i=0;i<9;i++)b.Box(c.x-.98f+i*.245f,7.61f,c.z,.113f,.25f,3.44f,.23f,25);
    Halo(c,.441f,2.72f,9,.48f);
   }else{
    for(int j=0;j<5;j++)Halo(c+Vector3.forward*(j-2)*.58f,.224f,2.61f+.23f*Cos(j*1.6f),15,.61f);
   }
  }else{
   int surface=market?29:ops?2:4;
   for(int j=-1;j<=1;j+=2){
    b.Box(c.x+.68f*j,c.y+.363f,c.z,.081f,.716f,.88f,.3f,24);
    b.Box(c.x+.68f*j,c.y+.051f,c.z,.18f,.08f,.97f,.2f,4);
   }
   b.Box(c.x,c.y+.711f,c.z,1.98f,.078f,1.302f,.22f,4);
   b.Box(c.x,c.y+.758f,c.z,1.96f,.016f,1.28f,market?.528f:.175f,surface);
   for(int j=-1;j<=1;j+=2){
    b.Box(c.x,c.y+.72f,c.z+.655f*j,1.953f,.012f,.009f,.21f,ops?9:15,.84f);
    b.Box(c.x+.61f*j,c.y+.769f,c.z,.427f,.013f,.533f,.16f,market?25:2);
   }
   Coffee(b,c+new Vector3(.678f,.767f,-.435f),1);
   if(!ops)Folio(b,c+new Vector3(-.611f,.776f,-.014f),-1);
   Flask(b,c+new Vector3(-.774f,.767f,.42f));
   if(market)Halo(c,.88f,2.53f,15,1.21f);
   else for(int j=-2;j<=2;j++){
    var q=c+new Vector3(0,2.785f+.104f*Abs(j),j*.491f);
    b.Box(q.x,q.y,q.z,2.31f,.105f,.116f,.19f,4);
    b.Box(q.x,q.y-.057f,q.z,2.18f,.013f,.074f,.17f,ops&&j==0?9:15,.77f);
    for(int k=-1;k<=1;k+=2)b.Box(q.x+k,.5f*(q.y+8.37f),q.z,.019f,8.37f-q.y,.019f,.17f,4);
   }
  }
  Laptop(root,c+up*.77f,180);
  // The art wall is on a partition, leaving the outside window unobstructed.
  float wall=c.z+3.754f;
  b.Box(c.x,6.3f,wall,2.977f,2.44f,.125f,.19f,4);
  b.Box(c.x,6.3f,wall-.074f,2.856f,2.335f,.024f,.14f,7);
  Sign(r.title+"    /    "+(r.Four?"04":"02"),new(c.x,7.248f,wall-.123f),.148f,0,root);
  b.Box(c.x,5.315f,wall-.116f,2.536f,.014f,.016f,.2f,15,.69f);
  void Stroke(float x,float y,float u,float v,int mat=15,float w=.017f,float bright=.84f){
   var pos=new Vector3(c.x,6.236f,wall-.109f);
   b.Beam(pos+new Vector3(x,y,0),pos+new Vector3(u,v,0),w,w,.23f,mat,bright);
  }
  if(market||community||!r.Four&&!sound){
   int loops=market?4:community?3:8;
   for(int j=0;j<loops;j++){
    float x=market?0:community?(j-1)*.5f:(j-3.5f)*.214f;
    float a=market?.27f+j*.138f:community?.514f:.391f;
    float y=market?0:community?.127f*(1-j%2*2):.214f*Sin(j*.81f);
    for(int i=0;i<60;i++){
     float f=i*PI/30,g=(i+1)*PI/30;
     if(market&&i<4+j*4)continue;
     Stroke(x+a*Cos(f),y+a*Sin(f),x+a*Cos(g),y+a*Sin(g),j==1?9:15,market?.042f:.015f);
    }
   }
  }else if(ops||sound){
   for(int j=0;j<49;j++){
    float x=-1.192f+j*.0495f;
    float a=.057f+Abs(Sin(j*.93f)*Cos(j*.215f))*.625f;
    if(ops){Stroke(x,-.62f,x,-.62f+a*.84f,15,.024f,.59f);if(j>0)Stroke(x-.0495f,.28f+.19f*Sin((j-1)*.35f),x,.28f+.19f*Sin(j*.35f),9,.021f);}
    else Stroke(x,-a,x,a,j%4==0?9:15,.019f);
   }
  }else for(int i=0;i<8;i++){
   float x=(i-3.5f)*.17f,y=(i-3.5f)*.073f;
   Stroke(x-.34f,y-.35f,x+.34f,y-.35f,15);Stroke(x+.34f,y-.35f,x+.34f,y+.35f,9);
   Stroke(x+.34f,y+.35f,x-.34f,y+.35f,15);Stroke(x-.34f,y+.35f,x-.34f,y-.35f,15);
  }
 }
}
