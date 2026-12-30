using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

using static UnityEngine.Mathf;

// Batch each district into a small number of meshes. Surface parameters are per vertex.
public class Workshop {
 public static Material skin, pavement,railGlass;

 public static T Object<T>(string n, Transform parent=null) where T:Component{
  GameObject o=new GameObject(n);if(parent)o.transform.SetParent(parent,false);
  return o.AddComponent<T>();
 }
 public static GameObject Node(string n, Transform p=null){
  var o=new GameObject(n);if(p)o.transform.SetParent(p,false);return o;
 }
 public static GameObject Part(string name,Mesh mesh,Material mat,Transform parent){
  var mf=Object<MeshFilter>(name,parent);mf.sharedMesh=mesh;
  var mr=mf.gameObject.AddComponent<MeshRenderer>();mr.sharedMaterial=mat;
  mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;return mf.gameObject;
 }
 readonly List<Vector3> points=new(),normals=new(),info=new();
 readonly List<int> faces=new();
 public void Clear(){points.Clear();normals.Clear();info.Clear();faces.Clear();}
 public Mesh Make(string name){
  var m=new Mesh{name=name,indexFormat=points.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16};
  m.SetVertices(points);m.SetNormals(normals);m.SetUVs(0,info);m.SetTriangles(faces,0,true);
  m.UploadMeshData(true);return m;
 }
 public GameObject Build(string name,Transform parent=null, Material m=null){
  var obj=Part(name,Make(name),m??skin,parent);
  if(m==pavement)obj.layer=8;return obj;
 }
 public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float lum,int mat=0,float glow=0){
  int i=points.Count;var n=Vector3.Cross(b-a,c-a).normalized;var data=new Vector3(lum,mat,glow);
  points.Add(a);points.Add(b);points.Add(c);points.Add(d);
  for(int j=0;j<4;j++){normals.Add(n);info.Add(data);}
  faces.Add(i);faces.Add(i+1);faces.Add(i+2);faces.Add(i);faces.Add(i+2);faces.Add(i+3);
 }
 public void Box(float x,float y,float z,float w,float h,float d,float lum=.065f,int mat=0,float glow=0,float yaw=0){
  Vector3 r=new(Cos(yaw),0,-Sin(yaw)),f=new(Sin(yaw),0,Cos(yaw));
  Slab(new Vector3(x,y,z),r*w*.5f,Vector3.up*h*.5f,f*d*.5f,lum,mat,glow);
 }
 public void Slab(Vector3 p,Vector3 a,Vector3 b,Vector3 c,float l,int m=0,float g=0){
  Quad(p-a-b-c,p-a+b-c,p+a+b-c,p+a-b-c,l,m,g);
  Quad(p-a-b+c,p+a-b+c,p+a+b+c,p-a+b+c,l,m,g);
  Quad(p+a-b-c,p+a+b-c,p+a+b+c,p+a-b+c,l,m,g);
  Quad(p-a-b-c,p-a-b+c,p-a+b+c,p-a+b-c,l,m,g);
  Quad(p-a+b-c,p-a+b+c,p+a+b+c,p+a+b-c,l,m,g);
  Quad(p-a-b-c,p+a-b-c,p+a-b+c,p-a-b+c,l,m,g);
 }
 public void Beam(Vector3 p,Vector3 q,float w,float h,float lum,int mat=0,float glow=0){
  Vector3 s=q-p,r=Vector3.Cross(s,Abs(s.normalized.y)>.98f?Vector3.right:Vector3.up).normalized;
  Slab((p+q)*.5f,r*w*.5f,Vector3.Cross(r,s).normalized*h*.5f,s*.502f,lum,mat,glow);
 }
 public void Disk(Vector3 p,float low,float top,float h,float lum,int mat=0,float glow=0,int count=48){
  var up=Vector3.up*h;Vector3 v=Vector3.right;
  for(int i=1;i<=count;i++){
   float a=i*PI*2/count;Vector3 u=new(Cos(a),0,Sin(a));
   Quad(p+v*low,p+v*top+up,p+u*top+up,p+u*low,lum,mat,glow);
   Quad(p+up,p+u*top+up,p+v*top+up,p+up,lum,mat,glow);
   v=u;
  }
 }
 public void Ring(Vector3 p,float radius,float w,float h,float lum,int mat=0,float glow=0,int count=96){
  var v=p+Vector3.right*radius;
  for(int i=1;i<=count;i++){
   float a=i*PI*2/count;var u=p+new Vector3(Cos(a),0,Sin(a))*radius;
   Beam(v,u,w,h,lum,mat,glow);v=u;
  }
 }
 public static TextMesh Sign(string text,Vector3 pos,float height,float yaw,Transform parent=null){
  var s=Object<TextMesh>("Wayfinding",parent);s.font=Resources.Load<Font>("Grotesk");
  s.fontSize=110;s.characterSize=height*.105f;s.text=text;s.anchor=TextAnchor.MiddleCenter;
  s.alignment=TextAlignment.Center;var m=new Material(Resources.Load<Shader>("Sign"));m.mainTexture=s.font.material.mainTexture;
  s.GetComponent<MeshRenderer>().sharedMaterial=m;
  s.transform.localPosition=pos;s.transform.localRotation=Quaternion.Euler(0,yaw,0);return s;
 }
}
