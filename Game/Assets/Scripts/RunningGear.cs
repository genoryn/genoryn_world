using UnityEngine;
using static UnityEngine.Mathf;
using static AeroMesh;

public sealed partial class District {
 const int ArcCount=1800;
 readonly float[] arc=new float[ArcCount+1];
 Camera coachProbe;
 RenderTexture envCube;
 int probeSide;
 float TickDistance(float t){
  float cell=Clamp(t*60,0,ArcCount);
  int i=Min(ArcCount-1,FloorToInt(cell));
  return Lerp(arc[i],arc[i+1],cell-i);
 }
 float TrackTime(float metres){
  float s=Repeat(metres,arc[ArcCount]);
  int a=0,b=ArcCount;
  while(b-a>1){int m=(a+b)/2;if(arc[m]<s)a=m;else b=m;}
  return (a+InverseLerp(arc[a],arc[b],s))/60f;
 }
 void Railway(){
  metal=Weather.Mat("Coachwork");
  var last=dock;
  for(int i=1;i<=ArcCount;i++){
   var v=RunPoint(i/60f,out _);arc[i]=arc[i-1]+(v-last).magnitude;last=v;
  }
  // Constant spatial pitch keeps the cross ties evenly spaced through both drops.
  const int sections=12,steps=128;
  float span=arc[ArcCount]/sections;
  for(int i=0;i<sections;i++){
   var mesh=new AeroMesh();
   Vector3 Here(float u,float x,float h){
    var t=TrackTime(span*(i+u));
    return RunPoint(t,out _)+RunOrientation(t)*new Vector3(x,h,0);
   }
   mesh.Tube(Carbon,steps,.239f,u=>Here(u,0,-.928f),12);
   foreach(int j in new[]{-1,1}){
    mesh.Tube(Steel,steps,.089f,u=>Here(u,j*.79f,-.346f),12);
    mesh.Tube(Alloy,steps,.035f,u=>Here(u,j*.79f,-.29f),8);
    mesh.Tube(Line,steps,.021f,u=>Here(u,j*.878f,-.32f),7);
    mesh.Tube(Steel,steps,.058f,u=>Here(u,j*.267f,-.87f),7);
   }
   for(int k=0;k<steps;k+=2){
    float u=(float)k/steps;
    Vector3 P(float x,float h)=>Here(u,x,h);
    mesh.Rod(Steel,P(-.936f,-.529f),P(.936f,-.529f),.079f,8);
    for(int j=-1;j<=1;j+=2){
     mesh.Rod(Alloy,P(0,-.943f),P(.763f*j,-.502f),.067f,7);
     mesh.Rod(Carbon,P(.79f*j,-.561f),P(.79f*j,-.391f),.086f,7);
     if(k%8==0){
      mesh.Rod(White,P(.921f*j,-.535f),P(.963f*j,-.535f),.038f,8);
      mesh.Rod(Steel,P(.21f*j,-.932f),Here(u+2f/steps,.681f*j,-.546f),.038f,7);
     }
    }
    if(k%32==0){
     // Paired braces stop below the running rails.
     for(int j=-1;j<=1;j+=2){
      Vector3 joint=P(j*.46f,-.802f);
      mesh.Rod(Steel,joint,P(j*.58f,-1.48f),.14f,10);
      mesh.Rod(Alloy,P(j*.58f,-1.48f),P(0,-2.07f),.15f,10);
     }
     mesh.Rod(Carbon,P(0,-2.07f),P(0,-2.3f),.42f,16);
     mesh.Rod(Line,P(0,-2.3f),P(0,-2.357f),.38f,16);
    }
   }
   mesh.Finish("Induction track "+(i+1),platform,metal);
  }
 }
 void AlignCars(float t){
  float travel=TickDistance(t);
  float locked=SmoothStep(0,1,InverseLerp(191.96f,192.85f,phase))*SmoothStep(0,1,InverseLerp(222.96f,222.3f,phase));
  for(int j=0;j<cars.Length;j++){
   // Every axle uses its own distance, including the two portions of the track
   // on opposite sides of the launch seam. No time-delay approximation.
   float at=travel+3-j*1.5f;
   float u=TrackTime(at);
   cars[j].SetLocalPositionAndRotation(RunPoint(u,out _),RunOrientation(u));
   lapBars[j].localRotation=Quaternion.Euler(Lerp(42,0,locked),0,0);
  }
  if(phase>154&&phase<242)CaptureSteel();
  else metal.SetFloat("_CaptureWeight",0);
 }
 void CaptureSteel(){
  if(!coachProbe){
   coachProbe=Workshop.Object<Camera>("Coachwork • reflection capture");
   coachProbe.enabled=false;
   coachProbe.nearClipPlane=.17f;coachProbe.farClipPlane=510;
   coachProbe.allowHDR=true;coachProbe.allowMSAA=false;
   coachProbe.cullingMask=(1<<0)|(1<<11);
   coachProbe.clearFlags=CameraClearFlags.Skybox;
   envCube=new RenderTexture(128,128,16,RenderTextureFormat.ARGBHalf){
    dimension=UnityEngine.Rendering.TextureDimension.Cube,useMipMap=true,autoGenerateMips=false,
    filterMode=FilterMode.Trilinear
   };
   envCube.Create();
  }
  // The metal and screen-space effects never render into their own reflection.
  if(probeSide>=6&&!InRun&&Time.frameCount%5!=0)return;
  coachProbe.transform.position=cars[2].TransformPoint(0,1.31f,0);
  bool ok=coachProbe.RenderToCubemap(envCube,1<<(probeSide%6));
  if(ok){
   probeSide++;
   if(probeSide%6==0){
    envCube.GenerateMips();metal.SetTexture("_DistrictCube",envCube);
    metal.SetFloat("_CaptureWeight",1);
   }
  }
 }
 public void DisposeRide(){
  if(coachProbe)UnityEngine.Object.Destroy(coachProbe.gameObject);
  if(envCube){envCube.Release();UnityEngine.Object.Destroy(envCube);}
  if(metal)UnityEngine.Object.Destroy(metal);
  if(wake)UnityEngine.Object.Destroy(wake);
 }
}
