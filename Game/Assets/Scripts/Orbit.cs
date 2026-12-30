using UnityEngine;
using static UnityEngine.Mathf;
using static Workshop;
public sealed partial class District {
 readonly Transform[] discs=new Transform[12];
 void Airlanes(){
  var b=new Workshop();
  b.Disk(up*(-1.19f),1.18f,4.31f,.81f,.21f,4,0,56);
  b.Disk(up*(-.38f),4.31f,5.98f,.31f,.4f,24,0,64);
  b.Disk(up*(-.07f),5.98f,5.83f,.22f,.21f,4,0,64);
  b.Disk(up*.15f,5.83f,2.72f,.63f,.35f,24,0,64);
  b.Disk(up*.78f,2.72f,2.21f,.36f,.11f,4,0,48);
  for(int j=0;j<7;j++){
   float r(float a)=>2.22f*Sqrt(1-a*a/49f);
   b.Disk(up*(1.14f+j*.17f),r(j),r(j+1),.17f,.14f,7,0,48);
  }
  b.Ring(up*.794f,2.67f,.078f,.07f,.27f,9,1.7f,56);
  b.Ring(Vector3.zero,5.98f,.056f,.051f,.36f,15,1.5f,72);
  b.Ring(up*(-1.14f),1.63f,.15f,.055f,.26f,9,2.17f,40);
  for(int i=0;i<32;i++){
   float a=i*PI/16;
   var v=new Vector3(Cos(a),0,Sin(a));
   b.Beam(v*3.07f+up*.71f,v*5.71f+up*.18f,.036f,.064f,.12f,4);
   b.Beam(v*4.31f-up*.402f,v*5.18f-up*.229f,.119f,.06f,.35f,i%4==0?9:15,i%4==0?2.3f:.45f);
  }
  Mesh model=b.Make("Arc • radial hull");
  for(int i=0;i<discs.Length;i++){
   var node=discs[i]=Part("Orbital tender",model,glassCity,outside).transform;
   node.localScale=Vector3.one*(.52f+.176f*(i%4));
  }
 }
 void Drift(){
  for(int i=0;i<discs.Length;i++){
   float t=phase*Tau/600;
   float a=i*2.39996f+t*(i%2==0?3:-2);
   float r=251f+(i%3)*13f+6*Sin(a*4);
   float wave=t*(6+i%3)+i*3.32f;
   var pos=new Vector3(-r*Cos(a),78+14*Sin(wave)+5*(i%4),r*Sin(a));
   if(i%3==0)pos.y=55+43*Sin(wave);
   discs[i].localPosition=pos;
   discs[i].localRotation=Quaternion.Euler(6*Cos(wave),a*Rad2Deg+Time.time*12,10*Sin(wave+.28f));
  }
 }
}
