using UnityEngine;
using static UnityEngine.Mathf;
using static AeroMesh;

public sealed partial class District {
 readonly Transform[] cars=new Transform[5],lapBars=new Transform[5];
 Material metal;
 const float Riser=.158f;
 public static float LiftOf(int n)=>IsRide(n)?((n-200)/2)*Riser:0;
 public Quaternion CarAttitude(int n)=>cars[(n-200)/2].rotation;
 public Vector3 PassengerPoint(int n)=>cars[(n-200)/2].TransformPoint(new Vector3(n%2==0?-.62f:.62f,LiftOf(n),0));
 // A single continuous fairing with a rounded plan view, rolled shoulders,
 // inset lamp ribbon and a lower splitter following the same perimeter.
 static void Fairing(AeroMesh b,float h,bool rear){
  float side=rear?-1:1,z0=rear?.47f:.52f,reach=rear?.62f:.594f;
  Vector3 Arch(float a,float k,float offset=0){
   float z=Sin(a);
   float profile=Max(0,1-k*k);
   float radius=Pow(profile,.37f);
   float x=Cos(a);
   float nz=Mathf.Sign(z)*Pow(Abs(z),.76f);
   float nx=Mathf.Sign(x)*Pow(Abs(x),.76f);
   return new((radius*1.272f+offset)*nx,h+.439f+.304f*k-.136f*nz*radius+.047f*x*x*radius,side*(z0+(reach*radius+offset)*nz));
  }
  b.Sweep(Alloy,36,80,(t,a)=>Arch(a,Sin((t-.5f)*PI)));
  void Strip(int mat,float y,float width,float rise,float u0,float u1){
   b.Sweep(mat,56,10,(t,v)=>{
    float a=Lerp(u0,u1,t);
    float taper=.1f+.9f*Pow(Clamp01(Sin(PI*t)),.29f);
    float k=y+width*Sin(v)*taper+.051f*Cos(a*2);
    return Arch(a,k,rise+width*.16f*Cos(v)*taper);
   });
  }
  Strip(Carbon,-.03f,.343f,.008f,-.31f,PI+.31f);
  Strip(Steel,-.39f,.055f,.021f,-.13f,PI+.13f);
  Strip(Carbon,-.67f,.14f,.039f,-.21f,PI+.21f);
  Strip(rear?Red:Line,-.625f,.032f,.052f,0,PI);
  Strip(rear?Red:Line,.065f,.038f,.028f,.13f,PI-.13f);
  for(int j=-1;j<=1;j+=2){
   float a=j>0?.065f:PI-.86f;
   Strip(rear?Red:White,.157f,.058f,.032f,a,a+.795f);
   Strip(rear?Red:White,-.115f,.035f,.037f,a+.08f,a+.715f);
   for(int k=0;k<7;k++){
    float alpha=.162f+k*.081f;
    float angle=j==1?alpha:PI-alpha;
    b.Tube(Steel,8,.011f,t=>Arch(angle+.025f*t*j,Lerp(-.29f,-.16f,t),.024f),8);
   }
   // Two swept ridges frame the recessed composite top panel.
   b.Tube(Carbon,28,.043f,t=>new(j*(.99f-.643f*t),h+.822f-.297f*t*t,.002f+side*.923f*t));
   b.Tube(Steel,28,.016f,t=>new(j*(.983f-.643f*t),h+.856f-.297f*t*t,.002f+side*.923f*t));
  }
  b.Pod(Glass,new(0,h+.706f,side*.349f),new(.973f,.123f,.487f),.84f,-.74f,24,44);
  if(!rear){
   // One low swept instrument brow, with a narrow milled edge. Its highest
   // point is well below the eye even at the most forward passenger position.
   Vector3 Brow(float a,float b,float k){
    float x=2*a-1;
    float r=Sqrt(Max(.00001f,1-Pow(x,4)));
    return new(1.128f*x,.718f-.099f*x*x+.244f*Sin(b)*r,
     .558f-.347f*x*x+.338f*Cos(b)*r-.087f*Sin(b)*r+k);
   }
   b.Sweep(Glass,64,36,(u,v)=>Brow(u,v,0));
   b.Tube(Steel,74,.013f,u=>Brow(u,1.47f,.003f));
   b.Tube(Line,74,.006f,u=>Brow(.025f+.95f*u,1.26f,.005f));
   b.Tube(Carbon,64,.018f,u=>Brow(u,.51f,.009f));
   b.Tube(Alloy,64,.013f,u=>Brow(u,.18f,.012f));
   for(int j=-1;j<=1;j+=2){
    for(int m=0;m<8;m++){
     float x=.585f+.037f*m;
     b.Rod(Carbon,new(j*x,.62f,.934f-x*x*.163f),new(j*(x+.014f),.682f,.878f-x*x*.174f),.012f);
    }
   }
  }
  b.Pod(Carbon,new(0,h+.327f,side*1.119f),new(.167f,.111f,.024f),1,0,16,28);
  b.Tube(White,34,.009f,u=>{
   float a=.2f+u*5.41f;
   return new(-side*.064f*Cos(a),h+.327f+.064f*Sin(a),side*1.17f);
  });
  b.Rod(White,new(-side*.012f,h+.336f,side*1.17f),new(-side*.068f,h+.336f,side*1.17f),.009f);
 }
 static void Bucket(AeroMesh b,AeroMesh yoke,float x,float h){
  Vector3 P(float a,float y,float z)=>new(x+a,y+h,z);
  b.Pod(Carbon,P(0,.323f,-.066f),new(.476f,.216f,.49f),.55f);
  b.Pod(Hide,P(0,.507f,.036f),new(.393f,.089f,.378f),.64f);
  b.Pod(Alloy,P(0,.789f,-.359f),new(.437f,.341f,.106f),.63f,-.28f);
  b.Pod(Carbon,P(0,.81f,-.387f),new(.36f,.288f,.112f),.75f,-.28f);
  b.Pod(Hide,P(0,.824f,-.251f),new(.326f,.283f,.091f),.76f,-.28f);
  for(int k=0;k<5;k++){
   b.Pod(Hide,P(0,.625f+k*.09f,-.104f-.025f*k),new(.273f,.046f,.035f),.77f,-.22f,9,16);
  }
  foreach(int j in new[]{-1,1}){
   b.Pod(Hide,P(.324f*j,.771f,-.14f),new(.114f,.29f,.16f),.86f,-.52f);
   b.Pod(Hide,P(.361f*j,.574f,.121f),new(.085f,.101f,.301f));
   b.Tube(Steel,24,.028f,u=>P(j*(.361f+.064f*Sin(u*PI)),.61f+u*.413f,-.34f-.092f*u),12);
   b.Tube(Line,20,.011f,u=>P(j*(.361f+.064f*Sin(u*PI)),.61f+u*.413f,-.37f-.092f*u));
   b.Rod(Steel,P(.345f*j,.476f,.178f),P(.432f*j,.476f,.178f),.077f,20);
   b.Rod(Brass,P(.435f*j,.476f,.178f),P(.459f*j,.476f,.178f),.038f);
   // Hinge at the hip. The bar folds forward onto the leg apron when open.
   Vector3 H(float w,float y,float z)=>new(x+j*w,y,z);
   yoke.Tube(Steel,16,.024f,t=>H(.383f-.076f*t,.292f*t,.245f*t*t));
   yoke.Tube(Rubber,16,.031f,t=>H(.245f+.019f*Sin(PI*t),.278f+.117f*Sin(PI*t),.24f-.164f*t));
   yoke.Rod(Alloy,H(.205f,.281f,.212f),H(.278f,.281f,.212f),.041f);
  }
  yoke.Pod(Hide,new(x,.284f,.231f),new(.359f,.052f,.081f),.61f);
  yoke.Pod(Steel,new(x,.32f,.239f),new(.098f,.025f,.056f),.54f);
  yoke.Rod(Line,new(x-.047f,.343f,.218f),new(x+.047f,.343f,.218f),.007f);
  b.Tube(Line,28,.009f,u=>P((u-.5f)*.58f,1.003f-.085f*Pow(2*u-1,2),-.536f+.054f*Pow(2*u-1,2)));
 }
 void BuildCars(){
  sled=Workshop.Node("Gravity Run • articulated train",platform).transform;
  for(int row=0;row<5;row++){
   float h=row*Riser;
   var b=new AeroMesh();var yoke=new AeroMesh();
   var car=cars[row]=Workshop.Node("Bogie 0"+(row+1),sled).transform;
   b.Pod(Carbon,new(0,h*.5f+.043f,0),new(1.286f,.141f+h*.5f,.733f),.47f,0,18,36);
   b.Pod(Steel,new(0,.097f+h,0),new(1.261f,.052f,.698f),.41f);
   b.Pod(Rubber,new(0,.134f+h,0),new(1.159f,.032f,.64f),.51f);
   for(int side=-1;side<=1;side+=2){
    float x=1.144f*side;
    Bucket(b,yoke,.62f*side,h);
    b.Pod(Alloy,new(x,h+.382f,-.047f),new(.184f,.335f,.642f),.78f,-.31f,22,32);
    b.Pod(Glass,new(x+side*.125f,h+.382f,-.04f),new(.068f,.153f,.472f),.77f,-.29f);
    b.Tube(Line,32,.013f,u=>new(side*(1.293f+.052f*Sin(PI*u)),h+.455f-.168f*u,.464f-u*.994f));
    b.Tube(Steel,32,.027f,u=>new(side*(1.184f+.061f*Sin(PI*u)),h+.674f-.39f*u*u,-.378f+u*.92f));
    b.Rod(White,new(side*1.27f,h+.155f,-.356f),new(side*1.27f,h+.155f,.356f),.012f);
    for(int k=-1;k<=1;k+=2){
     float z=.39f*k;
     b.Rod(Rubber,new(side*.677f,-.154f,z),new(side*.92f,-.154f,z),.124f,22);
     b.Rod(Alloy,new(side*.918f,-.154f,z),new(side*.952f,-.154f,z),.092f,18);
     b.Rod(Brass,new(side*.952f,-.154f,z),new(side*.971f,-.154f,z),.041f,14);
     b.Rod(Steel,new(side*.734f,-.532f,z),new(side*.921f,-.532f,z),.095f,16);
     b.Rod(Carbon,new(side*1.015f,-.015f,z),new(side*.988f,-.522f,z),.082f);
    }
   }
   for(int j=-1;j<=1;j+=2){
    var number=Workshop.Sign("0"+(row+1),new(1.352f*j,h+.379f,-.095f),.087f,-90*j,car);
    number.gameObject.layer=14;
   }
   if(row==0||row==4)Fairing(b,h,row==4);
   b.Finish("GR / formed titanium",car,metal);
   lapBars[row]=yoke.Finish("Twin ratchet • lap restraints",car,metal).transform;
   lapBars[row].localPosition=new(0,h+.476f,.178f);
  }
 }
}
