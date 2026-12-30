using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.IO;
using System.Linq;
class RailImport:AssetPostprocessor{
 bool Rail=>assetPath.StartsWith("Assets/Resources/Licensed/");
 void OnPreprocessAudio(){
  if(!Rail)return;
  var m=(AudioImporter)assetImporter;
  var s=m.defaultSampleSettings;s.compressionFormat=AudioCompressionFormat.Vorbis;s.quality=.8f;s.loadType=AudioClipLoadType.Streaming;m.defaultSampleSettings=s;
 }
 void OnPreprocessTexture(){
  if(assetPath.StartsWith("Assets/Resources/Atmosphere/")){
   var a=(TextureImporter)assetImporter;
   bool sky=assetPath.EndsWith(".hdr");
   a.maxTextureSize=sky||assetPath.Contains("_4k.")?4096:2048;a.textureShape=TextureImporterShape.Texture2D;
   a.mipmapEnabled=true;a.anisoLevel=8;a.filterMode=FilterMode.Trilinear;
   a.sRGBTexture=assetPath.Contains("_diff_");
   a.textureCompression=TextureImporterCompression.CompressedHQ;
   return;
  }
  if(!Rail)return;
  var t=(TextureImporter)assetImporter;
  t.maxTextureSize=assetPath.Contains("Galaxy")?4096:2048;t.anisoLevel=8;t.mipmapEnabled=true;
  t.textureCompression=TextureImporterCompression.CompressedHQ;
  if(assetPath.Contains("LeatherN"))t.textureType=TextureImporterType.NormalMap;
 }
 void OnPreprocessModel(){
  if(!Rail||!assetPath.EndsWith("/Morgan.fbx"))return;
  var m=(ModelImporter)assetImporter;
  var map=new List<HumanBone>();
  void Add(string h,string b)=>map.Add(new HumanBone{humanName=h,boneName=b+"_jnt",limit=new HumanLimit{useDefaultValues=true}});
  Add("Hips","hip_m");Add("Spine","spine01_m");Add("Chest","spine03_m");Add("Neck","neck01_m");Add("Head","head_m");
  foreach(string d in new[]{"Left","Right"}){
   string s=d=="Left"?"_l":"_r";
   Add(d+"Shoulder","clavicle"+s);Add(d+"UpperArm","shoulder"+s);Add(d+"LowerArm","elbow"+s);Add(d+"Hand","wrist"+s);
   Add(d+"UpperLeg","thigh"+s);Add(d+"LowerLeg","knee"+s);Add(d+"Foot","ankle"+s);Add(d+"Toes","ball"+s);
  }
  m.animationType=ModelImporterAnimationType.Human;m.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
  var descr=m.humanDescription;descr.human=map.ToArray();m.humanDescription=descr;
 }
 public static void Inspect(){
  var log=new List<string>();
  foreach(string path in AssetDatabase.GetAllAssetPaths().Where(p=>p.Contains("/Licensed/")&&(p.EndsWith(".fbx")||p.EndsWith(".obj")))){
   var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(!model)continue;
   var o=GameObject.Instantiate(model);
   log.Add(Path.GetFileName(path)+" human="+(o.TryGetComponent<Animator>(out var animator)&&animator.isHuman)+" anim="+string.Join(",",AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Select(a=>a.name+" humanMotion="+a.humanMotion+" len="+a.length)));
   foreach(var r in o.GetComponentsInChildren<Renderer>(true).Take(18))log.Add(" "+r.name+" "+r.bounds.center.ToString("F2")+" "+r.bounds.size.ToString("F2")+" "+string.Join("/",r.sharedMaterials.Select(m=>m?m.name:"-")));
   if(path.Contains("Dublin")||path.Contains("Throne")){
    foreach(var filter in o.GetComponentsInChildren<MeshFilter>()){
     var points=filter.sharedMesh.vertices.Select(v=>filter.transform.TransformPoint(v)).ToArray();
     var back=points.Where(v=>v.y>points.Max(p=>p.y)*.9f).ToArray();
     log.Add("Top "+filter.name+" "+(back.Aggregate(Vector3.zero,(a,b)=>a+b)/back.Length).ToString("F4"));
    }
   }
   GameObject.DestroyImmediate(o);
  }
  File.WriteAllLines("../work/inventory.txt",log);
 }
}
