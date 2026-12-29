using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Workshop;

public sealed partial class District{
 GameObject web;
 Material optic;
 // Extra spans are sampled from shared block membership only. The snapshot and
 // consensus remain unchanged. Keep primary links and bound both tower degree and cost.
 void SecondaryLinks(){
  Release(web);web=null;
  int primary=paths.Count;
  var connected=new HashSet<(int,int)>();
  var load=new Dictionary<int,int>();
  var candidates=new Dictionary<(int,int),int>();
  var positions=new Dictionary<int,Vector3>();
  foreach(var t in current.towers){
   int n=slots[t.id];load[n]=0;positions[n]=tops[t.id];
  }
  (int,int) Pair(int a,int b)=>a<b?(a,b):(b,a);
  foreach(var link in current.edges){
   if(!slots.TryGetValue(link.a,out var a)||!slots.TryGetValue(link.b,out var b))continue;
   if((positions[a]-positions[b]).sqrMagnitude>=287*287)continue;
   connected.Add(Pair(a,b));load[a]++;load[b]++;
  }
  foreach(var block in current.history){
   int span=Min(64,block.ids.Length);
   for(int i=0;i<span;i++){
    if(!slots.TryGetValue(block.ids[i],out var a))continue;
    for(int j=i+1;j<span;j++){
     if(!slots.TryGetValue(block.ids[j],out var b)||a==b)continue;
     var key=Pair(a,b);
     if(connected.Contains(key))continue;
     candidates.TryGetValue(key,out int n);candidates[key]=n+1;
    }
   }
  }
  var choices=new List<(float rank,int a,int b)>();
  foreach(var item in candidates){
   var (a,b)=item.Key;float len=(positions[a]-positions[b]).magnitude;
   if(len>316||len<24)continue;
   choices.Add((len/(1+.43f*Log(1+item.Value)),a,b));
  }
  choices.Sort();
  var fibres=new LoomMesh();
  foreach(var p in choices){
   if(paths.Count-primary>=96)break;
   if(load[p.a]>=6||load[p.b]>=6)continue;
   // Branches leave different collars on the tower instead of one knot at the crown.
   Vector3 a=positions[p.a]-up*(4+load[p.a]*3.63f);
   Vector3 b=positions[p.b]-up*(4+load[p.b]*3.63f);
   float sag=Min(32,Vector3.Distance(a,b)*(.097f+.011f*((p.a+p.b)%6)));
   paths.Add((a,b,sag));load[p.a]++;load[p.b]++;
   fibres.Add(a,b,sag,paths.Count,.341f);
  }
  if(paths.Count>primary){
   if(!optic)optic=Weather.Mat("Optical");
   web=Part("Shared blocks • feeder pairs",fibres.Mesh(),optic,outside);
  }
  Debug.Log("Meridian cables • "+primary+" main / "+(paths.Count-primary)+" additional spans");
 }
 // Camera-facing twin fibres. Width is measured in metres, with a subpixel fade at distance.
 sealed class LoomMesh{
  readonly List<Vector3> points=new(),tangents=new();
  readonly List<Vector4> style=new();
  readonly List<int> indices=new();
  public void Add(Vector3 a,Vector3 b,float sag,int slot,float radius){
   float length=Vector3.Distance(a,b);
   int n=Clamp(CeilToInt(length/3.5f),16,128);
   Vector3 lateral=Vector3.Cross(up,b-a).normalized;
   for(int strand=0;strand<2;strand++){
    Vector3 At(float f){
     var v=Point(a,b,f,sag);
     if(strand==0)return v;
     return v+(lateral*1.74f-up*(2.11f+1.59f*Sin(slot)))*Sin(f*PI);
    }
    for(int i=0;i<=n;i++){
     float f=i/(float)n;
     Vector3 p=At(f),t=(At(Min(1,f+.002f))-At(Max(0,f-.002f))).normalized;
     int j=points.Count;
     for(int k=-1;k<=1;k+=2){
      points.Add(p);tangents.Add(t);
      style.Add(new(f,k*radius*(strand==0?1:.52f),slot+strand*.5f,length));
     }
     if(i>0){indices.Add(j-2);indices.Add(j-1);indices.Add(j);indices.Add(j);indices.Add(j-1);indices.Add(j+1);}
    }
   }
  }
  public Mesh Mesh(){
   var m=new Mesh{name="Optic loom",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
   m.SetVertices(points);m.SetNormals(tangents);m.SetUVs(0,style);m.SetTriangles(indices,0);
   var bounds=m.bounds;bounds.Expand(4);m.bounds=bounds;
   m.UploadMeshData(true);return m;
  }
 }
}
