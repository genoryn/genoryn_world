using UnityEngine;
using static UnityEngine.Mathf;
using static Workshop;

// Distances are in metres. Sampling by arc length keeps the hash-rate speedometer
// accurate even on the falling and climbing sections of the line.
public sealed partial class District {
 const int Sections=1024;
 static readonly float[] distanceTable=Measure();
 public static float Lap=>distanceTable[Sections];
 public static float Cruise=>Lap*4/390;
 static float GravityStop=>Lap+distanceTable[Sections/2];
 static Vector3 Course(float t){
  float Turn(float n)=>.5f-.5f*Cos(t*n);
  float Rise(float centre,float power)=>Pow(.5f+.5f*Cos(t-centre),power);
  float r=radius+24*Turn(3)-28*Turn(2)+9*Turn(5);
  float y=58+33*Rise(PI,5)-38*Rise(1.24f,15)-42*Rise(4.74f,14);
  // A straight platform along the tangent lets the entire consist align at rest.
  if(Abs(t-PI)<.63f){
   float x=t-PI;
   return Vector3.Lerp(new(SummitX,91,-SummitX*x),new(-Cos(t)*r,y,Sin(t)*r),SmoothStep(0,1,InverseLerp(.17f,.63f,Abs(x))));
  }
  float near=t>Tau*.5f?t-Tau:t;
  float curve=SmoothStep(0,1,InverseLerp(.165f,.62f,Abs(near)));
  return Vector3.Lerp(new(-radius,58,radius*near),new(-Cos(t)*r,y,Sin(t)*r),curve);
 }
 static float[] Measure(){
  var d=new float[Sections+1];
  Vector3 p=Course(0);
  for(int k=1;k<=Sections;k++){
   var q=Course(Tau*k/Sections);d[k]=d[k-1]+Vector3.Distance(p,q);p=q;
  }
  return d;
 }
 public static Vector3 TrackPoint(float distance){
  float s=Repeat(distance,Lap);
  int a=0,b=Sections;
  while(b-a>1){int m=(a+b)/2;if(distanceTable[m]<s)a=m;else b=m;}
  return Course(Tau*(a+InverseLerp(distanceTable[a],distanceTable[b],s))/Sections);
 }
 static Quaternion Heading(float distance){
  var p=TrackPoint(distance);
  var a=p-TrackPoint(distance-17);var b=TrackPoint(distance+17)-p;
  float turn=Vector3.SignedAngle(a,b,up);
  return Quaternion.LookRotation(a+b,up)*Quaternion.Euler(0,0,-Clamp(turn*.47f,-2.8f,2.8f));
 }
 void BuildRail(){
  var line=new Workshop();
  const int count=576;
  Vector3 prev=TrackPoint(0);Quaternion start=Heading(0);
  for(int k=0;k<count;k++){
   float s=Lap*(k+1)/count;
   Vector3 next=TrackPoint(s);Quaternion end=Heading(s);
   Vector3 A(float width,float h)=>prev+start*new Vector3(width,h,0);
   Vector3 B(float width,float h)=>next+end*new Vector3(width,h,0);
   line.Beam(A(-5.1f,-1.61f),A(5.1f,-1.61f),.38f,.107f,.13f,4);
   line.Beam(A(0,-2.4f),B(0,-2.4f),12,1.28f,.16f,1);
   for(int side=-1;side<=1;side+=2){
    line.Beam(A(side*5,-1.72f),B(side*5,-1.72f),.45f,.22f,.29f,4);
    line.Beam(A(side*5,-1.59f),B(side*5,-1.59f),.081f,.03f,.22f,9,.94f);
    line.Beam(A(side*5.89f,-2.61f),B(side*5.89f,-2.61f),.14f,.091f,.17f,8,1.52f);
   }
   if(k%12==0)line.Disk(new(prev.x,-85,prev.z),2.4f,1.69f,prev.y+82,.16f,4,0,12);
   prev=next;start=end;
  }
  var material=new Material(skin);material.SetFloat("_RailBed",1);
  rails=line.Build("Highline • cloud descent",outside,material).transform;
  Shader.SetGlobalFloat("_ServiceMetres",Lap*4);
 }
 void MoveCity(float distance){
  Vector3 p=TrackPoint(distance);
  var orientation=Quaternion.Inverse(Heading(distance));
  outside.SetPositionAndRotation(-(orientation*p),orientation);
  Shader.SetGlobalMatrix("_ToCity",outside.worldToLocalMatrix);
  Shader.SetGlobalFloat("_Altitude",p.y);
 }
}
