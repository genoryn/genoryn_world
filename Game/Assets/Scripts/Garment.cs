using UnityEngine;
using UnityEngine.Rendering;
using System.IO;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using Bone=UnityEngine.HumanBodyBones;

// One shared skinned mesh per level of detail. All riders bind to the same idle frame.
public sealed class Garment {
 static readonly Bone[] joints={Bone.Hips,Bone.Spine,Bone.Chest,Bone.UpperChest,Bone.Neck,Bone.Head,
  Bone.LeftUpperArm,Bone.LeftLowerArm,Bone.LeftHand,Bone.RightUpperArm,Bone.RightLowerArm,Bone.RightHand,
  Bone.LeftUpperLeg,Bone.LeftLowerLeg,Bone.LeftFoot,Bone.RightUpperLeg,Bone.RightLowerLeg,Bone.RightFoot};
 static readonly Dictionary<string,Mesh> patterns=new();
 static Material fabric,distant;
 static Matrix4x4[] reference;
 SkinnedMeshRenderer skin,outer,detail,middle;
 readonly bool owner;
 readonly Transform root;
 int level;
 public static void Warm(){
  // Bake shared vertex and bone streams during boarding, before proximity changes can
  // request a new mesh for the first time. No extra passengers are left in the room.
  if(reference==null)return;
  foreach(string id in new[]{"PassengerVista","PassengerFar","Passenger","ElderFar","Elder"})
   if(!patterns.ContainsKey(id))patterns.Add(id,Cut(id,reference));
 }
 public Garment(Animator actor,Transform parent,bool host){
  owner=host;root=parent;
  if(!fabric)fabric=new Material(Resources.Load<Shader>("Garb"));
  if(!distant)distant=new Material(Resources.Load<Shader>("PassengerDistance"));
  var bones=System.Array.ConvertAll(joints,actor.GetBoneTransform);
  reference??=System.Array.ConvertAll(bones,b=>b.worldToLocalMatrix*root.localToWorldMatrix);
  skin=outer=Outfit(host?"ElderFar":"PassengerVista",bones,host?fabric:distant);
 }
 SkinnedMeshRenderer Outfit(string id,Transform[] bones,Material mat){
  if(!patterns.TryGetValue(id,out Mesh m)){
   m=Cut(id,reference);
   patterns.Add(id,m);
  }
  var renderer=Workshop.Node("Wayfarer",root).AddComponent<SkinnedMeshRenderer>();
  renderer.bones=bones;renderer.sharedMaterial=mat;renderer.shadowCastingMode=ShadowCastingMode.Off;
  renderer.receiveShadows=false;renderer.updateWhenOffscreen=true;renderer.quality=SkinQuality.Bone4;
  renderer.sharedMesh=m;
  renderer.localBounds=new Bounds(Vector3.up*.96f,new Vector3(1.9f,2.44f,1.94f));
  return renderer;
 }
 readonly MaterialPropertyBlock motion=new();
 static readonly int Lap=Shader.PropertyToID("_Lap");
 static readonly int Cloth=Shader.PropertyToID("_FabricMotion");
 Vector3 drift,driftRate;
 public void Hidden(bool blocked){if(skin.forceRenderingOff!=blocked)skin.forceRenderingOff=blocked;}
 public void Tick(bool seated,Vector3 pace,Vector3 lean,float phase,float dt,float lap,float drop){
  var listener=Weather.Listener;
  float dist=listener?Vector3.Distance(listener.transform.position,root.position):1000;
  int tier=listener?listener.Tier:1;
  // The seated silhouette occupies fewer pixels. Avoid promoting a whole row at
  // once as the observer passes down the aisle. Retain full detail for mirrors.
  bool portrait=outer.gameObject.layer==13;
  float hi=owner?3.98f+.51f*tier:portrait?4.5f:seated?1.62f+.139f*tier:1.54f+.321f*tier;
  float mid=seated?6.85f+1.09f*tier:7.7f+2.17f*tier;
  hi+=level==2?.39f:0;mid+=level==1?1.8f:0;
  int wanted=dist<hi?2:!owner&&dist<mid?1:0;
  if(wanted!=level){
   // Preserve the rig during detail changes and during late mirror renders.
   if(wanted==2&&!detail){detail=Outfit(owner?"Elder":"Passenger",outer.bones,fabric);detail.gameObject.layer=outer.gameObject.layer;}
   if(wanted==1&&!middle){middle=Outfit("PassengerFar",outer.bones,fabric);middle.gameObject.layer=outer.gameObject.layer;}
   bool hidden=skin.forceRenderingOff;
   skin.enabled=false;level=wanted;skin=level==2?detail:level==1?middle:outer;
   skin.forceRenderingOff=hidden;skin.enabled=true;
  }
  // Release a high-poly skin once its owner is well beyond the near field.
  if(detail&&level!=2&&dist>11){UnityEngine.Object.Destroy(detail.gameObject);detail=null;}
  if(level!=2&&!owner)return;
  float gust=InverseLerp(8.1f,12,root.position.x)*(Weather.Listener?Weather.Listener.RainLevel:1);
  float t=Time.time;
  Vector3 wind=new Vector3(-.025f+.013f*Sin(2*t+phase),0,.014f*Sin(3.4f*t)+.011f);
  var target=Vector3.ClampMagnitude(gust*wind-pace*.011f-lean*.003f,.041f)*(seated?.43f:1);
  drift=Vector3.SmoothDamp(drift,target,ref driftRate,.154f,1,dt);
  float amplitude=.00082f+gust*.005f+pace.magnitude*.0014f;
  motion.SetVector(Cloth,new Vector4(drift.x,drift.z,amplitude*Sin(t*5.16f+phase),amplitude*Cos(t*6.24f+phase)));
  if(owner)motion.SetVector(Lap,new Vector4(lap,drop,0,0));
  skin.SetPropertyBlock(motion);
 }
 static float Ease(float a,float b,float t)=>SmoothStep(0,1,InverseLerp(a,b,t));
 static BoneWeight Blend(int a,int b,float w)=>new BoneWeight{boneIndex0=a,boneIndex1=b,weight0=1-w,weight1=w};
 static BoneWeight Weights(string part,Vector3 p){
  float h=p.y;
  int arm=part.StartsWith("Left",System.StringComparison.Ordinal)?6:9;
  int leg=arm+6;
  switch(part){
   case "Head":return Blend(5,3,.23f*Ease(1.5f,1.3f,h));
   case "Neck":return Blend(3,4,Ease(1.37f,1.57f,h));
   case "LeftHand":case "RightHand":return Blend(arm+2,0,0);
   case "LeftArm":case "RightArm":
    float ht=h+(arm==6?-.012f:.012f);
    if(ht>1.24f)return Blend(arm,3,Max(Ease(1.349f,1.47f,ht),Ease(.216f,.134f,Abs(p.x))));
    if(ht>1)return Blend(arm,arm+1,Ease(1.22f,1.08f,ht));
    return Blend(arm+1,arm+2,Ease(.956f,.871f,ht));
   case "LeftFoot":case "RightFoot":return Blend(leg+2,0,0);
   case "LeftLeg":case "RightLeg":
    if(h>.74f)return Blend(leg,0,Ease(.814f,.964f,h));
    if(h>.23f)return Blend(leg,leg+1,Ease(.585f,.399f,h));
    return Blend(leg+1,leg+2,Ease(.204f,.123f,h));
   case "Body":
    if(h<.94f)return Blend(0,p.x<0?12:15,Ease(.948f,.742f,h)*Ease(-.04f,.103f,p.z));
    break;
   case "Robe":
    if(h<.956f){
     float front=Ease(-.212f,.135f,p.z)*Ease(.972f,.79f,h);
     float r=Ease(-.14f,.14f,p.x);
     float knee=Ease(.56f,.355f,h);
     // Keep the anterior panel continuous over both knees, rear panel hangs from the hips.
     if(knee==0)return new BoneWeight{boneIndex0=0,weight0=1-front,boneIndex1=12,weight1=front*(1-r),boneIndex2=15,weight2=front*r};
     int side=p.x<0?12:15;
     if(front<1)return new BoneWeight{boneIndex0=0,weight0=1-front,boneIndex1=side,weight1=front*(1-knee),boneIndex2=side+1,weight2=knee*front};
     return new BoneWeight{boneIndex0=12,weight0=(1-r)*(1-knee),boneIndex1=13,weight1=(1-r)*knee,boneIndex2=15,weight2=r*(1-knee),boneIndex3=16,weight3=r*knee};
    }
    break;
  }
  if(h<1)return Blend(0,1,Ease(.88f,1f,h));
  if(h<1.13f)return Blend(1,2,Ease(1f,1.13f,h));
  return Blend(2,3,Ease(1.13f,1.295f,h));
 }
 static Mesh Cut(string name,Matrix4x4[] poses){
  var source=Resources.Load<TextAsset>(name);
  using var r=new BinaryReader(new MemoryStream(source.bytes));
  int count=r.ReadInt32(),n=0,f=0;
  for(int a=0;a<count;a++){
   r.ReadString();int v=r.ReadInt32(),i=r.ReadInt32();n+=v;f+=i;r.BaseStream.Position+=36L*v+4L*i;
  }
  var pts=new Vector3[n];var nor=new Vector3[n];var tex=new Vector3[n];
  var panels=new Vector2[n];
  var bones=new BoneWeight[n];var tri=new int[f];
  r.BaseStream.Position=4;
  Vector3 Read()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
  int first=0,cur=0;
  for(int a=0;a<count;a++){
   string part=r.ReadString();int v=r.ReadInt32(),i=r.ReadInt32();
   for(int j=first;j<first+v;j++){
    if(part=="Robe"||part=="Cape")panels[j]=Vector2.right;
    pts[j]=Read();nor[j]=Read();tex[j]=Read();bones[j]=Weights(part,pts[j]);
   }
   for(int j=0;j<i;j++)tri[cur++]=first+r.ReadInt32();
   first+=v;
  }
  var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32,vertices=pts,normals=nor};
  mesh.SetUVs(0,tex);mesh.SetUVs(1,pts);mesh.SetUVs(2,panels);mesh.triangles=tri;
  mesh.bindposes=poses;mesh.boneWeights=bones;
  mesh.bounds=new Bounds(Vector3.up,new Vector3(2.8f,2.8f,2.8f));
  mesh.UploadMeshData(false);
  Resources.UnloadAsset(source);return mesh;
 }
}
