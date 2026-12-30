using System;
using System.Threading.Tasks;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class District {
 GameObject mapLines;
 readonly Workshop markers=new();
 static Vector3 RelayAt(int n){
  float a=n*2.399963f,r=255-n/25*11;
  return new(-Cos(a)*r,45+n%5*3.9f,Sin(a)*r);
 }
 // Reuse the backing arrays. No Transform, Mesh, Material or scene API on this worker.
 sealed class Layout {
  public Snapshot state;
  public readonly Dictionary<string,int> index=new();
  public readonly Dictionary<string,Vector3> crowns=new(),bases=new();
  public readonly List<(Vector3 a,Vector3 b,float sag)> connections=new();
  public readonly Workshop trunks=new(),lines=new();
  public readonly LoomMesh strands=new();
  public void Prepare(Snapshot s){
   state=s;crowns.Clear();bases.Clear();connections.Clear();trunks.Clear();lines.Clear();strands.Clear();
   var keys=new HashSet<string>();foreach(var tower in s.towers)keys.Add(tower.id);
   foreach(var id in new List<string>(index.Keys))if(!keys.Contains(id))index.Remove(id);
   var occupied=new HashSet<int>(index.Values);
   foreach(var t in s.towers){
    if(!index.TryGetValue(t.id,out int n)){
     n=(int)(Convert.ToUInt32(t.id.Substring(0,8),16)%58);
     while(!occupied.Add(n))n++;
     index[t.id]=n;
    }
    float angle=n*2.399963f,r=n<58?78+166*Sqrt((n+.3f)/58):415+(n/48)*45;
    if(n%5==0)r=406+n%4*14;
    Vector3 at=new(Cos(angle)*r,Footing,Sin(angle)*r);
    if(Abs(at.z)<42&&at.x<0)at.z=Sign(at.z)*51;
    // Keep the whole ride corridor clear, including the two approach curves.
    for(int j=0;j<40&&NearGravity(at);j++){
     angle+=.37f;
     at=new(Cos(angle)*r,Footing,Sin(angle)*r);
    }
    bases[t.id]=at;crowns[t.id]=at+up*(MinerHeight(t.shares,t.wins)*.973f);
   }
   foreach(var edge in s.edges){
    if(!crowns.TryGetValue(edge.a,out var a)||!crowns.TryGetValue(edge.b,out var b))continue;
    float len=Vector3.Distance(a,b);if(len>=287)continue;
    float sag=Min(35,len*.16f);
    connections.Add((a,b,sag));strands.Add(a,b,sag,connections.Count,.43f);
   }
   for(int i=0;i<Clamp(s.nodes,0,256);i++){
    Vector3 p=RelayAt(i),q=default;float best=float.MaxValue;
    foreach(var v in crowns.Values)if((v-p).sqrMagnitude<best&&v.sqrMagnitude<90000){best=(v-p).sqrMagnitude;q=v;}
    if(best<float.MaxValue)Cable(trunks,p,q,1.71f,connections);
   }
   SecondaryLinks(s,index,crowns,connections,strands);
   foreach(var path in connections){
    var a=MapAt(path.a);
    for(int i=1;i<=24;i++){
     var b=MapAt(Point(path.a,path.b,i/24f,path.sag));
     var side=Vector3.Cross(b-a,up).normalized*.0035f;
     var v=up*.003f;
     lines.Quad(a+side,b+side,b-side,a-side,.25f,9,.62f);
     lines.Quad(a+v,b+v,b-v,a-v,.25f,9,.62f);
     lines.Quad(a-v,b-v,b+v,a+v,.25f,9,.62f);
     a=b;
    }
   }
  }
 }
 readonly Layout layout=new();
 Task building;
 Snapshot latest;
 public void Apply(Snapshot s){layout.Prepare(s);Commit(layout);}
 public void QueueWorld(Snapshot state){latest=state;}
 public void PublishWorld(){
  if(building!=null){
   if(!building.IsCompleted)return;
   if(building.IsFaulted)Debug.LogError("Network data could not be prepared: "+building.Exception.GetBaseException().GetType().Name);
   else Commit(layout);
   building=null;
  }
  if(latest==null)return;
  var data=latest;latest=null;
  if(current.hash==data.hash&&current.nodes==data.nodes){current=data;return;}
  building=Task.Run(()=>layout.Prepare(data));
 }
}
