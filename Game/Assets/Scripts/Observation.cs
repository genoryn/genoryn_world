using UnityEngine;
using static UnityEngine.Mathf;
using static Workshop;
using System;
using System.Collections.Generic;

// Both ends are built in the same coordinates, local +Z pointing towards the tip.
public sealed partial class District{
 const float EndStart=46, WindowRun=11.6f, CrownStart=32.5f;
 static bool EndClear(float x,float z,bool upper){
  if(z<=45.6f)return true;
  float dz=(z-45.6f)/(upper?2.86f:6.63f);
  return x*x/(7.11f*7.11f)+dz*dz<=1;
 }
 // Continuous patches with shared vertices, for highlights that follow the curved shell.
 sealed class Loft{
  readonly List<Vector3> points=new(),dye=new();
  readonly List<int> tris=new();
  public void Grid(int n,int m,Func<float,float,Vector3> sample, float lum,int material,float power=0){
   int begin=points.Count;
   for(int j=0;j<=m;j++)for(int i=0;i<=n;i++){
    points.Add(sample(i/(float)n,j/(float)m));dye.Add(new(lum,material,power));
    if(i==0||j==0)continue;
    int a=begin+j*(n+1)+i,b=a-n-1;
    tris.Add(b-1);tris.Add(b);tris.Add(a);
    tris.Add(b-1);tris.Add(a);tris.Add(a-1);
   }
  }
  public Mesh Bake(string name){
   var mesh=new Mesh{name=name};
   if(points.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
   mesh.SetVertices(points);mesh.SetUVs(0,dye);mesh.SetTriangles(tris,0);
   mesh.RecalculateNormals();mesh.UploadMeshData(true);
   return mesh;
  }
  public void Finish(string name,Transform parent,Material surface,int layer){
   Part(name,Bake(name),surface,parent).layer=layer;
  }
 }
 static float Crown(float z)=>9.55f-8.49f*Pow(Clamp01((z-34)/23.6f),3.1f);
 void ObservationEnd(Transform root,Workshop w,int end){
  var skinning=new Loft();var pane=new Loft();
  float Half(float z)=>Sqrt(Max(0,1-Pow(Max(0,z-EndStart)/WindowRun,2)));
  float Sill(float z)=>.5f+.56f*SmoothStep(0,1,InverseLerp(46,57.6f,z));
  float Spring(float z)=>Max(Sill(z),Crown(z)-Half(z)*(1.45f-.81f*SmoothStep(0,1,InverseLerp(34,46,z))));
  Vector3 Roof(float z,float a)=>new(7.66f*Half(z)*Sin(a),LerpUnclamped(Spring(z),Crown(z),Cos(a)),end*z);
  Vector3 Rim(float angle,float v){
   float z=46+WindowRun*Cos(angle);
   return new(7.66f*Sin(angle),Lerp(Sill(z),Spring(z),v),end*z);
  }
  void Stroke(Func<float,Vector3> at,int steps,float thick,float height,int mat,float glow=0,float lum=.21f){
   var prev=at(0);
   for(int i=1;i<=steps;i++){
    Vector3 p=at(i/(float)steps);
    if((p-prev).sqrMagnitude>.0000001f)w.Beam(prev,p,thick,height,lum,mat,glow);
    prev=p;
   }
  }
  float Angle(float u)=>PI*(u-.5f);
  const int arc=112;
  // The long axis of the glazing turns through the roof with no transverse bulkhead.
  pane.Grid(80,21,(u,v)=>Roof(Lerp(CrownStart,46,v),Angle(u)),1,1);
  pane.Grid(80,56,(u,v)=>Roof(46+WindowRun*Sin(v*PI*.5f),Angle(u)),1,1);
  pane.Grid(arc,24,(u,v)=>Rim(Angle(u),v),1,2);
  pane.Finish("Skyglass • bowed roof and windscreen",root,Weather.Mat("Skyglass"),10);
  // The side rails leave the solid roof and sweep into the glazing.
  for(int s=-1;s<=1;s+=2){
   Vector3 Top(float u,float v){
    float z=32.5f+13.5f*u;
    float x=Lerp(7.16f,8.053f,v);
    float height=Lerp(9.088f,8.33f,SmoothStep(0,1,u));
    return new(s*x,height-.075f*v*v,end*z);
   }
   skinning.Grid(9,44,(u,v)=>Top(v,u),.29f,24);
   skinning.Grid(1,44,(u,v)=>Vector3.Lerp(Top(v,1),new(s*8.053f,7.919f,end*(32.5f+13.5f*v)),u),.23f,24);
   skinning.Grid(1,44,(u,v)=>Vector3.Lerp(Top(v,0),new(s*7.16f,8.057f,end*(32.5f+13.5f*v)),u),.16f,23);
   skinning.Grid(6,1,(u,v)=>Vector3.Lerp(Top(1,u),new(s*Lerp(7.16f,8.053f,u),7.91f,end*46),v),.23f,24);
   Stroke(t=>Top(t,1)+Vector3.right*s*.008f-up*(.32f-.16f*t),42,.041f,.034f,9,.97f);
   Stroke(t=>Top(t,0)-Vector3.right*s*.021f-up*.095f,42,.042f,.028f,15,.61f);
   // Bonded glass wraps the corner with no upright through the seated sight line.
   Vector3 Sweep(float t)=>Roof(46+11.59f*t,s*1.245f);
   Stroke(Sweep,80,.119f,.107f,24,0,.37f);
   Stroke(t=>Sweep(t)+Vector3.right*s*.058f+up*.043f,80,.038f,.031f,15,1.13f);
  }
  // Pressure hoops, a dark edge gasket and a narrow light facing the deck.
  foreach(float z in new[]{32.53f,39.62f,46.07f}){
   Stroke(t=>Roof(z,Angle(t)),72,.099f,.103f,4);
   Stroke(t=>Roof(z,Angle(t))-.053f*up,72,.027f,.023f,15,.46f);
  }
  for(int s=-1;s<=1;s+=2){
   foreach(float lane in new[]{.817f}){
    Vector3 Line(float t){
     float z=Lerp(CrownStart,46+WindowRun*.99998f,t);
     float bias=SmoothStep(0,1,InverseLerp(46,57.6f,z));
     return Roof(z,s*(lane+.075f*bias));
    }
    Stroke(Line,90,.069f,.072f,4);
    Stroke(t=>Line(t)-up*.036f,90,.021f,.015f,9,.29f);
   }
   // A continuous glass corner leaves the sightline between deck and skyline clear.
   // A recessed belt ties each side rail to the upper balcony fascia.
   Vector3 Rail(float t,float lift){
    float a=PI*.5f-.655f*t;
    float height=4.21f-.15f*t+lift;
    return new(s*(7.85f-.32f*t)*Sin(a),height,end*(45.92f+3.46f*Cos(a)));
   }
   Stroke(t=>Rail(t,0),29,.29f,.39f,23);
   Stroke(t=>Rail(t,0)+Vector3.right*(s*.147f)+Vector3.forward*(end*.13f*t),29,.036f,.043f,9,.92f);
  }
  Stroke(t=>Rim(Angle(t),0),arc,.213f,.156f,4);
  Stroke(t=>Rim(Angle(t),0)+up*.083f,arc,.038f,.03f,9,.65f);
  // Streamlined ceramic skirt. The leading edge has a separate smoked lens band.
  Vector3 Belt(float a,float y,float halfWidth,float reach){
   return new(halfWidth*Sin(a),y,end*(EndStart+reach*Cos(a)));
  }
  Vector3 Brow(float a,float t){
   float centre=Cos(a);
   Vector3 start=Rim(a,0);
   Vector3 p=Vector3.Lerp(start,Belt(a,.46f+.13f*centre,8.038f,16.21f),t);
   p.y+=Sin(PI*t)*(.13f+.148f*centre)+.078f*Sin(3*PI*centre)*Sin(PI*t);
   return p;
  }
  skinning.Grid(arc,24,(u,v)=>Brow(Angle(u),v),.45f,24);
  void Fascia(float y1,float r1,float w1,float y2,float r2,float w2,float lum,int id,float g=0){
   skinning.Grid(arc,1,(u,t)=>{
    float a=Angle(u);
    return Belt(a,Lerp(y1,y2,t)+.13f*Cos(a),Lerp(w1,w2,t),Lerp(r1,r2,t));
   },lum,id,g);
  }
  Fascia(.46f,16.21f,8.038f,.39f,16.395f,8.09f,.39f,24);
  Fascia(.39f,16.395f,8.09f,.31f,16.46f,8.116f,.27f,24);
  Fascia(.31f,16.46f,8.116f,.245f,16.467f,8.116f,.1f,end>0?8:26,end>0?1.82f:1.26f);
  Fascia(.245f,16.467f,8.116f,-.413f,16.5f,8.12f,.045f,25);
  Fascia(-.413f,16.5f,8.12f,-.493f,16.49f,8.11f,.11f,9,.75f);
  Fascia(-.493f,16.49f,8.11f,-.598f,16.41f,8.045f,.38f,24);
  Fascia(-.598f,16.41f,8.045f,-.928f,15.99f,7.91f,.32f,24);
  Fascia(-.928f,15.99f,7.91f,-1.108f,15.54f,7.59f,.23f,24);
  Fascia(-1.108f,15.54f,7.59f,-1.289f,14.62f,6.94f,.059f,25);
  Fascia(-1.289f,14.62f,6.94f,-1.32f,.001f,.001f,.04f,25);
  for(int s=-1;s<=1;s+=2){
   foreach(float a in new[]{.49f,.54f,1.17f}){
    Stroke(t=>Brow(s*a,t)+up*.012f,24,.043f,.025f,1);
   }
   Stroke(t=>Brow(s*.51f,t)+up*.01f,24,.028f,.025f,9,.48f);
   for(int j=0;j<9;j++){
    float angle=.275f+j*.038f;
    var p=Belt(s*angle,.18f-.006f*j,8.14f,16.52f);
    var q=Belt(s*(angle+.029f),-.098f+.006f*j,8.15f,16.55f);
    w.Beam(p,q,.105f,.096f,.21f,end>0?8:26,end>0?2.79f:1.63f);
   }
   for(int j=0;j<16;j++){
    float a=.96f+j*.027f;
    w.Beam(Belt(s*a,-.29f,8.13f,16.54f),Belt(s*(a-.012f),.21f,8.14f,16.54f),.061f,.07f,.32f,24);
   }
  }
  // Black structural webs over each side sill, following the glass in plan.
  skinning.Grid(arc,1,(u,v)=>Rim(Angle(u),0)-up*(.6f*v),.16f,25);
  skinning.Finish("Meridian • swept prow",root,skin,11);
  // Close the small gap between the last rigid roof panel and the first bow.
  for(int j=0;j<80;j++){
   var p=Roof(CrownStart,Angle(j/80f));var q=Roof(CrownStart,Angle((j+1)/80f));
   w.Quad(p,q,new(q.x,8.65f,q.z),new(p.x,8.65f,p.z),.16f,23);
  }
  // Walkable elliptical balconies with a continuous low observation ledge.
  for(int deck=0;deck<=1;deck++){
   float y=Deck*deck,reach=deck==0?7.2f:3.45f;
   Vector3 Edge(float t,float dy=0,float outset=0){
    float a=Angle(t);
    return new((7.54f+outset)*Sin(a),y+dy,end*(45.975f+(reach+outset)*Cos(a)));
   }
   for(int i=0;i<arc;i++){
    float a=i/(float)arc,b=(i+1)/(float)arc;
    Vector3 flat(Vector3 q)=>new(q.x,q.y,end*45.962f);
    var p=Edge(a);var q=Edge(b);var k=up*.31f;
    w.Quad(flat(p),flat(q),q,p,.25f,21);
    w.Quad(p,q,q-k,p-k,.23f,23);
    w.Quad(p-k,q-k,flat(q)-k,flat(p)-k,.22f,23);
    w.Quad(Edge(a,-.084f,.008f),Edge(b,-.084f,.008f),Edge(b,-.117f,.008f),Edge(a,-.117f,.008f),.12f,9,.78f);
    w.Quad(p,q,Edge(b,.435f),Edge(a,.435f),.23f,23);
    w.Quad(Edge(a,.408f,-.01f),Edge(b,.408f,-.01f),Edge(b,.438f,-.01f),Edge(a,.438f,-.01f),.13f,15,.76f);
   }
   Stroke(t=>Edge(t,.447f),arc,.176f,.05f,4);
   Stroke(t=>Edge(t,.863f),arc,.122f,.085f,4);
   Stroke(t=>Edge(t,.809f),arc,.057f,.025f,9,.66f);
   Stroke(t=>Edge(t,.009f,-.78f),arc,.019f,.014f,15,.42f);
   for(int j=0;j<=14;j++)w.Beam(Edge(j/14f,.41f),Edge(j/14f,.849f),.057f,.057f,.22f,4);
   for(int j=-1;j<=1;j++){
    float a=j*.383f;
    Vector3 p=Edge(.5f+a/PI,.676f,-.116f);
    float angle=Atan2(reach*Sin(a),7.54f*Cos(a));
    float heading=(end>0?0:180)+end*angle*Rad2Deg;
    w.Box(p.x,p.y,p.z,1.84f,.285f,.089f,.052f,23,0,heading*Deg2Rad);
    signs.Add(Sign("MERIDIAN",p-Quaternion.Euler(0,heading,0)*Vector3.forward*.058f,.059f,heading,root));
   }
  }
 }
}
