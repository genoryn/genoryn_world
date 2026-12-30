using UnityEngine;
using static UnityEngine.Mathf;
using static Workshop;
public sealed partial class District {
 readonly Transform[] scouts=new Transform[14];
 void Patrol(){
  var master=Drone(outside);
  var b=new Workshop();
  for(int i=-1;i<=1;i+=2){
   b.Box(0,.1f,i*1.54f,3.81f,.19f,.08f,.19f,8,3.2f);
   b.Box(i*2.43f,.03f,0,.09f,.28f,2.37f,.25f,9,2.42f);
   b.Box(i*1.84f,.79f,0,.072f,.174f,2.47f,.22f,8,1.25f);
  }
  // Finned heat sinks, paired search optics and two suspension skids.
  for(int s=-1;s<=1;s+=2){
   b.Box(s*1.53f,-.93f,.08f,.24f,.71f,2.35f,.22f,4);
   b.Box(s*1.53f,-1.34f,0,.32f,.19f,3.37f,.15f,4);
   b.Box(s*1.53f,-1.38f,1.71f,.26f,.15f,.04f,.17f,8,2.49f);
   for(int k=0;k<7;k++)b.Box(s*.93f,.81f,-1.16f+.31f*k,.83f,.21f,.11f,.29f,4);
   for(int z=-1;z<=1;z+=2){
    var hub=new Vector3(s*3,.56f,z*2);
    b.Disk(hub,.69f,.53f,.31f,.18f,4,0,16);
    b.Ring(hub+up*.33f,.48f,.062f,.048f,.14f,8,1.48f,20);
    b.Ring(hub-up*.59f,1.54f,.075f,.14f,.16f,4,0,30);
    b.Ring(hub-up*.69f,1.12f,.091f,.05f,.16f,8,2.1f,30);
   }
  }
  b.Disk(new(0,-4.12f,0),.42f,.57f,.1f,.22f,8,3.25f,14);
  b.Build("Running lights",master);
  var beam=new Workshop();
  beam.Disk(new(0,-51f,0),9.41f,.62f,47f,.1f,1,0,18);
  beam.Build("Inspection light",master,Weather.Mat("Sounding"));
  for(int i=0;i<scouts.Length;i++){
   scouts[i]=i==0?master:UnityEngine.Object.Instantiate(master,outside,false);
   scouts[i].localScale=Vector3.one*(i%3==0?.46f:.31f);
  }
 }
 readonly Vector3[] offsetJet=new Vector3[2],jetVelocity=new Vector3[2];
 float attention,thunder,precipitation;
 Vector3 watcher;
 public void Observe(Vector3 p,bool audible,float rain,float lastFlash){
  watcher=p;
  float dt=Min(.05f,Time.deltaTime);
  float offer=Docked&&p.x>9?InverseLerp(9,18,p.x)*(audible?1:.43f):0;
  attention=MoveTowards(attention,offer,dt*(offer>attention?.95f:.28f));
  float elapsed=Time.time-lastFlash;
  thunder=MoveTowards(thunder,elapsed>=0&&elapsed<.46f?1:0,dt*1.53f);
  precipitation=Clamp01(rain);
 }
 void Fly(){
  // Distinct flight levels and loops independent of the passenger camera.
  for(int i=0;i<scouts.Length;i++){
   if(i<2){
    // Two local shuttles patrol the approach, safely outside the railing.
    float f=(phase-540)*PI/15+i*PI;
    float sign=i==0?1:-1;
    scouts[i].localPosition=new(-radius+39+6*Sin(f),58+10.45f+sign*2.65f+1.35f*Sin(f),-15+sign*21+11*Cos(f));
    scouts[i].localRotation=Quaternion.Euler(-3*Cos(f),Atan2(6*Cos(f),-11*Sin(f))*Rad2Deg,9*Sin(f));
    var craft=scouts[i];
    craft.localScale=Vector3.one*(i==0?.51f:.39f);
    // Keep an unoccupied buffer outside the outer parapet, split approaches by altitude.
    float response=attention*InverseLerp(30,4,Abs(watcher.z-craft.position.z));
    float lift=thunder*(2.3f+i)+precipitation*.21f*Sin(f*13+sign);
    Vector3 shift=new(-response*Min(3.45f,6+6*Sin(f))+thunder*3,lift-response*1.2f,response*Clamp(watcher.z-craft.position.z,-4,4));
    offsetJet[i]=Vector3.SmoothDamp(offsetJet[i],shift,ref jetVelocity[i],.62f,4f,Min(Time.deltaTime,.05f));
    craft.localPosition+=offsetJet[i];
    if(response>.001f){
     var aim=watcher+Vector3.up*1.6f-craft.position;
     if(aim.sqrMagnitude>1)craft.rotation=Quaternion.Slerp(craft.rotation,Quaternion.LookRotation(aim),response*.82f);
    }
    craft.localRotation*=Quaternion.Euler(jetVelocity[i].y*2,0,-jetVelocity[i].x*3);
    continue;
   }
   float a=phase*PI/300*(i%2==0?2:-3)+i*2.39996f;
   float range=(i%3==0?273:294)-5*Sin(a*4+i);
   float wave=phase*(Tau/600)*(13+i%5)+i*5.19f;
   float y=i%4==0?71+6*Sin(wave):43+32*Sin(wave)+3*Sin(a*9+i);
   float climb=i%4==0?1:Cos(wave);
   var d=scouts[i];
   d.localPosition=new(-range*Cos(a),y,range*Sin(a));
   d.localRotation=Quaternion.Euler(-12*climb+3*Cos(a*9+i),a*Rad2Deg+(i%2==0?0:180),-5+5*Sin(a*4));
  }
 }
 void ServerGallery(Transform t,Workshop b,int s){
  Loom(b,s);
  b.Box(s*6.81f,.102f,-16,1.35f,.203f,6.43f,.17f,4);
  b.Box(s*6.81f,3.1f,-16,1.35f,.24f,6.43f,.16f,4);
  for(int h=0;h<2;h++){
   b.Box(s*6.115f,h==0?.145f:3.04f,-16,.052f,.029f,6.36f,.19f,8,.94f);
   b.Box(s*6.12f,h==0?.085f:3.13f,-16,.056f,.012f,6.36f,.19f,9,1.14f);
  }
  var grilles=new Workshop();
  for(int k=0;k<6;k++){
   float z=-18.65f+k*1.06f;
   Fittings.Put("Rack",t,new(s*6.86f,.202f,z),2.71f,s*90,"Control",.93f,1.01f);
   b.Box(s*6.309f,1.56f,z,.067f,2.76f,.963f,.1f,7);
   for(int side=-1;side<=1;side+=2){
    b.Box(s*6.24f,1.59f,z+side*.489f,.111f,2.79f,.054f,.28f,4);
    b.Box(s*6.18f,1.58f,z+side*.489f,.015f,2.59f,.009f,.17f,8,.39f);
   }
   for(int j=0;j<14;j++){
    float y=.321f+j*.166f;
    Blade(grilles,s,j,k,y,z);
    b.Box(s*6.258f,y,z,.047f,.151f,.849f,.143f,4);
    b.Box(s*6.225f,y,z-.063f,.029f,.085f,.609f,.14f,7);
    for(int led=0;led<3;led++)b.Box(s*6.208f,y,z+.279f+led*.044f,.018f,.026f,.023f,.11f,led==0?8:9,(j*5+k+led)%3==0?.08f:1.53f);
    if((j+2*k)%4==0)b.Box(s*6.205f,y,z-.078f,.026f,.012f,.453f,.17f,9,.91f);
   }
   b.Box(s*6.244f,2.732f,z,.045f,.257f,.85f,.19f,4);
   Workshop.Sign("GNR   /   "+(k+1+(s>0?6:0)).ToString("00"),new(s*6.203f,2.738f,z),.097f,s*90,t);
  }
  grilles.Build("Air returns and indicators",t);
 }
}
