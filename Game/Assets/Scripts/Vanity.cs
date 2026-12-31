using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Workshop;

// Full-length silver panels alongside the network table. Each camera looks through
// the exact four corners of its glass. A reflection never renders the other mirror.
public partial class Genoryn {
 const int MirrorLayer=12,SelfLayer=13;
 const float MirrorX=7.355f,MirrorZ=-21.08f,MirrorY=1.45f,HalfW=1.005f,HalfH=1.325f;
 readonly Renderer[] glass=new Renderer[2];
 readonly Plane[] visualField=new Plane[6];
 Camera portrait;
 RenderTexture image;
 Rider localRider;
 bool dressedAsHost;
 int ownSign;
 void InstallMirrors(){
  eye.cullingMask&=~(1<<SelfLayer);
  var casework=new Workshop();
  var parent=Node("Meridian • looking glasses").transform;
  for(int k=0;k<2;k++){
   int side=k==0?-1:1;
   float x=side*MirrorX;
   void Trim(float depth,float y,float z,float thick,float h,float w,float value,int mat=4,float glow=0){
    casework.Box(x-side*depth,y,MirrorZ+z,thick,h,w,value,mat,glow);
   }
   Trim(-.084f,1.53f,0,.155f,3.06f,2.31f,.135f);
   Trim(.002f,1.48f,0,.008f,2.92f,2.115f,.084f,7);
   Trim(.016f,.054f,0,.115f,.108f,2.36f,.225f);
   Trim(.014f,2.928f,0,.071f,.249f,2.29f,.064f,7);
   for(int t=-1;t<=1;t+=2){
    Trim(.018f,MirrorY,t*1.03f,.053f,2.73f,.046f,.38f);
    Trim(.018f,MirrorY+1.345f*t,0,.053f,.04f,2.11f,.38f);
    Trim(.021f,MirrorY,t*1.095f,.037f,2.692f,.052f,.27f,8,1.36f);
    Trim(.052f,MirrorY,t*1.144f,.098f,2.86f,.039f,.19f);
    Trim(.049f,2.93f,t*.899f,.013f,.016f,.22f,.25f,9,1.63f);
    for(int j=0;j<3;j++)Trim(.034f,.212f+j*.048f,t*1.094f,.023f,.013f,.062f,.17f);
   }
   Sign("M E R I D I A N      /      0"+(k+1),new(x-side*.059f,2.924f,MirrorZ),.089f,side*90,parent);
   var mat=Weather.Mat("Silver");
   var mesh=new Mesh{name="Optical silver"};
   Vector3 Corner(int a,int b)=>new(x-side*.009f,MirrorY+b*HalfH,MirrorZ+side*a*HalfW);
   mesh.vertices=new[]{Corner(-1,-1),Corner(1,-1),Corner(1,1),Corner(-1,1)};
   mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};mesh.triangles=new[]{0,1,2,0,2,3};
   var pane=Part("Looking glass",mesh,mat,parent);
   pane.layer=MirrorLayer;glass[k]=pane.GetComponent<Renderer>();
  }
  casework.Build("Brushed titanium • frame",parent).layer=11;
  portrait=Object<Camera>("Optical return");portrait.enabled=false;
 }
 void LateUpdate(){
  if(!ready||intro||menu||!portrait||removal!=null)return;
  var pos=eye.transform.position;
  if(pos.y>4.22f||Abs(pos.z-MirrorZ)>11)return;
  GeometryUtility.CalculateFrustumPlanes(eye,visualField);
  for(int k=0;k<2;k++){
   var pane=glass[k];var c=pane.bounds.center;
   var normal=k==0?Vector3.right:Vector3.left;
   float d=Vector3.Dot(pos-c,normal);
   if(d<=.12f||d>10||!GeometryUtility.TestPlanesAABB(visualField,pane.bounds))continue;
   if(!image){
    image=new RenderTexture(800,1056,24,RenderTextureFormat.ARGBHalf){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
    image.Create();
   }
   if(localRider==null||dressedAsHost!=keeper){
    DropReflection();
    localRider=new Rider(keeper,self);dressedAsHost=keeper;
    foreach(var part in localRider.transform.GetComponentsInChildren<Transform>(true))part.gameObject.layer=SelfLayer;
   }
   localRider.transform.SetPositionAndRotation(Physical,Quaternion.Euler(0,yaw,0));
   localRider.Animate(storm.speed,chair,ownSign,recording?.72f:0,blend>0?District.Lowering(seatFocus,blend):-1);
   var origin=pos-2*d*normal;
   portrait.CopyFrom(eye);portrait.enabled=false;portrait.allowMSAA=false;
   portrait.cullingMask=(eye.cullingMask|1<<SelfLayer)&~((1<<MirrorLayer)|(1<<9));
   portrait.targetTexture=image;portrait.useOcclusionCulling=false;
   portrait.transform.SetPositionAndRotation(origin,Quaternion.LookRotation(normal,Vector3.up));
   portrait.ResetWorldToCameraMatrix();
   float x=Vector3.Dot(c-origin,portrait.transform.right),y=c.y-pos.y;
   float near=d+.012f,m=near/d;
   portrait.projectionMatrix=Matrix4x4.Frustum((x-HalfW)*m,(x+HalfW)*m,(y-HalfH)*m,(y+HalfH)*m,near,eye.farClipPlane);
   Shader.SetGlobalFloat("_DressingLight",1);
   try{portrait.Render();}finally{Shader.SetGlobalFloat("_DressingLight",0);}
   pane.sharedMaterial.mainTexture=image;
   break;
  }
 }
 void DropReflection(){
  if(localRider==null)return;
  localRider.Dispose();if(localRider.transform)Destroy(localRider.transform.gameObject);localRider=null;
 }
 void CloseMirrors(){
  DropReflection();
  if(image){image.Release();Destroy(image);}
  if(portrait)Destroy(portrait.gameObject);
  foreach(var p in glass)if(p){Destroy(p.sharedMaterial);Destroy(p.GetComponent<MeshFilter>().sharedMesh);}
 }
}
