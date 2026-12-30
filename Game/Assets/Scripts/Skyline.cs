using UnityEngine;
using System.Collections.Generic;
using static Workshop;
using static UnityEngine.Mathf;

public sealed partial class District{
 Material glassCity,diorama,highlighted;
 Transform display,foundation;
 readonly Dictionary<Transform,Transform> replicas=new();
 const float ModelRatio=.00848f;
 static readonly Quaternion tableHeading=Quaternion.Euler(0,-90,0);
 static Vector3 MapAt(Vector3 point){
  Vector3 plan=new(point.x,0,point.z);
  plan=Vector3.ClampMagnitude(plan,446f);
  return console+tableHeading*plan*ModelRatio+up*(.892f+(point.y+84)*ModelRatio);
 }
 void Replica(Transform tower,bool active){
  if(!replicas.TryGetValue(tower,out var copy)){
   var mesh=towersByDistance.TryGetValue(tower,out var lod)?outlines[lod.style]:tower.GetComponent<MeshFilter>().sharedMesh;
   copy=Part("Study • "+tower.name,mesh,diorama,display).transform;
   replicas.Add(tower,copy);
  }
  copy.GetComponent<MeshRenderer>().sharedMaterial=active?highlighted:diorama;
  copy.localRotation=tableHeading*tower.localRotation;
  copy.localPosition=MapAt(tower.localPosition);
  copy.localScale=ModelRatio*tower.localScale;
 }
 void DropTower(Transform tower){
  if(replicas.Remove(tower,out var copy))UnityEngine.Object.Destroy(copy.gameObject);
  bool shared=towersByDistance.Remove(tower);
  if(hoists.Remove(tower)||shared)UnityEngine.Object.Destroy(tower.gameObject);
  else Release(tower.gameObject);
 }
 Texture2D cloudLights;
 const int Pixels=256;
 readonly Color32[] energy=new Color32[Pixels*Pixels];
 void LightClouds(){
  if(!cloudLights){
   cloudLights=new Texture2D(Pixels,Pixels,TextureFormat.RGBA32,false,true){filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
   Shader.SetGlobalTexture("_CloudLights",cloudLights);
  }
  System.Array.Clear(energy,0,energy.Length);
  void Pool(Vector3 point,float radius,float white,float mint){
   float x=point.x*.25f+127.5f,z=point.z*.25f+127.5f,r=radius*.25f;
   for(int j=Max(0,FloorToInt(z-r));j<=Min(255,z+r);j++)
    for(int i=Max(0,FloorToInt(x-r));i<=Min(255,x+r);i++){
     float f=Max(0,1-((i-x)*(i-x)+(j-z)*(j-z))/(r*r));
     float light=f*f*f*255;
     int index=j*Pixels+i;
     var a=energy[index];
     a.r=(byte)Min(255,a.r+light*white);a.g=(byte)Min(255,a.g+light*mint);
     energy[index]=a;
    }
  }
  foreach(var tower in current.towers){
   float activity=Clamp01(Log(1+tower.shares+4*tower.wins)/7);
   Pool(sites[tower.id].localPosition,52+36*activity,.28f+.36f*activity,.38f+.48f*activity);
  }
  foreach(var r in relays)Pool(r.localPosition,51,.061f,.86f);
  Pool(Vector3.zero,128,1,.21f);
  for(int s=-1;s<=1;s+=2)Pool(new(24,0,s*92),67,1,.05f);
  cloudLights.SetPixels32(energy);cloudLights.Apply(false);
 }
 static void Halo(Workshop w,float r,float offset,float y,float width,float brightness){
  for(int i=0;i<288;i++){
   Vector3 Arc(int j)=>new(offset,y+r*Sin(Tau*j/288f),r*Cos(Tau*j/288f));
   w.Beam(Arc(i),Arc(i+1),width,width,.24f,8,brightness);
  }
 }
 void Genesis(){
  glassCity=Weather.Mat("Spire");
  diorama=Weather.Mat("Spire");diorama.SetFloat("_ScaleModel",1);
  highlighted=new Material(diorama);highlighted.SetFloat("_Active",1);
  display=Node("1:118 • live architectural model").transform;
  var w=new Workshop();
  w.Disk(new(0,-166,0),11,57,110,.075f,1,0,64);
  for(int j=0;j<7;j++){
   float r=57-j*3.66f,y=-56+j*2.91f;
   w.Disk(new(0,y,0),r,r,2.9f,.116f,4,0,96);
   w.Ring(new(0,y+.6f,0),r+.04f,.26f,.23f,.27f,8,1,96);
  }
  w.Box(0,43,0,33,158,49,.021f,7);
  for(int s=-1;s<=1;s+=2){
   for(int i=-52;i<=52;i++){
    float z=i*.467f;if(Abs(z)<.98f)continue;
    w.Box(s*16.74f,43,z,.55f,157.93f,.174f,.042f+.024f*Sin(i*17),4);
   }
   w.Box(s*17.34f,43,0,.45f,157.93f,1.27f,.11f,8,6.5f);
   for(int j=-1;j<=1;j+=2)w.Box(s*16.43f,43,j*24.42f,.38f,158,.33f,.14f,4,.31f);
   w.Box(0,43,s*24.58f,.53f,157.94f,.24f,.25f,9,1.21f);
  }
  // A slow signal moving up the recessed channels either side of the core.
  for(int s=-1;s<=1;s+=2)for(int z=-1;z<=1;z+=2){
   w.Box(s*16.92f,69,z*2.34f,.38f,105,.47f,.18f,16,1.03f);
   w.Box(s*16.92f,72,z*23.94f,.86f,98.7f,.66f,.37f,4);
   for(int j=0;j<9;j++){
    float y=38+j*9.73f;
    w.Box(s*17.15f,y,z*21.81f,1.04f,.18f,5.76f,.27f,4);
    w.Box(s*17.69f,y+.16f,z*22.22f,.14f,.11f,3.02f,.25f,15,.63f);
    w.Beam(new(s*16.8f,y-4,z*23.76f),new(s*17.77f,y,z*21.02f),.27f,.26f,.29f,4);
   }
  }
  w.Box(0,122.1f,0,34.8f,.29f,1.27f,.23f,8,4.4f);
  Halo(w,93,24,53,1.39f,5.2f);
  Halo(w,95.35f,24,53,.24f,1.21f);
  // Recessed segments on the permanent genesis ring.
  for(int i=0;i<96;i++){
   float a=Tau*i/96;
   Vector3 Tick(float r,float offs=0)=>new(24.01f,53+Sin(a+offs)*r,Cos(a+offs)*r);
   bool major=i%8==0;
   w.Beam(Tick(95.56f),Tick(major?101.81f:97.14f),major?1.07f:.44f,major?.96f:.34f,.22f,major?9:8,major?1.72f:.84f);
   if(major){
    w.Beam(Tick(98.81f,-.066f),Tick(98.81f,.066f),.91f,.79f,.29f,4);
    w.Beam(Tick(100.21f,-.031f),Tick(100.21f,.031f),.35f,.36f,.28f,15,1.01f);
   }
  }
  for(int j=0;j<64;j++){
   float a=Tau*j/64,h=4+Abs(Sin(231.18f*j))*12;
   var p=new Vector3(Cos(a)*32,-36,Sin(a)*32);
   w.Box(p.x,p.y+h*.5f,p.z,1.88f,h,2.3f,.094f,5,0,-a);
   w.Box(p.x,p.y+h,p.z,1.9f,.13f,2.3f,.26f,j%3==0?9:8,.66f,-a);
  }
  foundation=w.Build("Genesis • the original monolith",outside,glassCity).transform;
  Replica(foundation,false);
 }
 // Common base and crown datum keep architecture from changing the ranking.
 public const float Footing=-78;
 public static float MinerHeight(int shares,int wins)=>131+9.85f*Log(1f+shares+4f*wins);
 static void Beacon(Workshop w,uint seed,bool detail=true){
  int style=(int)(seed%6);
  float yaw=(seed%37)*Tau/37;
  Vector3 Offset(float angle,float radius,float y)=>new(Cos(angle)*radius,y,Sin(angle)*radius);
  void Band(float y,float r,float width,bool active,float glow){
   w.Ring(up*y,r,width,.106f,.14f,active?9:8,glow,detail?48:20);
  }
  // Solid, fluted plinth is visible only in the table model.
  w.Disk(Vector3.zero,14.1f,11.7f,5,.14f,4,0,32);
  for(int j=0;j<3;j++)Band(1+j*1.2f,13.73f-j*.46f,.21f,j==1,1.12f);
  int sides=style==0?12:style==1?8:style==2?24:style==3?6:style==4?16:10;
  float Radius(float y){
   float u=y/94;
   return style switch{
    0=>10.7f-4.6f*u,
    1=>9.48f-1.07f*Floor(y/21),
    2=>6.7f+2.68f*Sin(u*PI),
    3=>8.8f-2.3f*Sin(u*PI),
    4=>8.9f-3.61f*u+2.34f*Sin(y*.142f),
    _=>10.74f-4.93f*u
   };
  }
  float Twist(float y)=>yaw+(style==3?.022f:style==5?-.013f:0)*y;
  Vector3 V(int k,float y,float over=0)=>Offset(Twist(y)+Tau*k/sides,Radius(y)+over,y);
  // Continuous smoked glass behind the structural ribs. Two silhouettes twist
  // along their length, the rest use setback cores, flutes or a stacked drum.
  int floors=detail?28:style==4?14:7;
  for(int f=0;f<floors;f++){
   float y=4+f*(89.6f/floors),end=y+89.6f/floors;
   for(int k=0;k<sides;k++){
    w.Quad(V(k,y),V(k,end),V(k+1,end),V(k+1,y),.104f,5);
    if(sides<14||k%2==0){
     w.Beam(V(k,y,.09f),V(k,end,.09f),.27f,.29f,.31f,4);
     if(k%(sides/2)==0||style==3&&k%2==0)
      w.Beam(V(k,y,.28f),V(k,end,.28f),.084f,.106f,.22f,k==0?9:8,k==0?2.44f:1.24f);
    }
   }
  }
  w.Disk(up*93.55f,Radius(93.5f)+.17f,Radius(93.5f)*.76f,1.64f,.192f,4,0,32);
  if(style==1||style==4){
   for(int k=0;k<4;k++){
    float a=yaw+k*PI*.5f;
    var p=Offset(a,8.32f,0);
    float height=89-3.27f*k;
    w.Disk(p,1.96f,1.13f,height,.154f,4,0,8);
    w.Ring(p+up*height,1.2f,.17f,.2f,.28f,9,1.64f,24);
    w.Beam(p*1.18f,p*1.14f+up*height,.087f,.119f,.26f,8,1.16f);
   }
  }
  int collars=style==4?7:style==1?4:style==2?3:2;
  for(int j=0;j<collars;j++){
   float y=91.6f-j*(style==4?5.29f:style==1?9.6f:15.8f),r=Radius(y)+(style==2?2.1f:1.21f);
   w.Disk(up*(y-.93f),r-1.16f,r,1.01f,.18f,4,0,32);
   w.Disk(up*y,r,r-.12f,.68f,.098f,2,0,32);
   Band(y+.2f,r+.04f,.18f,j==0||style==4,j==0?2.24f:.92f);
   Band(y-.11f,r+.04f,.117f,false,.61f);
  }
  if(style==0||style==5){
   for(int k=0;k<5;k++){
    float a=Tau*k/5+yaw;
    w.Beam(Offset(a,10.8f,50),Offset(a,6.11f,98),.36f,.32f,.24f,4);
    w.Beam(Offset(a,11f,50),Offset(a,6.31f,98),.09f,.17f,.18f,8,.64f);
   }
   Band(96.2f,8.94f,.24f,false,1.7f);
   Band(96.6f,8.41f,.165f,true,1.04f);
  }
  // Maintenance gantries, diagonal outriggers and radio masts. Same local
  // height bounds and same six shared meshes on the map and outside.
  int legs=style==3?3:style==2?6:4;
  for(int ring=0;ring<2;ring++){
   float y=ring==0?65+style*1.46f:84.3f-style*.72f;
   float rad=Radius(y);
   float reach=style==2?4.15f:style==3?2.37f:2.99f;
   if(!detail){
    w.Disk(up*(y-.43f),rad+reach-.47f,rad+reach,.78f,.21f,4,0,16);
    Band(y+.27f,rad+reach,.2f,false,.42f);
    continue;
   }
   int steps=legs*4;
   for(int k=0;k<steps;k++){
    float a=Twist(y)+Tau*k/steps;
    float c=a+Tau/steps;
    if(style==3&&k%4==3||style==5&&(k+ring*2)%4==2)continue;
    Vector3 p=Offset(a,rad+reach,y),q=Offset(c,rad+reach,y);
    w.Quad(Offset(a,rad-.66f,y),p,q,Offset(c,rad-.66f,y),.19f,4);
    w.Beam(p,q,.31f,.73f,.26f,4);
    w.Beam(p+up*.24f,q+up*.24f,.39f,.089f,.28f,k%4==0?9:8,k%4==0?1.38f:.31f);
    w.Beam(p+up*1.16f,q+up*1.16f,.089f,.073f,.31f,4);
    w.Beam(p,p+up*1.16f,.083f,.083f,.29f,4);
    if(k%2==0)w.Beam(p,Offset(a,Radius(y-5.17f)-.23f,y-5.17f),.42f,.37f,.28f,4);
    if(k%4==0){
     w.Beam(p+up*.17f,p+up*2.04f,.22f,.22f,.28f,2);
     w.Beam(p+up*2.04f,p+up*2.38f,.24f,.24f,.27f,15,1.73f);
    }
   }
  }
  if(detail)for(int k=0;k<legs;k++){
   float a=yaw+Tau*k/legs;
   float inset=Radius(93.5f)*.67f;
   var foot=Offset(a,inset,94.5f);
   float h=2.81f+.38f*((k+style)%6);
   w.Beam(foot,foot+up*h,.18f,.18f,.36f,4);
   w.Beam(foot+up*h,foot+up*(h+.23f),.19f,.19f,.29f,15,1.78f);
   w.Beam(foot+up*(h*.51f),Offset(a-.42f,inset,94.52f),.12f,.11f,.22f,4);
   if(style==0||style==2||style==5){
    Vector3 p=Offset(a,Radius(63)+3.94f,63),q=Offset(a,Radius(88)+2.12f,88);
    w.Beam(Offset(a,Radius(52),52),p,.86f,.98f,.32f,4);
    w.Beam(p,q,1.14f,1.29f,.34f,4);
    w.Beam(p+Offset(a,.72f,0),q+Offset(a,.72f,0),.23f,.26f,.26f,16,1.21f);
    w.Beam(q,foot,.76f,.85f,.39f,4);
   }
  }
  w.Disk(up*95.09f,3.43f,2.11f,1.37f,.21f,4,0,16);
  w.Disk(up*96.46f,.247f,.147f,3.12f,.184f,4,0,8);
  w.Disk(up*99.58f,.181f,.181f,.42f,.19f,8,3.23f,8);
 }
}
