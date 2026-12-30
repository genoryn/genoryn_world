using System;
using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Workshop;

[Serializable] public class Tower {public string id;public int wins,shares,active;}
[Serializable] public class Edge {public string a,b;public int count;}
[Serializable] public class Block {public int height,units;public long t;public string producer;public string[] ids;public int[] counts;}
[Serializable] public class Snapshot {
 public string kind,hash;public int height,best,total,nodes,floors; public double rate;public bool live;
 public Tower[] towers;public Edge[] edges;public Block[] history;
}
public sealed partial class District {
 public static readonly Vector3 console=new(0,0,-16);
 static readonly Vector3 up=Vector3.up;
 const float Tau=PI*2, radius=330;
 public static float Travel(float seconds){
  float Leg(float t,float duration,float length){
   const float ramp=20;
   float End(float dt){float f=dt/ramp;return ramp*f*f*f*(1-.5f*f);}
   t=Clamp(t,0,duration);
   return length*(t<ramp?End(t):t>duration-ramp?duration-ramp-End(duration-t):t-ramp*.5f)/(duration-ramp);
  }
  return seconds<160?Leg(seconds,160,GravityStop):GravityStop+Leg(seconds-270,240,4*Lap-GravityStop);
 }
 public Transform outside;Transform rails;
 static Transform Create()=>Node("Krypton • moving scenery").transform;
 public Snapshot current; public int selected;
 public float phase=464,velocity,pace=1;
 public float Speed=>Cruise*velocity*3.6f;
 public string Hashrate{
  get{
   double h=current?.rate??0;
   return h>=1e12?(h/1e12).ToString("0.00")+" TH/s":h>=1e9?(h/1e9).ToString("0.00")+" GH/s":h>=1e6?(h/1e6).ToString("0.00")+" MH/s":h>=1e3?(h/1e3).ToString("0.00")+" kH/s":h.ToString("0")+" H/s";
  }
 } public bool Docked=>phase>512&&phase<596;
 public TextMesh panel,sign;
 GameObject model,lights;
 readonly Dictionary<string,Transform> sites=new();
 readonly Dictionary<string,Vector3> tops=new();
 readonly Dictionary<string,int> slots=new();
 readonly List<Transform> relays=new();
 readonly List<(Transform tower,Transform drone,Vector3 at,float time)> builds=new();
 readonly List<(Vector3 a, Vector3 b,float sag)> paths=new();
 Transform[] signals=new Transform[24];
 Transform station,miniDrone;Vector3 job;
 public void Build(){
  outside=Create();Genesis();Interior();
  BuildRail();
  Vector3 Pos(float a,float r,float y)=>new(-Cos(a)*r,y,Sin(a)*r);
  var blocks=new Workshop();
  for(int i=0;i<96;i++){
   float a=i*Tau/96;
   Vector3 p=Pos(a,286,41+2*Cos(a));
   blocks.Box(p.x,p.y,p.z,1.42f,1.5f,1.42f,.29f,4,0,-a);
   for(int cap=-1;cap<=1;cap+=2){
    blocks.Box(p.x,p.y+cap*.643f,p.z,1.49f,.044f,1.49f,.24f,i%6==0?9:8,1.13f,-a);
    blocks.Box(p.x,p.y+cap*.805f,p.z,1.25f,.105f,1.25f,.17f,4,0,-a);
   }
   blocks.Box(p.x,p.y,p.z,1.47f,.082f,1.47f,.27f,9,1.29f,-a);
   blocks.Beam(p,Pos(a+Tau/96,286,41+2*Cos(a+Tau/96)),.081f,.081f,.28f,9,.69f);
  }
  blocks.Build("Last 96 blocks",outside);
  miniDrone=Drone(null);
  miniDrone.localScale=Vector3.one*.061f;miniDrone.gameObject.SetActive(false);
  FlowTrack();station=Node("Highline",outside).transform;station.localPosition=new(-radius,58,0);
  Balcony(station);Patrol();Airlanes();GravityWorks();
  var bead=new Workshop();bead.Disk(new(0,-.32f,0),.61f,.61f,.64f,.21f,9,2.4f,8);
  var mesh=bead.Make("pulse");
  for(int i=0;i<signals.Length;i++)signals[i]=Part("Signals",mesh,skin,outside).transform;
 }
 static void Release(GameObject obj){
  if(!obj)return;
  var mf=obj.GetComponent<MeshFilter>();if(mf)UnityEngine.Object.Destroy(mf.sharedMesh);
  UnityEngine.Object.Destroy(obj);
 }
 // The rail occupies a swept volume, not a line. Drop crossing links into
 // the service trench including the moving signal and the tabletop replica.
 static Vector3 Point(Vector3 a,Vector3 b,float f,float sag){
  Vector3 p=Vector3.Lerp(a,b,f)-up*(4*f*(1-f)*sag);
  float r=Sqrt(p.x*p.x+p.z*p.z);
  float trench=SmoothStep(0,1,InverseLerp(260,293,r))*SmoothStep(0,1,InverseLerp(403,381,r));
  p.y=Lerp(p.y,Min(p.y,-12f),trench);
  return p;
 }
 static void Cable(Workshop w,Vector3 a,Vector3 b,float width,List<(Vector3 a,Vector3 b,float sag)> paths){
  float length=Vector3.Distance(a,b),sag=Min(35,length*.16f);
  paths.Add((a,b,sag));
  int steps=Clamp(CeilToInt(length/5),16,94);
  Vector3 lateral=Vector3.Cross(up,b-a).normalized;
  Vector3 prev=a,side=a;
  for(int i=1;i<=steps;i++){
   float u=i/(float)steps;
   var q=Point(a,b,u,sag);
   var strand=q+(lateral*(2.55f+1.16f*Sin(u*9))-up*3.9f)*Sin(u*PI);
   w.Beam(prev,q,width,width,.195f,4);
   w.Beam(prev+up*width*.55f,q+up*width*.55f,.146f,.108f,.25f,9,.94f);
   w.Beam(side,strand,.183f,.183f,.12f,4);
   if(width>.5f||length>113){
    w.Beam(side-up*.154f,strand-up*.154f,.084f,.071f,.22f,8,.86f);
    if(i%5==2)w.Beam(q,strand,.124f,.124f,.22f,4);
   }
   prev=q;side=strand;
  }
 }
 readonly Mesh[] facades=new Mesh[6],outlines=new Mesh[6];
 readonly Dictionary<Transform,(MeshFilter filter,int style)> towersByDistance=new();
 void UpdateSkylines(){
  // The carriage and terrace stay within a bounded radius of the train origin.
  // Use a wide hysteresis band so a train turn never flutters the silhouette.
  foreach(var pair in towersByDistance){
   var (filter,style)=pair.Value;
   var p=pair.Key.position;
   float d=p.x*p.x+p.z*p.z;
   bool fine=filter.sharedMesh==facades[style];
   if(fine&&d>310f*310f)filter.sharedMesh=outlines[style];
   else if(!fine&&d<266f*266f)filter.sharedMesh=facades[style];
  }
 }
 // Only the mesh upload and object references belong on the Unity thread.
 void Commit(Layout next){
  Snapshot state=next.state;
  bool initial=current==null||(!current.live&&state.live);
  int pinned=selected>0?current.history[selected].height:0;
  current=state;
  selected=pinned>0?Clamp(state.height-pinned,0,state.history.Length-1):0;
  foreach(var key in new List<string>(sites.Keys))if(!next.index.ContainsKey(key)){
   DropTower(sites[key]);sites.Remove(key);
  }
  slots.Clear();tops.Clear();
  foreach(var t in state.towers){
   slots[t.id]=next.index[t.id];tops[t.id]=next.crowns[t.id];
   float h=MinerHeight(t.shares,t.wins);
   if(!sites.TryGetValue(t.id,out var structure)){
    uint seed=Convert.ToUInt32(t.id.Substring(0,8),16);int style=(int)(seed%6);
    if(!facades[style]){
     var shape=new Workshop();Beacon(shape,(uint)style*37);
     facades[style]=shape.Make("Spire "+style);
     var small=new Workshop();Beacon(small,(uint)style*37,false);
     outlines[style]=small.Make("Spire silhouette "+style);
    }
    structure=sites[t.id]=Part("Miner "+t.id.Substring(0,10),facades[style],glassCity,outside).transform;
    towersByDistance[structure]=(structure.GetComponent<MeshFilter>(),style);
    var at=next.bases[t.id];
    structure.localPosition=at;
    structure.localRotation=Quaternion.Euler(0,-360f*(seed%37)/37,0);
    if(!initial)Attach(structure,at+up*h);
   }
   var scale=structure.localScale;scale.y=h/100;structure.localScale=scale;
  }
  int count=Clamp(state.nodes,0,256);
  while(relays.Count>count){DropTower(relays[^1]);relays.RemoveAt(relays.Count-1);}
  while(relays.Count<count){
   int n=relays.Count;Vector3 p=RelayAt(n);
   var w=new Workshop();
   w.Disk(new(0,-3.7f,0),.71f,5.5f,3.7f,.19f,4,0,24);
   w.Disk(Vector3.zero,5.5f,3.1f,1.45f,.24f,2,0,24);
   for(int i=0;i<3;i++)w.Ring(up*(.55f*i-.36f),6-i*.35f,.16f,.14f,.15f,i==1?9:8,i==1?2.3f:.77f,48);
   w.Disk(up*1.45f,1.46f,.38f,2.21f,.29f,4,0,24);
   w.Disk(up*3.66f,.089f,.089f,4.8f,.16f,9,1.6f,8);
   var t=w.Build("Peer link "+(n+1),outside,glassCity).transform;t.localPosition=p;
   relays.Add(t);if(!initial)Attach(t,p+up*4);
  }
  FitLifts();
  paths.Clear();paths.AddRange(next.connections);
  Release(lights);lights=next.trunks.Build("Network umbilicals",outside);
  Release(web);web=null;
  if(!next.strands.Empty){
   if(!optic)optic=Weather.Mat("Optical");
   web=Part("Network fibres",next.strands.Mesh(),optic,outside);
  }
  Release(mapLines);mapLines=next.lines.Build("Network model • fibres");
  LightClouds();Map();
 }
 Transform Drone(Transform parent){
  var drone=Node("Maintenance drone",parent).transform;
  var w=new Workshop();
  w.Box(0,0,0,4.8f,1.4f,3,.5f,4);
  for(int k=0;k<4;k++){
   Vector3 p=new(k%2==0?-3:3,0,k/2==0?-2:2);
   w.Beam(Vector3.zero,p,.64f,.5f,.21f,4);
   w.Disk(p,1.4f,1.4f,.53f,.3f,4,0,14);w.Ring(p,1.37f,.27f,.15f,.1f,9,2,18);
   w.Beam(p,p*.56f-up*3,.09f,.09f,.22f,15,1);
  }
  w.Build("Rig",drone);Fittings.Put("Claw",drone,new(0,-3.55f,0),3.1f,0,"Mechanicalarms");
  return drone;
 }
 void Attach(Transform t,Vector3 crown){
  var drone=Drone(outside);
  builds.Add((t,drone,crown,Time.time));arrival=Time.time;
  job=MapAt(crown);
 }
 public float arrival=-90;
 public void Map(){
  Release(model);markers.Clear();
  var b=current.history[selected];var w=markers;var active=new HashSet<string>(b.ids);
  for(int k=0;k<signs.Count;k++)signs[k].text=(k%3) switch{
   0=>current.towers.Length+"   MINERS",
   1=>(current.live?Hashrate:"ARCHIVE")+"    /    "+Speed.ToString("0.0")+" km/h",
   _=>current.nodes+"   NODES"};
  panel.text="BLOCK    "+b.height+"      /      "+b.units+" SHARES      /      "+current.nodes+" NODES";

  Replica(foundation,false);
  foreach(var t in current.towers){
   bool lit=active.Contains(t.id);
   var structure=sites[t.id];
   Replica(structure,lit);
   var p=MapAt(structure.localPosition);
   w.Disk(new(p.x,.886f,p.z),.136f,.132f,p.y-.886f+.011f,.079f,4,0,18);
   w.Ring(p+up*.014f,.141f,.011f,.009f,.28f,lit?9:8,lit?1.71f:.47f,24);
   if(lit)w.Ring(MapAt(tops[t.id])+up*.029f,.091f,.009f,.009f,.29f,9,1.18f,20);
  }
  foreach(var r in relays){
   Replica(r,false);
   w.Ring(MapAt(r.localPosition)+up*.04f,.113f,.012f,.01f,.16f,15,.64f,20);
  }
  for(int i=0;i<current.history.Length;i++){
   float a=Tau*i/current.history.Length;
   w.Box(4.19f*Sin(a),.952f,-16+4.19f*Cos(a),.14f,.081f,.156f,.22f,i==selected?9:4,i==selected?1.7f:.09f,a);
  }
  model=w.Build("Network scale model");
 }
 public string Inspect(Camera camera){
  float best=540;string info=null;
  var r=new Ray(outside.InverseTransformPoint(camera.transform.position),outside.InverseTransformDirection(camera.transform.forward));
  foreach(var t in current.towers){
   var p=sites[t.id].localPosition;var q=tops[t.id];
   if(new Bounds((p+q)*.5f,new Vector3(21,q.y-p.y+6,21)).IntersectRay(r,out float d)&&d<best){
    best=d;info="Miner   "+t.id.Substring(0,10).ToUpperInvariant()+"   /   "+t.shares+" shares";
   }
  }
  for(int i=0;i<relays.Count;i++)if(new Bounds(relays[i].localPosition+up*2,new Vector3(12,12,12)).IntersectRay(r,out float d)&&d<best){
    best=d;info=(i==0?"Local node":"Connected peer   "+i)+"    /    "+current.nodes+" nodes";
  }
  return info;
 }
 int lastTenth=-1;
 public void Animate(){
  float u=Clamp(phase,0,510);
  float distance=Travel(u);
  velocity=pace*(u<160?GravityStop/140*SmoothStep(0,1,Min(u,160-u)/20):(4*Lap-GravityStop)/220*SmoothStep(0,1,Min(u-270,510-u)/20))/Cruise;
  int tenth=RoundToInt(Speed*10);
  if(current!=null&&(tenth!=lastTenth||Time.frameCount%20==0)){
   lastTenth=tenth;
   string status=(current.live?Hashrate:"ARCHIVE")+"    /    "+Speed.ToString("0.0")+" km/h";
   for(int i=1;i<signs.Count;i+=3)signs[i].text=status;
  }
  Shader.SetGlobalFloat("_Travel",distance);
  Shader.SetGlobalFloat("_TrainSpeed",velocity*Cruise);
  MoveCity(distance);
  UpdateSkylines();
  Doors();
  Shader.SetGlobalFloat("_AtStop",phase>=510?1:0);
  Fly();Drift();RollerMotion();DriveLifts();SettleLamps(distance);
  for(int i=0;i<signals.Length;i++){
   signals[i].gameObject.SetActive(i<paths.Count);
   if(i<paths.Count){var p=paths[i];signals[i].localPosition=Point(p.a,p.b,Repeat(Time.time*.09f+i*.246f,1),p.sag);}
  }
  float flight=Time.time-arrival;
  miniDrone.gameObject.SetActive(flight<12);
  if(flight<12){
   float f=flight<8?SmoothStep(0,1,flight/7):SmoothStep(1,0,(flight-8)/4);
   miniDrone.localPosition=Vector3.Lerp(console+up*3.14f,job+up*.296f,f)+up*(.03f*Sin(Time.time*3));
   miniDrone.localRotation=Quaternion.Euler(0,Time.time*32,0);
  }
  for(int i=builds.Count-1;i>=0;i--){
   var v=builds[i];float t=Time.time-v.time;
   if(t>12||!v.tower){Release(v.drone.GetChild(0).gameObject);UnityEngine.Object.Destroy(v.drone.gameObject);builds.RemoveAt(i);continue;}
   float h=SmoothStep(0,1,Clamp01(t/7));
   v.drone.localPosition=v.at+new Vector3(3*Max(0,t-8),4+55*(1-h)+8*Max(0,t-8)+Sin(t*3),7*(1-h));
   var scale=v.tower.localScale;scale.x=scale.z=.025f+.975f*h;v.tower.localScale=scale;
   if(replicas.TryGetValue(v.tower,out var copy))copy.localScale=scale*ModelRatio;
  }
 }
}
