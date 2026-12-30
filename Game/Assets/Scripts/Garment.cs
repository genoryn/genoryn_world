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
 static Material fabric;
 static Matrix4x4[] reference;
 readonly SkinnedMeshRenderer skin;
 readonly bool owner;
 readonly Transform root;
 static Camera eye;
 bool close;
 public Garment(Animator actor,Transform parent,bool host){
  owner=host;root=parent;
  if(!fabric)fabric=new Material(Resources.Load<Shader>("Garb"));
  skin=Workshop.Node("Wayfarer",parent).AddComponent<SkinnedMeshRenderer>();
  skin.bones=System.Array.ConvertAll(joints,actor.GetBoneTransform);
  reference??=System.Array.ConvertAll(skin.bones,b=>b.worldToLocalMatrix*root.localToWorldMatrix);
  skin.sharedMaterial=fabric;skin.shadowCastingMode=ShadowCastingMode.Off;
  skin.receiveShadows=false;skin.updateWhenOffscreen=true;
  skin.quality=SkinQuality.Bone4;
  skin.localBounds=new Bounds(Vector3.up, new Vector3(2.8f,2.8f,2.8f));
  Wear(host?"Elder":"PassengerFar");
 }
 void Wear(string id){
  if(!patterns.TryGetValue(id,out Mesh m)){
   m=Cut(id,reference);
   patterns.Add(id,m);
  }
  skin.sharedMesh=m;
  // Unity resets the local bound when replacing the shared LOD mesh.
  skin.localBounds=new Bounds(Vector3.up*.96f,new Vector3(2.8f,2.8f,2.8f));
 }
 public void Tick(bool seated){
  if(owner)return;
  if(!eye)eye=Camera.main;
  bool near=eye&&(eye.transform.position-root.position).sqrMagnitude<(close?144:95);
  if(close!=near){close=near;Wear(near?"Passenger":"PassengerFar");}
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
  var bones=new BoneWeight[n];var tri=new int[f];
  r.BaseStream.Position=4;
  Vector3 Read()=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
  int first=0,cur=0;
  for(int a=0;a<count;a++){
   string part=r.ReadString();int v=r.ReadInt32(),i=r.ReadInt32();
   for(int j=first;j<first+v;j++){
    pts[j]=Read();nor[j]=Read();tex[j]=Read();bones[j]=Weights(part,pts[j]);
   }
   for(int j=0;j<i;j++)tri[cur++]=first+r.ReadInt32();
   first+=v;
  }
  var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32,vertices=pts,normals=nor};
  mesh.SetUVs(0,tex);mesh.SetUVs(1,pts);mesh.triangles=tri;
  mesh.bindposes=poses;mesh.boneWeights=bones;
  mesh.bounds=new Bounds(Vector3.up,new Vector3(2.8f,2.8f,2.8f));
  Resources.UnloadAsset(source);return mesh;
 }
}
