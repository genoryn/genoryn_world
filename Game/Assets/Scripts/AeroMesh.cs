using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

// Smooth closed sections. Each surface shares the vertices around its seam.
// Profiles are in metres. Slot numbers match Coachwork.shader.
internal sealed class AeroMesh {
 internal const int Alloy=0,Carbon=1,Hide=2,Line=3,White=4,Glass=5,Steel=6,Brass=7,Rubber=8,Red=9,Stitch=10;
 readonly List<Vector3> p=new(),data=new();
 readonly List<int> ix=new();
 static float RoundPower(float v,float shape)=>Mathf.Sign(v)*Pow(Abs(v),shape);
 void Quad(int a,int b,int c,int d){ix.Add(a);ix.Add(b);ix.Add(c);ix.Add(c);ix.Add(d);ix.Add(a);}
 public int Count=>p.Count;
 public void Form(int start,Func<Vector3,Vector3> warp){
  for(int i=start;i<p.Count;i++)p[i]=warp(p[i]);
 }
 public void Sweep(int slot,int steps,int sides,Func<float,float,Vector3> point){
  int start=p.Count;
  for(int i=0;i<=steps;i++){
   float u=i/(float)steps;
   for(int j=0;j<sides;j++){
    float a=2*PI*j/sides;
    p.Add(point(u,a));data.Add(new(slot,u,Sin(a)));
    if(i==0)continue;
    int b=start+(i-1)*sides+j,c=start+(i-1)*sides+(j+1)%sides;
    Quad(b,c,c+sides,b+sides);
   }
  }
 }
 public void Pod(int slot,Vector3 center,Vector3 dims,float shape=.72f,float lean=0,int steps=14,int sides=24){
  Sweep(slot,steps,sides,(t,a)=>{
   float b=PI*(t-.5f),r=RoundPower(Max(.0001f,Cos(b)),shape);
   float h=r*RoundPower(Sin(a),shape)*dims.y;
   return center+new Vector3(r*RoundPower(Cos(a),shape)*dims.x,h,RoundPower(Sin(b),shape)*dims.z+h*lean);
  });
 }
 public void Rod(int slot,Vector3 a,Vector3 b,float radius,int sides=12){
  var axis=(b-a).normalized;
  var side=Vector3.Cross(axis,Abs(axis.y)>.97f?Vector3.right:Vector3.up).normalized;
  var top=Vector3.Cross(axis,side);
  Sweep(slot,3,sides,(u,angle)=>{
   float f=u<.5f?0:1;
   return Vector3.Lerp(a,b,f)+(side*Cos(angle)+top*Sin(angle))*(u==0||u==1?.0001f:radius);
  });
 }
 public void Tube(int slot,int steps,float radius,Func<float,Vector3> curve,int sides=10){
  Vector3 last=curve(0),a=Vector3.zero,b=Vector3.zero;
  Sweep(slot,steps,sides,(u,v)=>{
   if(v==0){
    last=curve(u);
    var tangent=(curve(Min(1,u+.001f))-curve(Max(0,u-.001f))).normalized;
    if(u==0)a=Abs(tangent.y)>.93f?Vector3.right:Vector3.up;
    b=Vector3.Cross(tangent,a).normalized;
    a=Vector3.Cross(b,tangent);
   }
   return last+radius*(a*Cos(v)+b*Sin(v));
  });
 }
 public GameObject Finish(string name,Transform parent,Material material,int layer=14){
  var m=new Mesh{name=name,indexFormat=p.Count>=65000?IndexFormat.UInt32:IndexFormat.UInt16};
  m.SetVertices(p);m.SetUVs(0,data);m.SetTriangles(ix,0);m.RecalculateNormals();m.UploadMeshData(true);
  var root=Workshop.Part(name,m,material,parent);root.layer=layer;return root;
 }
}
