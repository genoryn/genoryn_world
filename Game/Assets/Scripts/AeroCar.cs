using UnityEngine;
using static UnityEngine.Mathf;
using static AeroMesh;

public sealed partial class District {
 readonly Transform[] cars=new Transform[5],lapBars=new Transform[5];
 Material metal;
 const float Riser=.158f;
 public static float LiftOf(int n)=>IsRide(n)?((n-200)/2)*Riser:0;
 public Quaternion CarAttitude(int n)=>cars[(n-200)/2].rotation;
 public Vector3 PassengerPoint(int n)=>cars[(n-200)/2].TransformPoint(new Vector3(n%2==0?-.62f:.62f,LiftOf(n)-CushionDrop(n),0));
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
 // The two buckets on each bogie share the shell mesh, never the suspension.
 readonly Transform[] cushions=new Transform[10];
 readonly float[] depression=new float[10],springVelocity=new float[10],heave=new float[5];
 public float CushionDrop(int n)=>depression[n-200];
 public void SetRideLoad(System.Collections.Generic.HashSet<int> occupied,int own,float seated){
  if(!cushions[0]||phase<160||phase>270)return;
  float dt=Min(.05f,Time.deltaTime);
  if(dt<=0)return;
  for(int j=0;j<5;j++){
   // Sample the vertical load in each car's banked frame. Limit suspension
   // travel and filter changes of curvature between adjacent spline segments.
   float t=TrackTime(TickDistance(Clamp(phase-193,0,60))+3-1.5f*j);
   float load=0;
   if(InRun&&t>.14f&&t<59.86f){
    var a=(RunPoint(t+.12f,out _)+RunPoint(t-.12f,out _)-2*RunPoint(t,out _))/.0144f;
    load=Clamp(Vector3.Dot(a,RunOrientation(t)*Vector3.up)/48,-1,1);
   }
   heave[j]=Lerp(heave[j],load,1-Exp(-12*dt));
   for(int k=2*j;k<2*j+2;k++){
    int n=k+200;
    float weight=n==own?SmoothStep(0,1,InverseLerp(.48f,.85f,seated)):occupied.Contains(n)?1:0;
    float target=weight*(.036f+.018f*heave[j]);
    depression[k]=SmoothDamp(depression[k],target,ref springVelocity[k],.115f,.56f,dt);
    var pad=cushions[k];
    // The foam compresses against a fixed seat pan and widens slightly under load.
    float squeeze=depression[k]/.153f;
    pad.localScale=new(1+.028f*squeeze,1-squeeze,1+.016f*squeeze);
   }
  }
 }
 static void Bucket(AeroMesh b,AeroMesh yoke,AeroMesh pad,float x,float h){
  Vector3 P(float a,float y,float z)=>new(x+a,y+h,z);
  b.Pod(Carbon,P(0,.305f,-.043f),new(.352f,.153f,.369f),.55f);
  b.Pod(Steel,P(0,.419f,-.033f),new(.348f,.035f,.351f),.62f);
  // Tailored graphite upholstery, a narrow titanium spine and scalloped shoulder wings.
  b.Pod(Alloy,P(0,.736f,-.341f),new(.325f,.292f,.069f),.64f,-.32f,24,36);
  b.Pod(Carbon,P(0,.742f,-.363f),new(.282f,.261f,.073f),.74f,-.32f,24,32);
  b.Pod(Hide,P(0,.754f,-.266f),new(.253f,.237f,.079f),.79f,-.32f,24,32);
  pad.Pod(Hide,new(0,.077f,.033f),new(.287f,.076f,.298f),.71f,0,24,36);
  for(int k=-1;k<=1;k++){
   b.Pod(Hide,P(k*.098f,.763f,-.192f),new(.052f,.202f,.026f),.78f,-.32f,18,20);
   pad.Pod(Hide,new(.098f*k,.137f,.047f),new(.052f,.018f,.207f),.78f,0,20,24);
  }
  for(int j=-1;j<=1;j+=2){
   pad.Pod(Hide,new(.256f*j,.097f,.008f),new(.063f,.088f,.293f),.8f);
   pad.Tube(Stitch,28,.0027f,u=>new(.244f*j,.118f+.064f*Sin(u*PI),-.235f+.47f*u),6);
   b.Pod(Hide,P(.241f*j,.754f,-.177f),new(.074f,.233f,.11f),.82f,-.46f,22,28);
   b.Tube(Stitch,30,.0032f,u=>P(j*(.228f+.011f*Sin(u*PI)),.576f+u*.35f,-.025f-.164f*u-.026f*Pow(2*u-1,2)),7);
   b.Tube(Steel,27,.017f,u=>P(j*(.272f+.043f*Sin(u*PI)),.562f+u*.375f,-.26f-.123f*u),12);
   b.Tube(Line,24,.005f,u=>P(j*(.272f+.043f*Sin(u*PI)),.562f+u*.375f,-.28f-.123f*u));
   b.Rod(Steel,P(.291f*j,.476f,.178f),P(.352f*j,.476f,.178f),.063f,20);
   b.Rod(Brass,P(.352f*j,.476f,.178f),P(.363f*j,.476f,.178f),.032f);
   Vector3 H(float w,float y,float z)=>new(x+j*w,y,z);
   yoke.Tube(Steel,18,.021f,t=>H(.331f-.078f*t,.264f*t,.201f*t*t));
   yoke.Tube(Rubber,18,.024f,t=>H(.2f+.018f*Sin(PI*t),.259f+.099f*Sin(PI*t),.2f-.138f*t));
   yoke.Rod(Alloy,H(.168f,.261f,.196f),H(.236f,.261f,.196f),.032f);
  }
  yoke.Pod(Hide,new(x,.259f,.202f),new(.299f,.048f,.065f),.66f);
  yoke.Pod(Steel,new(x,.299f,.211f),new(.073f,.016f,.043f),.62f);
  yoke.Rod(Line,new(x-.034f,.315f,.199f),new(x+.034f,.315f,.199f),.005f);
  b.Tube(Line,28,.005f,u=>P((u-.5f)*.413f,.915f-.079f*Pow(2*u-1,2),-.484f+.057f*Pow(2*u-1,2)));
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
    var pad=new AeroMesh();
    Bucket(b,yoke,pad,.62f*side,h);
    int slot=row*2+(side>0?1:0);
    cushions[slot]=pad.Finish("Pressure pad "+(slot+1),car,metal).transform;
    cushions[slot].localPosition=new(.62f*side,h+.438f,0);
    b.Pod(Alloy,new(x,h+.382f,-.047f),new(.151f,.295f,.622f),.78f,-.31f,22,32);
    b.Pod(Glass,new(x+side*.125f,h+.382f,-.04f),new(.068f,.153f,.472f),.77f,-.29f);
    b.Tube(Line,32,.013f,u=>new(side*(1.268f+.052f*Sin(PI*u)),h+.455f-.168f*u,.464f-u*.994f));
    b.Tube(Steel,32,.027f,u=>new(side*(1.184f+.061f*Sin(PI*u)),h+.636f-.358f*u*u,-.378f+u*.92f));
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
