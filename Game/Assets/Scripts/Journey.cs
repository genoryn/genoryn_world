using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
public partial class Genoryn{
 int chair;string alias="",notice="";
 float noticeEnd,clockError,blend; bool sync,route,returning;
 Vector3 Physical=>chair>0?District.Chair(chair):player;
 readonly HashSet<int> occupied=new();
 void Tell(string text){notice=text;noticeEnd=Time.time+2.5f;}
 void ReceiveClock(float phase){
  if(!float.IsFinite(phase)||phase<0||phase>=600)return;
  if(!sync){city.phase=phase;clockError=0;sync=true;return;}
  // A late TCP burst must not pull the track backwards. Discard stale samples.
  float delta=Repeat(phase-city.phase+300,600)-300;
  if(delta < -1.5f)return;
  if(delta>2.5f){city.phase=phase;clockError=0;return;}
  clockError=Lerp(clockError,delta,.22f);
 }
 void Service(){
  float dt=Time.deltaTime,fix=Clamp(clockError*(1-Exp(-dt*1.1f)),-dt*.05f,dt*.05f);
  city.phase=Repeat(city.phase+dt*(city.Stopped?1:city.pace)+fix,600);clockError-=fix;
  if(District.IsTerrace(chair)&&(city.phase>=584||!city.Docked)){SendAction("leave");chair=0;}
  if(District.IsRide(chair)&&(!city.RideDocked||city.phase>=253)){
   player=District.RampExit(chair);chair=0;walking=Vector3.zero;
  }
  if((city.phase>=584&&city.phase<596||city.phase>=254&&city.phase<266)&&player.x>7.12f)returning=true;
  if(returning){
   var target=new Vector3(Abs(player.z+15)>.21f?player.x:6.68f,4.4f,-15);
   if(city.RideDocked&&player.x>16.49f){
    float bypass=player.z>=-15?-10.35f:-19.65f;
    target=Abs(player.z+15)<4.55f?new(player.x,4.4f,bypass):new(16.4f,4.4f,player.z);
   }
   player=Vector3.MoveTowards(player,target,dt*(city.RideDocked?BriskSpeed:WalkingSpeed));
   if(player.x<=6.75f)returning=false;
  }
  if(!city.Docked&&!city.RideDocked&&player.x>7.12f){returning=false;player=new(6.68f,4.4f,-15);}
  city.sign.text=city.phase<270?"GRAVITY RUN    /    "+Countdown():city.Docked?"SKY TERRACE    /    OPEN":"SKY TERRACE    /    "+Countdown();
  storm.sheltered=player.x<7.7f;storm.train=city.velocity;storm.pace=city.pace;
  storm.talking=recording;
  foreach(var g in guests.Values)if(g.heard>0&&Time.time-g.heard<.31f)storm.talking=true;
  city.Observe(player,recording&&!menu,storm.RainLevel,storm.flashAt);
  Shader.SetGlobalFloat("_Resolve",Clamp01(1-(Time.time-startup)/1.44f));
 }
 void SendAction(string action,int seat=0){
  if(room==null){
   if(action=="leave"){if(District.IsRide(chair))player=District.RampExit(chair);else if(District.RowSeat(chair))player=District.Landing(chair);chair=0;}
   else if(action=="sit"&&seat!=101){chair=seat;yaw=District.Facing(chair);pitch=0;}
   return;
  }
  if(self==0){Tell("Room unavailable");return;}
  if(action=="sit")room.Send(new Envelope("pose"){x=player.x,y=player.y,z=player.z,yaw=yaw});
  room.Send(new Envelope(action){seat=seat});
 }
 void Acknowledge(Envelope e){
  if(e.hall>0&&e.hall<=District.Seats&&chair!=e.hall){yaw=District.Facing(e.hall);pitch=0;}
  if(e.hall==0&&District.IsRide(chair))player=District.RampExit(chair);
  if(e.hall==0&&District.RowSeat(chair)){player=District.Landing(chair);walking=Vector3.zero;}
  chair=e.hall;Tell(e.detail);
 }
 int Nearby(){
  int result=0;float best=float.PositiveInfinity;
  for(int i=1;i<=District.Seats;i++){
   if(District.IsRide(i)&&(!city.BoardingRide||(player.x<18.3f)!=(i%2==0)))continue;
   if(District.IsTerrace(i)&&(!city.Docked||city.phase>=584))continue;
   if(District.IsMeeting(i)&&District.Meeting(player)!=District.Meeting(District.Chair(i)))continue;
   Vector3 diff=District.Chair(i)-player;
   float score=diff.magnitude;
   if(score>1.86f)continue;
   score-=.62f*Vector3.Dot(eye.transform.forward,diff.normalized);
   if(score<best){result=i;best=score;}
  }
  return result;
 }
 void TransitKeys(){
  if(District.IsCinema(chair)){
   if(Input.GetKeyDown(KeyCode.V))city.ToggleFilm();
   if(keeper&&Input.GetKeyDown(KeyCode.P))SendAction("project");
  }
  if(OnAir&&Input.GetKeyDown(KeyCode.G)&&!Input.GetKeyDown(KeyCode.E)){
   if(!assemblyControl)Tell("Room update required for All rise");
   else if(blend<.99f)Tell("Wait until seated");
   else SendAction("rise");
   return;
  }
  if(Input.GetKeyDown(KeyCode.R))route=!route;
  if(Input.GetKeyDown(KeyCode.M)){storm.muted=!storm.muted;Tell(storm.muted?"Music muted":"Music on");}
  for(int i=0;i<3;i++)if(Input.GetKeyDown(KeyCode.Alpha1+i)){SendAction("sign",i+1);Tell(new[]{"Hello","Thank you","Yes"}[i]);}
  if(returning||!Input.GetKeyDown(KeyCode.E))return;
  if(exploring){exploring=false;city.selected=0;city.Map();return;}
  if(chair>0){
   if(District.IsRide(chair)&&!city.BoardingRide)return;
   if(AtLaptop&&ShiftHeld)Application.OpenURL("https://genoryn.io/");
   else SendAction("leave");return;
  }
  if(AtTable){exploring=true;return;}
  if(AtLaptop&&ShiftHeld){Application.OpenURL("https://genoryn.io/");return;}
  int n=Nearby();
  if(n==101&&!keeper){Tell("Reserved for Zarazi Sokani");return;}
  if(n!=0){SendAction("sit",n);return;}
  if(AtLaptop){Application.OpenURL("https://genoryn.io/");return;}
  if(player.y>4.3f&&Abs(player.z+15)<3&&player.x>5)Tell(city.Docked||city.RideDocked?"Walk through the open door":"Next stop in "+Countdown());
 }
 bool AtLaptop{get{
  var suite=District.Meeting(Physical);
  if(suite!=null)return Vector3.Distance(Physical,suite.Table)<1.79f;
  for(int i=102;i<128;i+=3)if(!District.IsMeeting(i)&&!District.IsPanorama(i)&&Vector3.Distance(Physical,District.Chair(i)+Vector3.forward*1.06f)<1.48f)return true;
  return false;
 }}
 string Countdown(){
  float u=city.phase;
  int seconds=CeilToInt(u<160?(160-u)/city.pace:u<192?192-u:u<253?253-u:u<270?270-u:u<510?(510-u)/city.pace:600-u);
  return (seconds/60).ToString("00")+":"+(seconds%60).ToString("00");
 }
 string Hint(){
  if(returning)return "Returning to the train";
  if(District.IsRide(chair))return city.BoardingRide?"E   Leave ride    /    Launch "+Countdown():city.InRun?"GRAVITY RUN     "+RoundToInt(city.RideSpeed*3.6f)+" km/h":"Restraints locked";
  if(District.IsCinema(chair))return keeper?"P Next   V Audio   E Stand":"V Film audio    E Stand";
  if(OnAir)return ""; // Persistent microphone controls already appear above the hall.
  if(chair>0)return AtLaptop?"E  Stand   Shift+E  Website":"E   Stand up";
  if(AtTable)return "E   Browse blocks";
  if(AtLaptop)return Nearby()>0?"E  Sit    Shift+E  Website":"E   Open genoryn.io";
  int n=Nearby();
  if(n>0){
   if(n==101&&!keeper)return "Reserved   /   Zarazi Sokani";
   if(District.IsRide(n))return occupied.Contains(n)?"Seat occupied":"E   Board Gravity Run    /    Seat "+(n-199);
   return occupied.Contains(n)?"Seat occupied":n==101?"E   Take the host chair":"E   Sit   /   "+District.SeatLabel(n);
  }
  if(player.x>4.5f&&player.y>4.2f&&Abs(player.z+15)<4)return city.RideDocked?"Gravity Run platform":city.Docked?"Terrace open":"Doors open at the stop";
  return "";
 }
 void TransitHUD(float w,float h){
  if(menu)return;
  Plate(new(w-301,28,270,101),dark);
  Plate(new(w-282,91,231,1),new Color(.24f,.27f,.28f));
  Label(city.current.live?city.Hashrate:"ARCHIVE",new(w-282,95,136,25),14,false,false,city.current.live?green:silver);
  Label(city.Speed.ToString("0.0")+" km/h",new(w-167,95,119,25),14,true,true);
  Label(city.phase<160?"Gravity Run":city.phase<192?"Boarding ends":city.phase<253?"Run ends":city.phase<270?"Departing in":city.phase<510?"Sky terrace":"Departing in",new(w-282,34,170,27),18,true);
  Label(Countdown(),new(w-135,34,86,27),18,true,true,green);
  var suite=District.Meeting(Physical);
  Label(suite!=null?"02    /    "+suite.title:city.RideDocked&&player.x>7.65f?"02    /    GRAVITY RUN":player.x>7.65f?"OUTSIDE    /    TERRACE":player.y>4.3f?"02    /    SKY LOUNGE":player.y>.1f?"STAIRWAY":"01    /    ASSEMBLY",new(w-282,63,244,20),12,false,false,silver);
  if(route){
   string tip=city.BoardingRide&&player.x>7.65f?"Approach a free seat from the side and press E":player.x>7.65f?"Return via the central doorway":player.y<4.3f?"Climb the central stairs from the model":"Right-hand door above the network model";
   Plate(new(w*.5f-220,28,440,48),dark);Label(tip,new(w*.5f-204,36,410,31),14);
  }
  string line=returning?"Doors closing   /   Please board":Time.time<noticeEnd?notice:city.BoardingRide&&!District.IsRide(chair)?"Gravity Run   /   Upper deck    •    10 seats":city.Docked?"Sky terrace open    /    Upper deck":Time.time-city.arrival<11?"New connection   /   Drone dispatched":"";
  if(line!=""&&!storm.Announcing){Plate(new(w*.5f-199,96,398,39),dark);Label(line,new(w*.5f-176,99,370,32),15,true,false,green);}
 }
}
