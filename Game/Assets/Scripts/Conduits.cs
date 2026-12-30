using UnityEngine;
using static UnityEngine.Mathf;
using static Workshop;
using System.Collections.Generic;

public sealed partial class District {
 readonly Dictionary<Transform,(Transform car,float offset)> hoists=new();
 Mesh lift,gantry;
 void FitLifts(){
  if(!lift){
   var b=new Workshop();
   b.Box(0,0,0,2.56f,3.7f,1.73f,.12f,4);
   b.Box(0,.23f,.91f,2.23f,2.52f,.19f,.17f,5);
   for(int s=-1;s<=1;s+=2){
    b.Box(0,1.66f*s,0,2.74f,.22f,2.01f,.22f,8,.97f);
    b.Box(s*1.231f,.02f,.98f,.15f,3.21f,.101f,.22f,9,1.84f);
    b.Box(s*1.26f,.19f,0,.116f,1.64f,1.18f,.12f,9,.92f);
   }
   for(int j=-2;j<=2;j++)b.Box(j*.43f,.28f,1.041f,.073f,2.41f,.061f,.22f,4);
   for(int k=0;k<5;k++)b.Box(0,-.64f+k*.17f,1.053f,2.28f,.035f,.044f,.18f,4);
   b.Box(0,1.21f,1.055f,1.87f,.115f,.04f,.29f,15,1.31f);
   for(int k=-1;k<=1;k++){
    b.Box(k*.74f,-1.44f,1.02f,.59f,.18f,.028f,.17f,4);
    b.Box(k*.74f,-1.44f,1.053f,.49f,.032f,.029f,.25f,9,.51f);
   }
   lift=b.Make("Panoramic express");
  }
  foreach(var pair in sites){
   var tower=pair.Value;if(hoists.ContainsKey(tower))continue;
   Vector3 p=tower.localPosition;p.y=0;
   var normal=p.normalized*(p.magnitude>330?-1:1);
   var frame=Node("Lift rails",tower).transform;
   var turn=Quaternion.Inverse(tower.localRotation);
   frame.localRotation=turn*Quaternion.LookRotation(normal);
   frame.localPosition=turn*normal*13;
   if(!gantry){
   var b=new Workshop();
   for(int s=-1;s<=1;s+=2){
    b.Box(1.48f*s,53,0,.22f,79,.55f,.19f,4);
    b.Box(1.48f*s,53,.31f,.075f,79,.057f,.24f,8,.49f);
    for(int j=0;j<7;j++)b.Box(1.48f*s,15+12.8f*j,-4.9f,.21f,.36f,9.8f,.17f,4);
   }
   for(int j=0;j<37;j++){
    float y=16+j*2.036f;
    b.Box(0,y,-.57f,3.05f,.061f,.19f,.19f,4);
    b.Box(-1.5f,y,.371f,.155f,.039f,.082f,.24f,9,j%4==0?1.32f:.26f);
   }
   b.Box(0,92.41f,0,3.39f,.51f,2.86f,.13f,4);
    gantry=b.Make("Gantry");
   }
   Part("Gantry",gantry,glassCity,frame);
   var car=Part("Express",lift,glassCity,frame).transform;
   hoists[tower]=(car,(uint)slots[pair.Key]*.618034f);
  }
 }
 public Vector3 LiftView(out Vector3 aim){
  foreach(var v in hoists){
   var cabin=v.Value.car;
   if(cabin.position.y< -18||cabin.position.y>55)continue;
   aim=cabin.position;
   return aim+cabin.forward*22+Vector3.up*7+cabin.right*12;
  }
  aim=outside.TransformPoint(up*50);return aim+Vector3.forward*100;
 }
 void DriveLifts(){
  foreach(var item in hoists){
   var (car,offset)=item.Value;
   float phaseLift=Repeat(Time.time*(.019f+.008f*Repeat(offset,1))+offset,1);
   float f=SmoothStep(0,1,InverseLerp(.074f,.453f,Min(phaseLift,1-phaseLift)));
   car.localPosition=up*(15+75*f);
   car.localScale=new(1,1/item.Key.localScale.y,1);
  }
 }
 // Keep the braided looms in the raised tray and behind the server plinth.
 static void Loom(Workshop w,int s){
  for(int bundle=0;bundle<3;bundle++){
   for(int k=0;k<7;k++){
    float h=k*2.4f+bundle;
    Vector3 At(float u){
     float wave=Sin(PI*u);
     float x=6.29f+.059f*k-wave*(.54f+.098f*k+.096f*Sin(13*u+h));
     float y=3.62f+.145f*Cos(h)-wave*(.21f+.047f*k+.091f*Cos(13*u+h));
     float z=-19.2f+bundle*2.12f+2.12f*u;
     return new(s*x,y,z);
    }
    var p=At(0);
    for(int i=1;i<=18;i++){
     var q=At(i/18f);float r=k%3==0?.027f:.055f;
     w.Beam(p,q,r,r,.17f,k%3==0?(k==3?8:9):4,k%3==0?.51f:0);
     p=q;
    }
   }
   w.Box(s*6.47f,3.49f,-19.2f+bundle*2.12f,.68f,.69f,.083f,.14f,4);
  }
  for(int k=0;k<5;k++){
   Vector3 prev=new(s*6.27f,.21f,-19.04f);
   for(int j=1;j<=88;j++){
    float f=j/88f;
    Vector3 p=new(s*(6.24f-Sin(f*PI)*(.28f+.108f*Sin(24*f+2*k)+.061f*Sin(14*f))),.039f+.03f*Sin(f*28+k)+.174f*Pow(Abs(f*2-1),15),-19.04f+6.06f*f);
    float size=k%2==0?.041f:.019f;
    w.Beam(prev,p,size,size,.13f,k%2==0?4:(k==3?9:8),k%2==0?0:.94f);prev=p;
   }
  }
 }
}
