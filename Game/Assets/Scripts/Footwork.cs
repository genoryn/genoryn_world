using UnityEngine;
using static UnityEngine.Mathf;
public partial class Genoryn {
 float inertialRoll,foreTilt,heave,verticalSpeed,softY,landing;
 Vector3 lastPace;
 bool floorInit;
 Vector3 Suspension(Vector3 pos,float seat,float dt){
  if(!floorInit||Abs(pos.y-softY)>1.32f){softY=pos.y;verticalSpeed=0;floorInit=true;}
  float target=pos.y;
  bool stairs=Abs(player.z)<4.85f&&Abs(player.x)<1.76f;
  if(stairs&&seat<.01f){
   float tread=(player.z+4.8f)/.4f;
   float foot=Clamp(Floor(tread)+SmoothStep(0,1,InverseLerp(.07f,.54f,Repeat(tread,1))),0,24);
   target+=Clamp((foot*District.Deck/24-player.y)*.39f,-.043f,.05f);
  }
  softY=SmoothDamp(softY,target,ref verticalSpeed,stairs?.068f:.027f,7.4f,dt);
  Vector3 dv=Vector3.ClampMagnitude((walking-lastPace)/Max(.003f,dt),14);
  lastPace=walking;
  Quaternion basis=Quaternion.Euler(0,yaw,0);
  float roll=Vector3.Dot(dv,basis*Vector3.right);
  float pitchAcc=Vector3.Dot(dv,basis*Vector3.forward);
  float follow=1-Exp(-dt*5.8f);
  inertialRoll=Lerp(inertialRoll,Clamp(-roll*.052f,-.69f,.69f),follow);
  foreTilt=Lerp(foreTilt,Clamp(pitchAcc*.055f,-.81f,.81f),follow);
  landing=MoveTowards(landing,0,dt*.17f);
  heave=Lerp(heave,landing,1-Exp(-dt*27));
  pos.y=softY-heave+.0019f*Sin(Time.time*1.69f)*(1-stride);
  return pos;
 }
}
public sealed partial class Weather {
 readonly Vector4[] soles=new Vector4[14],treads=new Vector4[14];
 int imprint;
 float wetShoe;
 public void PrintStep(int index,Vector3 p,Vector3 travel){
  var forward=Vector3.ProjectOnPlane(travel,Vector3.up).normalized;
  if(forward.sqrMagnitude<.1f)return;
  var side=Vector3.Cross(Vector3.up,forward);
  float foot=index%2==0?-1:1;
  Vector3 q=p+side*(.106f*foot)+forward*.046f;
  if(p.x>8.2f&&UnderRoof(p)<.5f)wetShoe=Clamp01(.5f+burst*.47f);
  else wetShoe*=.758f;
  if(wetShoe<.04f||p.y<4.39f)return;
  soles[imprint]=new Vector4(q.x,q.z,District.Deck,wetShoe);
  var f=Quaternion.Euler(0,foot*6,0)*forward;
  treads[imprint]=new Vector4(f.x,f.z,0,0);
  imprint=(imprint+1)%soles.Length;
  Shader.SetGlobalVectorArray("_Treads",treads);
 }
 void DryTraces(){
  float dt=Time.deltaTime;
  wetShoe=Max(0,wetShoe-dt*.054f);
  for(int i=0;i<soles.Length;i++){
   if(soles[i].w==0)continue;
   float rate=soles[i].x<8?.09f:.17f*burst;
   soles[i].w=Max(0,soles[i].w-rate*dt);
  }
  Shader.SetGlobalVectorArray("_Soles",soles);
 }
}
