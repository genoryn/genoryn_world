using System.Collections;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using Bone=UnityEngine.HumanBodyBones;

// Offline playback only. Run ten real Visitor instances, including the taller
// host, along the same character path as a live room, at a fixed simulation dt.
public partial class Genoryn {
 IEnumerator ActingReview(){
  Time.captureFramerate=30;
  Application.runInBackground=true;
  storm.sheltered=false;storm.reviewRain=.52f;storm.flashAt=Time.time+360;
  bool film=Env("ACTING")=="2";
  int errors=0,frame=0,checkedPoses=0;
  void Check(bool ok,string what){
   if(!ok&&++errors<=8)Debug.LogError("Acting FAIL "+what);
  }
  var buffer=RenderTexture.GetTemporary(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,1);
  var tex=new Texture2D(buffer.width,buffer.height,TextureFormat.RGB24,false);
  void Capture(string name=null){
   if(!film&&name==null)return;
   var old=RenderTexture.active;eye.targetTexture=buffer;eye.Render();RenderTexture.active=buffer;
   tex.ReadPixels(new Rect(0,0,buffer.width,buffer.height),0,0,false);
   eye.targetTexture=null;RenderTexture.active=old;
   if(name!=null)File.WriteAllBytes(Path.Combine(reviewDir,name+".png"),tex.EncodeToPNG());
   if(film)File.WriteAllBytes(Path.Combine(reviewDir,(frame++).ToString("0000")+".jpg"),tex.EncodeToJPG(95));
  }
  var people=new Visitor[10];
  var rig=new Animator[10];
  for(int i=0;i<10;i++){
   Vector3 p=District.RampExit(200+i);
   people[i]=new Visitor(new Person{id=13+i,x=p.x,y=p.y,z=p.z,keeper=i==7,yaw=i%2==0?95:-95});
  }
  void Tick(float phase){
   city.phase=phase;city.SetRideLoad(occupied,0,0);city.Animate();
   foreach(var g in people)g.Tick(eye.transform.position,false,1,city);
  }
  void Look(Vector3 pos,Vector3 target,float fov){
   eye.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(target-pos));
   eye.fieldOfView=fov;
  }
  void Track(int i,Vector3 offset,Vector3 target,float fov){
   Transform car=people[i].body;
   eye.transform.SetPositionAndRotation(car.TransformPoint(offset),car.rotation*Quaternion.LookRotation(target-offset));
   eye.fieldOfView=fov;
  }
  float maxPelvis=0,maxGrip=0,maxAnkle=0,peakRoot=0;
  void Measure(int i,bool locked){
   int n=200+i;
   var root=people[i].body;
   Vector3 P(Bone b)=>root.InverseTransformPoint(rig[i].GetBoneTransform(b).position);
   var hip=P(Bone.Hips);
   maxPelvis=Max(maxPelvis,Abs(hip.y-.71f)+Abs(hip.z+.041f));
   Check(Vector3.Distance(root.position,city.PassengerPoint(n))<.003f&&Quaternion.Angle(root.rotation,city.CarAttitude(n))<.09f,"car anchor "+n);
   Check(hip.y>.687f&&hip.y<.749f&&Abs(hip.z)<.074f,"hip "+n+" "+hip);
   for(int s=-1;s<=1;s+=2){
    var boot=P(s<0?Bone.LeftFoot:Bone.RightFoot);
    var knee=P(s<0?Bone.LeftLowerLeg:Bone.RightLowerLeg);
    var hand=P(s<0?Bone.LeftHand:Bone.RightHand);
    var floor=boot.y-city.CushionDrop(n)-District.Footwell;
    maxAnkle=Max(maxAnkle,Abs(floor-(i==7?.108f:.099f)));
    Check(floor>.063f&&floor<.135f&&boot.z>.37f&&boot.z<.48f,"boot "+n+" "+boot);
    Check(knee.z>.29f&&knee.z<.57f&&knee.y<.81f&&knee.y>.60f,"knee "+n+" "+knee);
    if(locked){
     float error=Vector3.Distance(hand,District.Grip(s)+new Vector3(0,city.CushionDrop(n)+.036f,-.048f));
     maxGrip=Max(maxGrip,error);
     Check(error<.05f,"grip "+n+" "+error);
    }
   }
   checkedPoses++;
  }
  Look(new(15.36f,5.73f,-9.77f),new(17.85f,5.49f,-12.85f),49);
  for(int j=0;j<26;j++){Tick(178);yield return null;}
  for(int i=0;i<10;i++){
   rig[i]=people[i].body.GetComponentInChildren<Animator>();
   people[i].hall=200+i;occupied.Add(200+i);
  }
  Vector3 last=people[0].body.position;
  for(int j=0;j<61;j++){
   Tick(179);
   peakRoot=Max(peakRoot,Vector3.Distance(people[0].body.position,last));last=people[0].body.position;
   yield return new WaitForEndOfFrame();
   Capture(j==15?"Entry":j==24?"Clear":j==29?"Bend":null);
  }
  for(int i=0;i<10;i++)Measure(i,false);
  Look(new(15.95f,5.81f,-10.73f),new(18.14f,5.42f,-12.32f),45);Capture("Boarded");
  Look(new(15.42f,5.43f,-11.96f),new(17.69f,5.31f,-12.28f),48);Capture("Profile");
  Look(new(17.13f,6.32f,-11.19f),new(17.67f,5.11f,-11.81f),56);Capture("Yoke");
  for(int i=0;i<47;i++){
   Tick(191.6f+i/30f);
   Track(0,new(-1.24f,1.57f,1.16f),new(.41f,1.02f,.08f),46);
   yield return new WaitForEndOfFrame();
   Capture(i==40?"Locked":null);
  }
  for(int j=0;j<=600;j++){
   float t=j*.1f;
   Tick(193+Min(t,59.99f));
   Track(0,new(-1.48f,1.17f,1.55f),new(.35f,1.04f,0),46);
   yield return new WaitForEndOfFrame();
   for(int i=0;i<10;i++)Measure(i,city.Locked>.999f);
   if(j==91)Capture("Dive");
   if(j==409)Capture("Low");
   if(film&&j==600){
    for(int k=0;k<153;k++){
     Tick(199.1f+k/30f);
     float u=k/152f;
     Track(0,new(-1.54f+.63f*u,1.34f+.34f*u,1.53f),new(.36f,1.04f,0),48);
     yield return new WaitForEndOfFrame();
     Capture();
    }
   }
   if(j==349)Capture("Spiral");
   if(j==174){
    Track(7,new(1.43f,1.42f,1.15f),new(-.23f,1.05f,.08f),44);Capture("Host");
   }
  }
  Check(people[0].Ready,"visitor activation");
  for(int j=0;j<8;j++){Tick(253);yield return null;}
  for(int i=0;i<10;i++){people[i].hall=0;people[i].dest=District.RampExit(200+i);}
  occupied.Clear();
  Look(new(15.36f,5.73f,-9.77f),new(17.85f,5.49f,-12.85f),49);
  last=people[0].body.position;
  for(int j=0;j<58;j++){
   Tick(253);
   peakRoot=Max(peakRoot,Vector3.Distance(people[0].body.position,last));last=people[0].body.position;
   yield return new WaitForEndOfFrame();
   Capture(j==13?"Rise":null);
  }
  Check(peakRoot<.148f,"board jump "+peakRoot);
  for(int i=0;i<10;i++){
   Check(Vector3.Distance(people[i].body.position,District.RampExit(200+i))<.01f,"exit "+i);
   people[i].Destroy();
  }
  var probe=new Visitor(new Person{id=33,z=1f});
  bool Hit(float distance)=>probe.Brush(new Vector3(0,0,1-distance),Vector3.forward*2,out _,out _);
  Check(Hit(.47f)&&!Hit(.34f)&&!Hit(.9f)&&Hit(.45f),"one impact per approach");
  probe.hall=1;Check(!Hit(.25f),"do not bump a seated guest");
  probe.Destroy();
  city.phase=358;city.Animate();
  storm.sheltered=true;
  var subject=new Rider(false,18);
  Vector3 anchor=District.Chair(1);
  Vector3 landing=District.Landing(1);
  int beats=0;
  Vector3 previous=Vector3.zero;
  float worst=0;
  for(int j=0;j<346;j++){
   float p=Clamp01((j-79)/30f)-Clamp01((j-302)/30f);
   var walk=Max(0,50-j);
   Vector3 basePoint=District.SeatPath(1,landing,p)-Vector3.forward*(walk*.062f);
   subject.transform.SetPositionAndRotation(basePoint,Quaternion.identity);
   float voice=j>=114&&j<295?.54f+.32f*Sin(j*1.81f):0;
   if(j==50)subject.Contact(Vector3.forward,.84f);
   subject.Animate(walk>0?1.86f:0,j>=79&&j<302?1:0,0,voice,p>0?District.Lowering(1,p):-1);
   if(j<78)Look(basePoint+new Vector3(1.91f,1.28f,1.45f),basePoint+Vector3.up*.94f,49);
   else Look(anchor+new Vector3(1.46f,1.39f,1.76f),anchor+new Vector3(0,j>=114&&j<300?1.03f:.88f,.12f),j>=114&&j<300?34:49);
   Vector3 wrist=subject.Wrist(0);
   if(j>116&&j<295){
    float distance=Vector3.Distance(previous,wrist);
    if(distance>.005f)beats++;
    worst=Max(worst,distance);
   }
   previous=wrist;
   yield return new WaitForEndOfFrame();
   Capture(j==52?"Contact":j==97?"Sit":j==148?"Speaker":j==219?"Talk":j==320?"Stand":null);
  }
  for(int n=200;n<=209;n++){
   var entry=District.RampExit(n);
   var q=District.SeatPath(n,entry,.5f);
   Check(float.IsFinite(q.y)&&q.y>=District.Deck&&q.z>District.Chair(n).z+.38f,"footwell");
   Check(Vector3.Distance(District.SeatPath(n,entry,0),entry)<.001f,"ramp");
   Check(Vector3.Distance(District.SeatPath(n,entry,1),District.RideSeat(n)+Vector3.up*District.LiftOf(n))<.001f,"pad");
  }
  Check(beats>=24&&worst<.12f,"speech articulation "+beats+" peak "+worst);
  subject.Dispose();Destroy(subject.transform.gameObject);
  RenderTexture.ReleaseTemporary(buffer);Destroy(tex);
  Time.captureFramerate=0;
  Debug.Log($"Acting review: poses={checkedPoses} hip={maxPelvis:F4} grip={maxGrip:F4} ankle={maxAnkle:F4} board={peakRoot:F4} speech={beats} wrist={worst:F4} errors={errors}");
  Application.Quit(errors==0?0:1);
 }
}
