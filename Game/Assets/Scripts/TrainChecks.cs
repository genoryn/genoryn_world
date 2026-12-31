using UnityEngine;
using System.Collections;
public partial class Genoryn{
 bool Travel(float x,float z){
  Vector3 to=new(x,0,z);
  for(int k=0;k<1200;k++){
   Vector3 v=to-player;v.y=0;
   if(v.magnitude<.034f)return true;
   Move(Vector3.ClampMagnitude(v,.086f));
  }
  return false;
 }
 IEnumerator Walktest(){
  yield return null;
  void Check(bool v,string name){if(!v)Debug.LogError("walk-test failed at "+name);}
  Check(Mathf.Abs(District.Travel(510)-4*District.Lap)<.02f&&District.Travel(590)==District.Travel(510),"rail alignment");
  Check(District.Travel(91)-District.Travel(90)>17&&District.Travel(1)<.5f,"cruise / acceleration");
  float low=1000,high=-1000,thin=2,heavy=-1,fastest=0;
  for(int i=0;i<2048;i++){
   float s=i*District.Lap/2048;
   var v=District.TrackPoint(s);
   low=Mathf.Min(low,v.y);high=Mathf.Max(high,v.y);
   fastest=Mathf.Max(fastest,Mathf.Abs((District.TrackPoint(s+1)-v).magnitude-1));
   float rain=Weather.Downpour(i*.2f);thin=Mathf.Min(thin,rain);heavy=Mathf.Max(heavy,rain);
  }
  Check(city.Clearance(),"clearance of crossing lamps, signal pulses and gantries");
  Check(low<21&&high>85&&fastest<.025f,"cloud descents and arc length");
  Check(thin>.36f&&thin<.52f&&heavy>1.35f&&heavy<1.5f,"rain variation");
  Check(Weather.UnderRoof(new(16,6,-15))<.01f&&Weather.UnderRoof(new(12,6,-7.64f))>.98f&&Weather.UnderRoof(new(17,5.72f,-23.54f))>.98f&&Weather.UnderRoof(new(22,6,-6))<.01f,"canopy cover");
  Check(District.MinerHeight(6,0)>District.MinerHeight(5,0)&&District.MinerHeight(60,7)>District.MinerHeight(60,6),"activity ranking");
  Debug.Log("walk-test route "+District.Lap+"m, altitude "+low+".."+high+", weather "+thin+".."+heavy+", max delta "+fastest);
  Debug.Log("walk-test voice levels "+Visitor.VoiceGain(1,false)+" / "+Visitor.VoiceGain(4,false)+" / "+Visitor.VoiceGain(9,false)+" / "+Visitor.VoiceGain(12,false));
  Check(Visitor.VoiceGain(1,false)==1&&Visitor.VoiceGain(4,false)==1&&Visitor.VoiceGain(8,false)==.5f&&Visitor.VoiceGain(4,false)>Visitor.VoiceGain(9,false)&&Visitor.VoiceGain(12,false)==0&&Visitor.VoiceGain(90,true)==1,"voice falloff");
  player=District.spawn;
  bool Blocked(float x,float y,float z){
   var p=new Vector3(x,y,z);return !city.Walk(ref p,p);
  }
  Check(Blocked(6,0,-16)&&Blocked(-5.7f,0,-16)&&Blocked(7,0,7.5f)&&Blocked(4,4.4f,23)&&Blocked(5.34f,0,30.5f),"luminous props");
  Check(Travel(0,-21.4f)&&AtTable&&!Travel(0,-16),"model");
  Check(Travel(0,-22)&&Travel(-5.36f,-22)&&Travel(-5.36f,-7)&&Travel(0,-7),"pass along model");
  Check(Travel(0,6)&&player.y>4,"stairs");
  Check(Travel(3,6)&&Travel(3,11)&&Travel(4.31f,11)&&!Travel(5.65f,11),"marketing room");
  Check(District.Meeting(player)?.title=="MARKETING"&&Nearby()>0,"meeting chairs");
  Check(Travel(3,11)&&Travel(3,9)&&!Travel(4.6f,9),"meeting glass");
  Check(Travel(3,9)&&Travel(3,-15),"sky deck");
  city.phase=525;city.Animate();
  Check(Travel(22,-15)&&!Travel(26,-15)&&Travel(3,-15),"viewpoint");
  Check(Travel(10.6f,-15)&&Travel(10.6f,-22.24f)&&Nearby()==146&&!Travel(10.6f,-23.54f),"sheltered seating");
  for(int i=146;i<=153;i++){var q=District.Chair(i);Check(!city.Walk(ref q,q),"terrace seat "+i);}
  Check(Travel(10.6f,-15)&&Travel(21,-15)&&Travel(21,-7),"far end of terrace");
  city.phase=589;clockError=0;Service();
  Check(returning,"automatic boarding");
  for(int i=0;i<7000&&returning;i++)Service();
  Check(!returning&&player.x<7.1f&&Mathf.Abs(player.z+15)<1.31f,"return through open doors");
  city.phase=300;city.Animate();Check(!Travel(9,-15),"doors locked");
  Check(Travel(3,-15)&&Travel(3,6)&&Travel(0,6)&&Travel(0,-7)&&player.y<1,"descend");
  Check(Travel(3,-7)&&Travel(3,9)&&Travel(0,9)&&Travel(0,28),"center aisle");
  for(int i=1;i<=District.Seats;i++){
   Vector3 q=District.Chair(i);
   Check(!city.Walk(ref q,q),"chair collision "+i);
  }
  for(int side=-1;side<=1;side+=2)foreach(bool upper in new[]{true,false}){
   player=new Vector3(0,upper?District.Deck:0,side*(side<0?46:41));
   float reach=upper?48.4f:52.16f;
   Check(Travel(0,side*reach)&&!Travel(0,side*(reach+.3f)),"rounded observation rail");
   Check(Travel(0,side*46)&&Travel(5.44f,side*46)&&!Travel(6.31f,side*(reach-.35f)),"balcony shoulder");
  }
  for(int n=172;n<=191;n++){
   var p=District.Chair(n);
   Vector3 dir=Quaternion.Euler(0,District.Facing(n),0)*Vector3.forward;
   player=p-dir*1.12f;eye.transform.rotation=Quaternion.LookRotation(dir);
   Check(city.Walk(ref player,player)&&Nearby()==n&&!Travel(p.x,p.z),"aft seating "+n);
  }
  Check(Blocked(0,0,District.RoundZ),"round table");
  var previousRotation=eye.transform.rotation;
  for(int j=0;j<16;j++){
   int target=District.ObservationSeat(j>7,j%8);
   Vector3 seat=District.Chair(target);
   Vector3 dir=Quaternion.Euler(0,District.Facing(target),0)*Vector3.forward;
   player=seat-dir*1.16f;eye.transform.rotation=Quaternion.LookRotation(dir);
   Check(city.Walk(ref player,player)&&Nearby()==target,"accessible window seat "+target);
   Check(!Travel(seat.x,seat.z),"solid window seat "+target);
  }
  eye.transform.rotation=previousRotation;
  player=District.spawn;city.phase=464;sync=false;clockError=0;
  Debug.Log("walk-test completed");if(Env("EXITCHECK")=="1")Application.Quit();
 }
 IEnumerator Approach(float x,float z){
  float distance=Vector2.Distance(new Vector2(player.x,player.z),new Vector2(x,z));
  float until=Time.time+4+distance/1.21f;
  while(true){
   var target=new Vector3(x,player.y,z);
   if(Vector3.Distance(player,target)<.012f)yield break;
   if(Time.time>until){Debug.LogError("transit FAIL route "+player+" to "+target);yield break;}
   Move(Vector3.ClampMagnitude(target-player,WalkingSpeed*Mathf.Min(.05f,Time.deltaTime)));
   yield return null;
  }
 }
 IEnumerator SalonTest(){
  while(self==0||!sync)yield return null;
  int target=keeper?172:181;
  Vector3 seat=District.Chair(target);
  yaw=180;
  yield return Approach(seat.x,player.z);
  yield return Approach(seat.x,seat.z+1.24f);
  yield return new WaitForSeconds(.35f);
  if(Nearby()!=target)Debug.LogError("transit FAIL salon selection "+Nearby());
  SendAction("sit",Nearby());
  yield return new WaitForSeconds(2.3f);
  if(chair!=target||Vector3.Distance(Physical,seat)>.05f)Debug.LogError("transit FAIL salon seat "+chair);
  Debug.Log("Salon seated "+chair);
  SendAction("leave");
  yield return new WaitForSeconds(1.96f);
  if(chair!=0||blend>.01f)Debug.LogError("transit FAIL salon stand");
  Debug.Log("transit finished");Application.Quit();
 }
 IEnumerator WindowTest(){
  while(self==0||!sync)yield return null;
  yield return Approach(player.x,-22);
  yield return Approach(-5.26f,-22);
  yield return Approach(-5.26f,-7);
  yield return Approach(keeper?0:-3,-7);
  if(keeper){
   // The projection screen blocks the centre aisle on the upper deck.
   yield return Approach(0,7);
   yield return Approach(0,37.37f);
   yield return Approach(3.52f,37.37f);
   yield return Approach(3.52f,40.1f);
   yield return Approach(0,40.1f);
  }
  else{
   yield return Approach(-3,9.86f);
   yield return Approach(0,9.86f);
   yield return Approach(0,28.58f);
   yield return Approach(-3,28.58f);
   yield return Approach(-3,34);
   yield return Approach(0,34);
  }
  int target=keeper?163:169;
  var s=District.Chair(target);
  yield return Approach(0,s.z-1.18f);
  yield return Approach(s.x,s.z-1.18f);
  yaw=0;yield return new WaitForSeconds(.3f);
  if(Nearby()!=target)Debug.LogError("transit FAIL selection "+Nearby());
  SendAction("sit",Nearby());yield return new WaitForSeconds(.72f);
  if(chair!=target||Mathf.Abs(eye.fieldOfView-74)>.1f)Debug.LogError("transit FAIL window seat "+chair);
  Debug.Log("Window seated "+chair+" at "+Physical);
  yaw+=72;yield return new WaitForSeconds(.5f);
  SendAction("leave");yield return new WaitForSeconds(.66f);
  if(chair!=0||Mathf.Abs(eye.fieldOfView-65)>.1f)Debug.LogError("transit FAIL stand");
  yield return Approach(0,s.z-1.18f);
  Debug.Log("transit finished");Application.Quit();
 }
 IEnumerator StopTest(){
  while(self==0||!sync)yield return null;
  float aisle=keeper?-5.26f:5.26f;
  yield return Approach(player.x,-22);
  yield return Approach(aisle,-22);
  yield return Approach(aisle,-7);
  yield return Approach(0,-7);
  yield return Approach(0,6);
  yield return Approach(3,6);
  yield return Approach(3,-15);
  yield return Approach(6.69f,-15);
  if(player.y<4.39f)Debug.LogError("transit FAIL stairs");
  yaw=90;
  while(city.phase<513)yield return null;
  if(storm.BrakeCount!=1||city.Speed>.001f)Debug.LogError("transit FAIL brake at stop");
  yield return Approach(10.6f,-15);
  yield return Approach(10.6f,keeper?-22.2f:-7.8f);
  int target=keeper?146:150;
  SendAction("sit",target);
  yield return new WaitForSeconds(1);
  if(chair!=target||storm.Shelter<.6f)Debug.LogError("transit FAIL shelter "+chair+" / "+storm.Shelter);
  Debug.Log("Terrace test seated "+chair+" • "+storm.Shelter);
  while(city.phase<597)yield return null;
  if(chair!=0||player.x>7.1f||Mathf.Abs(player.z+15)>1.28f)Debug.LogError("transit FAIL autoboard "+player);
  if(storm.BrakeCount!=1)Debug.LogError("transit FAIL multiple brakes");
   while(city.phase>550||city.phase<2.5f)yield return null;
   if(storm.Departures!=1)Debug.LogError("transit FAIL departure");
  Debug.Log("Terrace test returned "+player);
  yield return Approach(3,-15);
  yield return Approach(3,6);
  yield return Approach(0,6);
  yield return Approach(0,-7);
  if(player.y>.01f||city.Speed<=0)Debug.LogError("transit FAIL departure");
  Debug.Log("transit finished");Application.Quit();
 }
 IEnumerator TrainTest(){
  while(self==0)yield return null;
  if(Env("PROOF")!=""){
   while(guests.Count==0)yield return null;
   if(!keeper)yield return new WaitForSeconds(.5f);
   OpenChat();draft=keeper?"Welcome aboard. Let's meet in the assembly hall.":"გამარჯობა! I'm on my way.";SendChat();
   yield return new WaitForSeconds(1.22f);
   if(chat.Count!=2||!chat[0].host||chat[1].host||!chat[1].line.StartsWith("გამარჯობა"))Debug.LogError("transit FAIL chat");
   if(!keeper){OpenChat();draft="Which deck?";yield return new WaitForSeconds(.25f);yield return Proof("61-Chat.png");CloseChat();}
  }
  yield return Approach(player.x,-22);
  yield return Approach(-5.26f,-22);
  yield return Approach(-5.26f,-7);
  yield return Approach(-3,-7);
  yield return Approach(-3,9.86f);
  yield return Approach(keeper?0:-1.35f,9.86f);
  if(!keeper){
   float deadline=Time.time+13;
   yaw=15;
   while(storm.Ceremony<.89f&&Time.time<deadline)yield return null;
   if(storm.Ceremony<.89f)Debug.LogError("transit FAIL arrival level");
   yield return new WaitForSeconds(.53f);
   yield return Proof("60-GuestArrival.png");
  }
  yield return Approach(keeper?0:-1.35f,keeper?28.88f:12);
  yield return new WaitForSeconds(.6f);
  SendAction("sit",101);yield return new WaitForSeconds(.64f);
  if((chair==101)!=keeper)Debug.LogError("transit FAIL host authorization");
  if(!keeper){
   yield return new WaitForSeconds(.6f);SendAction("sit",1);
   yield return new WaitForSeconds(.6f);if(chair!=1)Debug.LogError("transit FAIL guest");
  }
  SendAction("sign",1);yield return new WaitForSeconds(1.3f);
  if(!keeper)yield return new WaitForSeconds(6f);
  if(keeper)menu=true;
  yield return Proof(keeper?"30-HostControls.png":"29-Live.png");
  if(keeper&&Env("PROOF")!=""){
   if(agenda.Length!=4)Debug.LogError("transit FAIL agenda");
   menu=true;agendaOpen=true;yield return new WaitForSeconds(.3f);
   yield return Proof("62-Meetings.png");agendaOpen=false;
  }
  menu=false;
  SendAction("leave");yield return new WaitForSeconds(.79f);
  if(chair!=0)Debug.LogError("transit FAIL stand");
  Debug.Log("transit finished");Application.Quit();
 }
 IEnumerator Proof(string name){
  string proof=Env("PROOF");
  if(!string.IsNullOrEmpty(proof)){
   if(benchmark)yield return null;
   yield return new WaitForEndOfFrame();
   var prior=RenderTexture.active;
   RenderTexture.active=null;
   if(Screen.width>0&&Screen.height>0){
    var image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
    image.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);image.Apply();
    System.IO.File.WriteAllBytes(System.IO.Path.Combine(proof,name),image.EncodeToPNG());
    Destroy(image);
   }
   RenderTexture.active=prior;menu=false;
   Debug.Log("Ride proof "+city.Hashrate+" at "+city.Speed+" km/h");
  }
 }
}
public sealed partial class District {
 public bool Clearance(){
  float minR=999,maxR=0,low=999;
  for(int i=0;i<4096;i++){
   float s=Lap*i/4096;var h=Heading(s);var centre=TrackPoint(s);
   for(int z=-63;z<=63;z+=3)for(int x=-9;x<=9;x+=18)for(int y=-2;y<=10;y+=12){
    var p=centre+h*new Vector3(x,y,z);
    float r=new Vector2(p.x,p.z).magnitude;
    minR=Mathf.Min(minR,r);maxR=Mathf.Max(maxR,r);low=Mathf.Min(low,p.y);
   }
  }
  Debug.Log("walk-test swept envelope "+minR+".."+maxR+", low "+low+" m, links "+paths.Count);
  bool Link(Vector3 a,Vector3 b,float sag){
   for(int i=0;i<=120;i++){
    var p=Point(a,b,i/120f,sag);
    float r=new Vector2(p.x,p.z).magnitude;
    if(r>=minR-4&&r<=maxR+4&&p.y>low-2)return false;
   }
   return true;
  }
  foreach(var line in paths)if(!Link(line.a,line.b,line.sag))return false;
  for(int j=0;j<80;j++){
   float a=j*Tau/80;
   var axis=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
   if(!Link(axis*255+up*132,axis*406+up*152,24))return false;
  }
  foreach(Transform group in rails){
   var r=group.GetComponentInChildren<Renderer>();
   if(!r)continue;
   float radial=new Vector2(group.localPosition.x,group.localPosition.z).magnitude;
   if(radial+r.bounds.extents.magnitude>=minR)return false;
  }
  return low>1&&minR>302&&maxR<390;
 }
}
