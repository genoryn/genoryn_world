using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;
using static UnityEngine.Mathf;

[Serializable] public class Person {public int id,gesture,hall;public float x,y,z,yaw;public bool keeper;public string alias;}
[Serializable] public class Envelope {
 public string kind,pcm,code,ticket,alias,detail;public bool keeper,muted,announcement,question,canRise;public string[] names;public int id,seat,hall,train,revision;public Person[] people;
 public float x,y,z,yaw,phase,pace,rate;
 public Envelope(string k){kind=k;}
}
public sealed class RoomConnection:IDisposable{
 public readonly ConcurrentQueue<string> inbox=new();
 readonly ConcurrentQueue<string> outbox=new();
 readonly string host;
 readonly int port;
 readonly string hello;
 volatile bool done;
 volatile TcpClient socket;
 public volatile bool connected;
 public RoomConnection(string host,int port,Envelope greeting){
  this.host=host;this.port=port;hello=JsonUtility.ToJson(greeting);
  new Thread(Connect){IsBackground=true,Name="World room"}.Start();
 }
 public bool Send(Envelope msg){
  if(!connected||done||outbox.Count>=20)return false;
  outbox.Enqueue(JsonUtility.ToJson(msg));return true;
 }
 void Connect(){
  while(!done){
   try{
    using var tcp=new TcpClient();socket=tcp;tcp.NoDelay=true;tcp.SendTimeout=2000;tcp.ReceiveTimeout=10000;
    tcp.Connect(host,port);using var stream=tcp.GetStream();
    using var writer=new StreamWriter(stream,new UTF8Encoding(false)){AutoFlush=true};
    writer.WriteLine(hello);connected=true;
    byte[] data=new byte[32768];
    var str=new StringBuilder();long last=(long)Environment.TickCount;
    while(!done){
     while(outbox.TryDequeue(out var line))writer.WriteLine(line);
     if(!stream.DataAvailable){
      if((long)Environment.TickCount-last>11000)break;
      Thread.Sleep(4);continue;
     }
     int length=stream.Read(data,0,data.Length);if(length==0)break;
     last=(long)Environment.TickCount;
     for(int j=0;j<length;j++){
      if(data[j]==10){
       if(inbox.Count>256)throw new IOException();
       inbox.Enqueue(str.ToString());str.Clear();
      }else if(str.Length<1500000)str.Append((char)data[j]);else throw new IOException();
     }
    }
   }catch(Exception){/* Server restart. Retry with a fresh voice queue. */}
   finally{connected=false;while(outbox.TryDequeue(out _)){}inbox.Enqueue("{\"kind\":\"offline\"}");}
   if(!done)Thread.Sleep(1800);
  }
 }
 public void Dispose(){done=true;try{socket?.Close();}catch{}}
}

public sealed class Visitor {
 public readonly Transform body;
 Rider actor;
 static int frame=-1,staged;
 int strike;
 float travelled;
 public bool Ready=>actor!=null;
 // Keep network presence, seating, moderation and speech available immediately.
 // Spread the cost of skinned meshes across frames when joining a crowded car.
 void Appear(){
  if(actor!=null)return;
  if(frame!=Time.frameCount){frame=Time.frameCount;staged=0;}
  if(!keeper&&staged>=4)return;
  staged++;
  actor=new Rider(keeper,id);
  actor.transform.SetParent(body,false);
 }
 public Vector3 dest;
 public bool keeper,muted;
 public float yaw,heard,step;
 public int id,hall,gesture;public string alias;
 readonly AudioSource audio;
 readonly float[] sample=new float[320];
 static readonly float[] silence=new float[16000];
 int write;
 public Visitor(Person p){
  keeper=p.keeper;id=p.id;dest=new(p.x,p.y,p.z);
  body=Workshop.Node("Passenger").transform;body.position=dest;body.rotation=Quaternion.Euler(0,p.yaw,0);
  audio=body.gameObject.AddComponent<AudioSource>();audio.spatialBlend=.52f;audio.dopplerLevel=0;
  audio.priority=32;audio.playOnAwake=false;
  // Only one gain curve. Keep stereo direction without Unity attenuating it twice.
  audio.rolloffMode=AudioRolloffMode.Custom;
  audio.SetCustomCurve(AudioSourceCurveType.CustomRolloff,AnimationCurve.Linear(0,1,1,1));
  audio.minDistance=1;audio.maxDistance=12;
  audio.clip=AudioClip.Create("Nearby voice",16000,1,16000,false);audio.loop=true;
 }
 public void Destroy(){
  actor?.Dispose();if(audio){Stop();UnityEngine.Object.Destroy(audio.clip);}if(body)UnityEngine.Object.Destroy(body.gameObject);
 }
 readonly AddressVoice channel=new();
 public void Stop(){channel.Clear();audio.Stop();audio.clip.SetData(silence,0);heard=voicePower=0;}
 public bool broadcast,question;
 public static float ListeningLevel=1;
 public bool Speaking=>!muted&&heard>0&&Time.time-heard<.2f&&voicePower>.04f;
 float voicePower,velocity,settle;int lastSeat,transitionSeat;Vector3 seatFrom,damping;float seatYaw;
 public void Receive(string data,bool pa=false,bool fromHall=false){
  if(muted||data==null||data.Length!=856)return;
  byte[] pcm=Convert.FromBase64String(data);if(pcm.Length!=640)return;
  if(broadcast!=pa||question!=fromHall){
   Stop();broadcast=pa;question=fromHall;
   audio.spatialBlend=pa||fromHall?0:.52f;
   audio.priority=pa?3:fromHall?12:32;
  }
  if(!audio.isPlaying||Time.time-heard>.24f){
   Stop();write=960;audio.timeSamples=0;audio.Play();
  }
  int queued=(write+16000-audio.timeSamples)%16000;
  if(queued>5000||queued<160){
   // Never replay a syllable from the previous trip around the ring buffer.
   audio.clip.SetData(silence,0);
   write=(audio.timeSamples/320*320+960)%16000;
  }
  channel.Decode(pcm,sample,broadcast,ListeningLevel);
  float energy=0;for(int i=0;i<320;i++)energy+=sample[i]*sample[i];
  voicePower=Lerp(voicePower,Clamp01(Sqrt(energy/320)*10),.42f);
  audio.clip.SetData(sample,write);write=(write+320)%16000;heard=Time.time;
 }
 public static float VoiceGain(float metres,bool announcement){
  if(announcement||metres<=4f)return 1f;
  if(metres>=12f)return 0f;
  float t=(metres-4f)/8f;
  return (1-t)*(1-t)*(1+2*t);
 }
 bool touched;
 public bool Brush(Vector3 local,Vector3 approach,out Vector3 direction,out float speed){
  direction=body.position-local;
  float dy=Abs(direction.y);
  direction.y=0;
  float sq=direction.sqrMagnitude;
  speed=0;
  if(dy>.48f||sq>.49f||hall>0||muted||settle>0){touched=false;return false;}
  if(touched||sq>.246f||sq<.00001f)return false;
  direction.Normalize();
  speed=Vector3.Dot(approach-damping,direction);
  if(speed<.57f)return false;
  touched=true;
  actor?.Contact(-direction,Clamp01(speed*.33f));
  return true;
 }
 bool loaded;
 public void Tick(Vector3 me,bool onAir=false,float mix=1,District city=null){
  float factor=1-Exp(-Time.deltaTime*15);
  if(hall>0){dest=District.Chair(hall);yaw=District.Facing(hall);}
  Vector3 prior=body.position;
  if(hall!=lastSeat){
   bool reversing=settle>0&&transitionSeat==(hall>0?hall:lastSeat);
   transitionSeat=hall>0?hall:lastSeat;
   float remaining=Ready?(reversing?1-settle:1):0;
   damping=Vector3.zero;if(!reversing)seatFrom=hall>0?prior:District.RowSeat(transitionSeat)?District.Landing(transitionSeat):District.IsRide(transitionSeat)?District.RampExit(transitionSeat):dest;
   seatYaw=body.eulerAngles.y;settle=remaining;lastSeat=hall;
  }
  float lowered=-1;
  if(city!=null&&District.IsRide(hall)&&city.InRun)settle=0;
  if(settle>0){
   settle=Max(0,settle-Time.deltaTime/District.SeatDuration(transitionSeat));
   float weight=SmoothStep(0,1,1-settle);
   float progress=hall>0?1-settle:settle;
   lowered=District.Lowering(transitionSeat,progress);
   body.position=District.SeatPath(transitionSeat,seatFrom,progress);
   if(District.IsRide(transitionSeat))weight=hall>0?SmoothStep(0,1,(1-settle)/.55f):SmoothStep(0,1,InverseLerp(.52f,1,1-settle));
   body.rotation=Quaternion.Euler(0,LerpAngle(seatYaw,yaw,weight),0);
  }else{
   body.position=hall>0?dest:Vector3.SmoothDamp(prior,dest,ref damping,.103f,3.7f,Min(.08f,Time.deltaTime));
   body.rotation=Quaternion.Euler(0,LerpAngle(body.eulerAngles.y,yaw,factor),0);
  }
  float movement=Vector3.Distance(body.position,prior)/Max(.001f,Time.deltaTime);
  velocity=Lerp(velocity,settle>0||hall>0?0:Min(3,movement),1-Exp(-Time.deltaTime*12));
  if(!muted&&hall==0&&settle<=0&&movement>.2f&&movement<4.1f){
   bool ramp=body.position.y>.01f&&body.position.y<4.39f;
   travelled+=Vector3.Distance(body.position,prior);
   float length=ramp?.44f:Genoryn.StepLength(velocity);
   if(travelled>=length){
    travelled-=length;
    if(Weather.Listener)Weather.Listener.Shoe(++strike,body.position,body.right,body.position.x>8,ramp,true);
   }
  }else if(hall>0||settle>0||muted)travelled=0;
  if(city!=null&&District.IsRide(hall)){
   city.Mount(hall,1-settle);
   if(settle<=0)body.SetPositionAndRotation(city.PassengerPoint(hall),city.CarAttitude(hall));
   else body.position-=Vector3.up*(city.CushionDrop(hall)*District.OnPad(1-settle));
  }else if(city!=null&&District.IsRide(transitionSeat)&&settle>0)
   body.position-=Vector3.up*(city.CushionDrop(transitionSeat)*District.OnPad(settle));
  bool resting=hall>0&&(settle<=0||lowered>.76f);
  if(!loaded&&resting&&settle>0&&Ready&&!muted&&Weather.Listener&&!(District.IsRide(hall)&&city!=null&&city.InRun))
   Weather.Listener.Touch(body.position,true,true,.85f);
  loaded=resting;
  Appear();
  float spoken=!muted&&heard>0&&Time.time-heard<.18f?voicePower:0;
  float range=Vector3.Distance(me,body.position);
  if(Ready){
   // Only cull across an unbroken portion of the opaque mezzanine. Keep voices live.
   Vector3 p=body.position;
   bool blocked=!District.IsRide(hall)&&Abs(me.y-p.y)>4.21f&&Max(Abs(me.x),Abs(p.x))<7.1f
      &&Max(Abs(me.z),Abs(p.z))<40&&((me.z>6&&p.z>6)||(me.z< -6&&p.z< -6));
   actor.Sight(blocked);
   int stride=range<13||settle>0?1:range<28?2:5;
   if(!blocked&&(Time.frameCount%stride==id%stride))actor.Animate(velocity,hall,gesture,spoken,lowered,city,settle>0?transitionSeat:0,settle>0?(hall>0?1-settle:settle):1);
  }
  bool feed=broadcast||question;
  audio.volume=VoiceGain(range,feed)*(broadcast?1:mix);
  if(audio.isPlaying&&(muted||(question&&!onAir)||(!feed&&range>=12)||Time.time-heard>.23f))Stop();
 }
}

public partial class Genoryn {
 RoomConnection room;
 int self;bool keeper,btnTalk,assemblyControl;
 readonly Dictionary<int,Visitor> guests=new();
 int voicePage;
 float voiceMixLevel=1;
 bool HallQuestion=>!keeper&&occupied.Contains(101)&&Physical.y<.1f&&Physical.z>=7.6f&&Physical.z<=34;
 void SetVoiceLevel(int percent){
  percent=Clamp(percent,25,150);
  Visitor.ListeningLevel=percent*.01f;
  PlayerPrefs.SetInt("ListeningPercent",percent);PlayerPrefs.Save();
 }
 readonly Vector4[] contact=new Vector4[8];
 TalkInput input;
 bool recording=>input!=null&&input.Ready;
 float lastPose,deviceFail;
 partial void NetworkStart(){
  StartSound();
  string host=Env("HOST");
  if(host.Length==0)return;
  Visitor.ListeningLevel=Clamp(PlayerPrefs.GetInt("ListeningPercent",100),25,150)*.01f;

  room=new RoomConnection(host,int.Parse(Env("PORT")),new Envelope("join"){revision=34,code=Env("CODE"),ticket=Env("TICKET")});
 }
 void Crowd(Person[] list){
  var active=new HashSet<int>();occupied.Clear();bool joined=false,left=false;
  foreach(var p in list){
   if(p.hall>0)occupied.Add(p.hall);
   if(p.id==self){ownSign=p.gesture;continue;}
   active.Add(p.id);
   if(!guests.TryGetValue(p.id,out var g)){guests.Add(p.id,g=new Visitor(p));joined=true;}
   g.dest=new Vector3(p.x,p.y,p.z);g.yaw=p.yaw;g.gesture=p.gesture;g.hall=p.hall;
   g.alias=p.keeper?"Zarazi Sokani":(p.alias??"Visitor")+"  #"+p.id;
  }
  foreach(var id in new List<int>(guests.Keys)){
   if(!active.Contains(id)){if(self!=0&&rosterReady)PixelDeparture.Burst(guests[id].body,eye.transform.position);guests[id].Destroy();guests.Remove(id);left=true;}
  }
  if(self!=0&&rosterReady&&(left||joined))storm.PresenceClick(joined);
  rosterReady=self!=0;
 }
 partial void NetworkStop(){
  StopSound();PauseMic();input?.Dispose();room?.Dispose();foreach(var g in guests.Values)g.Destroy();guests.Clear();
 }
 partial void PauseMic(){
  btnTalk=false;
  input?.Release();
 }
 void MicrophoneTick(){
  if(soundOpen||!micAvailable){PauseMic();return;}
  bool pressed=!writing&&Application.isFocused&&self!=0&&room.connected&&
   ((!menu&&Input.GetKey(KeyCode.F))||(menu&&btnTalk&&Input.GetMouseButton(0)));
  if(!pressed){PauseMic();return;}
  if(input.Failed){deviceFail=Time.time+2;return;}
  input.Press();
  while(input.Read(out string data))room.Send(new Envelope("voice"){pcm=data});
 }
 partial void NetworkUpdate(){
  SoundUpdate();ChatUpdate();
  if(room==null)return;
  while(room.inbox.TryDequeue(out var line)){
   Envelope e;
   try{e=JsonUtility.FromJson<Envelope>(line);}catch(Exception){continue;}
   if(e==null)continue;
   switch(e.kind){
    case "offline":CancelPreview();assemblyControl=false;District.MicLight(false,false);sync=false;ClearChat();self=chair=0;keeper=false;Crowd(Array.Empty<Person>());city.current.live=false;PauseMic();break;
    case "agenda":ReceiveAgenda(e);break;
    case "chat":ReadChat(e);break;
    case "slow":ChatRejected(e.detail);Tell(e.detail);break;
    case "reel":city.SyncFilm(e.train);break;
    case "boarded":storm.ServerWelcome();break;
    case "assembly":if(!storm.ServerArrival)storm.Welcome();break;
    case "correct":
     player=new(e.x,e.y,e.z);walking=Vector3.zero;chair=e.hall;returning=false;
     Debug.Log("Route corrected");break;
    case "welcome":
     if(e.revision!=34){removal="Please restart the room with Meridian "+Application.version+".";room.Dispose();Lock(false);menu=true;return;}
     self=e.id;keeper=e.keeper;assemblyControl=keeper&&e.canRise;alias=e.alias??"Visitor";rosterReady=false;city.SyncFilm(e.train);
     if(keeper)storm.ServerWelcome();else storm.Greet();
     player=new(e.x,e.y,e.z);walking=Vector3.zero;
     Debug.Log("Room connected as "+(keeper?"Zarazi":"visitor"));break;
    case "removed":case "full":
     CancelPreview();ClearChat();removal=e.detail??"Room full";PauseMic();room.Dispose();Lock(false);menu=true;
     self=chair=0;keeper=false;Crowd(Array.Empty<Person>());return;
    case "blocked":blockedNames=e.names??Array.Empty<string>();blockedPage=e.id;blockCount=e.seat;break;
    case "moderation":
     moderationStatus=e.detail;if(showBlocks)LoadBlocks(blockedPage);break;
    case "denied":Tell("Sign in again through the launcher");room.Dispose();break;
    case "traction":city.current.rate=e.rate;break;
    case "crowd":city.pace=e.pace>0?Clamp(e.pace,.72f,1.28f):1;ReceiveClock(e.phase);Crowd(e.people);break;
    case "arrive":case "result":Acknowledge(e);break;
    case "world":
     var data=JsonUtility.FromJson<Snapshot>(line);
     if(data.towers!=null&&data.history?.Length>0){
      if(Env("TRANSITTEST")!=""||Env("WALKTEST")!="")Debug.Log("Genoryn World | block "+data.height+" live "+data.live);
      city.QueueWorld(data);
     }
     break;
    case "voice":
     if(guests.TryGetValue(e.id,out var g)){
      bool pa=g.keeper&&e.announcement;
      // The server selects the host's return feed. Ignore delayed hall
      // packets immediately after standing, even if the sender is nearby.
      if(e.question){
       if(OnAir&&!g.keeper)g.Receive(e.pcm,false,true);
      }else if(pa||Vector3.Distance(Physical,g.dest)<12)g.Receive(e.pcm,pa);
     }
     break;
   }
  }
  if(self!=0&&Time.time-lastPose>(chair>0?2f:.049f)){
   // Keep the connection alive while seated. Any pose already in flight on
   // the server's stand tick must agree with the safe exit, not the old click.
   lastPose=Time.time;
   var p=District.RowSeat(chair)?District.Landing(chair):District.IsRide(chair)?District.RampExit(chair):player;
   room.Send(new Envelope("pose"){x=p.x,y=p.y,z=p.z,yaw=yaw});
  }
  float focal=0;int idx=0;Array.Clear(contact,0,8);
  int speakers=0;bool address=false;
  foreach(var g in guests.Values)if(g.Speaking){
   if(g.broadcast)address=true;
   else if(g.question||Vector3.Distance(Physical,g.dest)<8)speakers++;
  }
  float mix=(address?.21f:1)/Sqrt(Max(1,speakers));
  District.MicLight(OnAir||occupied.Contains(101),address||OnAir&&recording);
  voiceMixLevel=Lerp(voiceMixLevel,mix,1-Exp(-Time.deltaTime*(mix<voiceMixLevel?35:5)));
  foreach(var g in guests.Values){
   g.Tick(city.InRun&&District.IsRide(chair)?city.PassengerPoint(chair):Physical,OnAir,voiceMixLevel,city);var p=g.body.position;
   if(chair==0&&blend==0&&!returning&&g.Brush(player,walking,out Vector3 touch,out float strength))Bump(touch,strength,true);
   Vector3 aim=p+g.body.up*1.59f-eye.transform.position;
   if(Vector3.Dot(eye.transform.forward,aim.normalized)>.915f)focal=Max(focal,1-InverseLerp(1.7f,3f,aim.magnitude));
   if(idx<8)contact[idx++]=new Vector4(p.x,0,p.z,1);
  }
  Shader.SetGlobalVectorArray("_Foot",contact);Shader.SetGlobalFloat("_Portrait",focal);MicrophoneTick();
 }
 partial void SocialHUD(float w,float h){
  if(!menu){
   if(OnAir&&!writing){
    bool live=recording&&Time.time>=deviceFail;
    float x=w*.5f-197;
    Plate(new(x,19,394,55),dark);
    Plate(new(x,19,3,55),live?activeMint:silver);
    Label(live?"ON AIR    /    ALL DECKS":!micAvailable||Time.time<deviceFail?"MIC UNAVAILABLE    /    TAB   AUDIO":"HOLD  F    /    SPEAK TO ALL DECKS",new(x+17,23,370,24),16,true,false,live?activeMint:green);
    Label(assemblyControl?"G   Stand hall audience     E   Leave chair":"E   Leave chair",new(x+17,47,364,22),13,false,false,silver);
   }else if(!micAvailable&&self!=0&&!writing){
    Label("TAB   /   Select a microphone",new(w-285,147,275,26),14);
   }else if(input?.Pressed==true||deviceFail>Time.time){
    Plate(new(w-228,137,200,48),dark);
    Label(recording?(OnAir?"LIVE   /   ALL DECKS":HallQuestion?"MIC   HOST + NEARBY":"MIC   TRANSMITTING"):deviceFail>Time.time?"MIC UNAVAILABLE":"CONNECTING MIC",new(w-208,147,180,26),14,false,false,recording?activeMint:silver);
   }
   foreach(var g in guests.Values){
    float distance=Vector3.Distance(Physical,g.dest);
    if(distance<9&&distance>.5f&&Abs(Physical.y-g.dest.y)<3){
     var anchor=eye.WorldToViewportPoint(g.body.position+g.body.up*((g.keeper?2.105f:1.94f)-(District.IsRide(g.hall)?.19f:0)));
     if(anchor.z>0&&anchor.x>0&&anchor.x<1&&anchor.y>.07f&&anchor.y<.99f){
      float ax=anchor.x*w,ay=(1-anchor.y)*h;
      Plate(new(ax-81,ay-10,162,21),dark);
      Label(g.alias,new(ax-73,ay-10,155,20),12,false,false,g.keeper?green:Color.white);
     }
    }
    if(g.heard<=0||Time.time-g.heard>.23f||g.muted)continue;
    if(g.broadcast){
     Plate(new(w*.5f-133,146,266,46),dark);
     Label("ZARAZI    /    LIVE ADDRESS",new(w*.5f-112,154,232,29),15,true,false,green);
     continue;
    }
    Vector3 s=eye.WorldToViewportPoint(g.body.position+Vector3.up*2.06f);
    if(s.z>0)Label(g.keeper?"ZARAZI   )))":"VOICE  )))",new(s.x*w-42,(1-s.y)*h-22,160,25),14,false,false,green);
   }
   return;
  }
  VoiceDeck();
 }
}
