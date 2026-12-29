using UnityEngine;
using System.Collections.Generic;
using static Workshop;
using static UnityEngine.Mathf;

public static class Fittings {
 static Dictionary<string,Material> materials=new();
 static Dictionary<string,GameObject> originals=new();
 public static Material Fabric(string texture,float light=0){
  string key=texture+light;
  if(materials.TryGetValue(key,out var m))return m;
  m=new Material(Resources.Load<Shader>("Liner"));m.name=texture;
  m.enableInstancing=true;
  if(texture=="Bands")m.SetFloat("_Bands",1);
  else if(texture!="")m.mainTexture=Resources.Load<Texture>("Licensed/"+texture);
  m.SetFloat("_Light",light);
  if(texture=="Black"||texture=="Pearl"){m.SetTexture("_Grain",Resources.Load<Texture>("Licensed/LeatherN"));m.SetFloat("_Leather",1);}
  if(texture=="Alloy")m.SetFloat("_Alloy",1);
  if(texture=="Accessories")m.SetTexture("_Emit",Resources.Load<Texture>("Licensed/Signal"));
  if(texture=="CrateA")m.SetTexture("_Emit",Resources.Load<Texture>("Licensed/CrateE"));
  return materials[key]=m;
 }
 public static Transform Put(string name,Transform root,Vector3 foot,float height,float yaw,string tex,float width=0,float depth=0){
  string key=name+tex;
  if(!originals.TryGetValue(key,out var prefab)){
   var source=Resources.Load<GameObject>("Licensed/"+name);
   var obj=UnityEngine.Object.Instantiate(source);obj.SetActive(false);
   prefab=originals[key]=Node(name+" • template");prefab.SetActive(false);obj.transform.SetParent(prefab.transform,false);
   obj.SetActive(true);
   var bounds=new Bounds();bool first=true;
   foreach(var r in obj.GetComponentsInChildren<Renderer>(true)){
    if(name=="Gate"&&r.bounds.center.z>.08f){r.enabled=false;continue;}
    if(first){bounds=r.bounds;first=false;}else bounds.Encapsulate(r.bounds);
    string t=tex;
    if(name=="Dublin"&&r.name=="legs")t="Iron";
    if(name=="Throne"&&r.name!="Plane189")t="Iron";
    if(name=="Rack"&&r.name.Contains("PC"))t="Techware";
    r.sharedMaterial=Fabric(t,r.name.ToLower().Contains("bulb")?.48f:0);
    r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
   }
   var scl=1f/bounds.size.y;
   obj.transform.localScale*=scl;
   obj.transform.localPosition-=scl*new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
  }
  Transform instance=UnityEngine.Object.Instantiate(prefab,root,false).transform;
  instance.localScale=new Vector3(height,height,height);
  if(width>0||depth>0){
   Bounds bounds=new();bool first=true;
   foreach(var r in instance.GetComponentsInChildren<Renderer>(true)){
    if(!r.enabled)continue;
    if(first){bounds=r.bounds;first=false;}else bounds.Encapsulate(r.bounds);
   }
   instance.localScale=new Vector3(width>0?height*width/bounds.size.x:height,height,depth>0?height*depth/bounds.size.z:height);
  }
  instance.localPosition=foot;instance.localRotation=Quaternion.Euler(0,yaw,0);
  instance.gameObject.SetActive(true);return instance;
 }
 public static void Laptop(Transform root,Vector3 pos,int dir){
  var t=Put("Laptop",root,pos,.39f,dir,"Keys");
  var a=GameObject.CreatePrimitive(PrimitiveType.Quad);UnityEngine.Object.Destroy(a.GetComponent<Collider>());
  a.transform.SetParent(t,false);
  a.transform.localPosition=new(0,.526f,-.461f);
  a.transform.localRotation=Quaternion.Euler(10,180,0);a.transform.localScale=new(1.25f,.779f,1);
  a.GetComponent<Renderer>().sharedMaterial=Fabric("Website",1);
 }
}
