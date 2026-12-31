using System;
using System.Collections;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using static Workshop;

public partial class Genoryn:MonoBehaviour {
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
 static void Begin()=>Object<Genoryn>("GENORYN WORLD");
 readonly District city=new();
 Camera eye;Weather storm;
 Vector3 player=District.spawn;
 public const float WalkingSpeed=2.15f,BriskSpeed=2.84f;
 static bool ShiftHeld=>Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);
 static Vector3 WalkTarget(Vector3 axis,float heading,bool stair,bool brisk){
  float speed=stair?(brisk?1.58f:1.28f):(brisk?BriskSpeed:WalkingSpeed);
  speed*=axis.z<0?.73f:axis.z==0?.82f:1f;
  return Quaternion.Euler(0,heading,0)*axis.normalized*speed;
 }
 public static float StepLength(float metresPerSecond)=>.765f+.088f*SmoothStep(0,1,InverseLerp(2.03f,BriskSpeed,metresPerSecond));
 float yaw,pitch=2,walk,stride;
 Vector3 walking;
 bool menu,review,exploring,benchmark;
 string reviewDir;
 Font title,mono;
 float startup;
 static string Env(string key)=>Environment.GetEnvironmentVariable("GNRWORLD_"+key)??"";
 partial void NetworkStart();
 partial void NetworkUpdate();
 partial void NetworkStop();
 partial void SocialHUD(float w,float h);
 partial void PauseMic();
 IEnumerator Start(){
  Application.targetFrameRate=90;QualitySettings.vSyncCount=0;QualitySettings.antiAliasing=4;
  reviewDir=Env("CAPTURE");review=reviewDir.Length>0;
  eye=Object<Camera>("First person");eye.tag="MainCamera";eye.fieldOfView=65;
  var listener=new GameObject("Meridian listener");
  listener.transform.SetParent(eye.transform,false);listener.AddComponent<AudioListener>();
  storm=eye.gameObject.AddComponent<Weather>();
  title=Resources.Load<Font>("Grotesk");mono=Resources.Load<Font>("Plex");
  coachPhoto=Resources.Load<Texture2D>("Meridian");
  yield return Opening();
  city.Build();InstallMirrors();
  var fitting=new Rider(false);
  Garment.Warm();
  fitting.Dispose();Destroy(fitting.transform.gameObject);
  city.Apply(JsonUtility.FromJson<Snapshot>(Resources.Load<TextAsset>("Archive").text));
  startup=Time.time;city.Animate();ready=true;
  if(intro)StartCoroutine(RevealTrain());
  if(Env("PERF")!=""&&Env("HOST")==""){benchmark=true;Application.runInBackground=true;StartCoroutine(RideBench());}
  else if(review&&Env("ACTING")!=""&&Env("HOST")=="")StartCoroutine(ActingReview());
  else if(review&&Env("ORBIT")=="1"&&Env("HOST")=="")StartCoroutine(OrbitReview());
  else if(review&&Env("STUDIO")=="1")StartCoroutine(StudioTest());
  else if(review)StartCoroutine(Env("SALON")=="1"?SalonReview():Env("OUTLOOK")=="2"?WindowReview():Env("OUTLOOK")=="1"?Outlook():Env("CAST")=="1"?Portraits():Env("LOAD")=="1"?LoadTrial():Env("FILM").Length!=0?Film():Survey());
  else{
   NetworkStart();
#if GNR_SOUND_REVIEW
   if(Env("HOST")=="127.0.0.1"){StartCoroutine(CheckSoundDeck());yield break;}
#endif
   Lock(true);
   if(Env("WALKTEST")=="1")StartCoroutine(Walktest());
   if(Env("TRANSITTEST")=="1")StartCoroutine(TrainTest());
   if(Env("TRANSITTEST")=="3")StartCoroutine(WindowTest());
   if(Env("TRANSITTEST")=="4")StartCoroutine(SalonTest());
   if(Env("TRANSITTEST")=="2")StartCoroutine(StopTest());
  }
 }
 void Lock(bool active){
  if(review)return;
#if GNR_SOUND_REVIEW
  if(Env("HOST")=="127.0.0.1")return;
#endif
  Cursor.lockState=active?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!active;
 }
 void OnApplicationFocus(bool focused){
#if GNR_SOUND_REVIEW
  if(!focused&&ready&&Env("HOST")=="127.0.0.1"){Debug.Log("Hidden test window lost focus");return;}
#endif
  if(!focused){CancelPreview();PauseMic();CloseChat();}
  else if(eye&&!menu&&!writing)Lock(true);
 }
 void OnDestroy(){city.DisposeRide();city.DisposeFilm();CloseMirrors();NetworkStop();Lock(false);}
 float Near(Vector3 q)=>Vector3.Distance(q,player);
 bool AtTable=>player.y<1&&Near(District.console)<5.77f;
 void Update(){
  if(!ready||review||removal!=null)return;
  city.PublishWorld();Service();city.SetRideLoad(occupied,chair,blend);city.Animate();storm.servicePhase=city.phase;storm.speed=0;
  bool composing=benchmark||ChatKeys();
  if(!composing&&(Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.Tab))){
   if(exploring){exploring=false;city.selected=0;city.Map();}
   else{CloseSound();menu=!menu;PauseMic();Lock(!menu);if(menu){displayOpen=false;deckOpened=Time.unscaledTime;voicePage=0;agendaPage=0;agendaOpen=Input.GetKeyDown(KeyCode.Space);}}
   PauseMic();
  }
  if(!intro&&!composing&&!menu&&Application.isFocused&&!returning){
   if(Input.GetMouseButtonDown(0))Lock(true);
   TransitKeys();
   yaw+=Input.GetAxisRaw("Mouse X")*1.61f;
   pitch=Clamp(pitch-Input.GetAxisRaw("Mouse Y")*1.54f,-81,84);
   if(exploring){
    int idx=city.selected;
    if(Input.GetKeyDown(KeyCode.LeftArrow)||Input.mouseScrollDelta.y<0)idx++;
    if(Input.GetKeyDown(KeyCode.RightArrow)||Input.mouseScrollDelta.y>0)idx--;
    if(Input.GetKeyDown(KeyCode.Home))idx=city.current.history.Length-1;
    if(Input.GetKeyDown(KeyCode.End))idx=0;
    idx=Clamp(idx,0,city.current.history.Length-1);
    if(city.selected!=idx){city.selected=idx;city.Map();}
   }
   Vector3 axis=new((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),0,(Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
   bool stair=Abs(player.z)<4.82f&&Abs(player.x)<1.76f;
   if(exploring||chair>0||returning||blend>.01f)axis=Vector3.zero;
   float dt=Min(.05f,Time.deltaTime);
   var demand=WalkTarget(axis,yaw,stair,ShiftHeld);
   bool slowing=Vector3.Dot(walking,demand)<=0;
   float grip=player.x>8.15f?Lerp(.93f,.79f,Clamp01(storm.RainLevel)):1;
   float acceleration=(slowing?11.65f:stair?6.83f:8.39f)*grip;
   walking=Vector3.MoveTowards(walking,demand,acceleration*dt);
   if(exploring||chair>0||returning||blend>.01f)walking=Vector3.zero;
   Vector3 v=walking*dt;
   Vector3 prior=player;Move(v);
   if(dt>.001f&&v.sqrMagnitude>.000001f){
    Vector3 blocked=v-(player-prior);blocked.y=0;
    if(blocked.sqrMagnitude>.56f*dt*dt)Bump(blocked.normalized,blocked.magnitude/dt,false);
   }
   if(Abs(v.x)>.00001f&&prior.x==player.x)walking.x=0;
   if(Abs(v.z)>.00001f&&prior.z==player.z)walking.z=0;
   float step=Vector3.Distance(prior,player);
   int heel=FloorToInt(walk/PI);
   storm.speed=step/Max(.001f,Time.deltaTime);
   walk+=step*PI/(stair?.44f:StepLength(walking.magnitude));
   if(FloorToInt(walk/PI)!=heel){
    storm.Shoe(heel,player,eye.transform.right,player.x>8,player.y>.01f&&player.y<4.39f,false);
    storm.PrintStep(heel,player,v);landing=stair?.016f:.009f;
   }
  }else walking=Vector3.zero;
  stride=Lerp(stride,Clamp01(storm.speed/WalkingSpeed),1-Exp(-Time.deltaTime*13));
  if(chair>0)seatFocus=chair;
  blend=MoveTowards(blend,chair>0?1:0,Time.deltaTime/District.SeatDuration(seatFocus));
  eye.fieldOfView=MoveTowards(eye.fieldOfView,District.IsPanorama(chair)?74:65,Time.deltaTime*34);
  float seatAmount=District.Lowering(seatFocus,blend);
  Respond(seatAmount);
  Vector3 position=blend>0?District.SeatPath(seatFocus,player,blend):player;
  float headHeight=1.646f-.014f*stride*Cos(walk*2)+.004f*Sin(Time.time*1.47f);
  position.y+=Lerp(headHeight,seatFocus==101?1.79f:seatFocus>101?1.33f:1.23f,SmoothStep(0,1,seatAmount));
  position+=Quaternion.Euler(0,yaw,0)*new Vector3(0,-.031f,.086f)*Sin(PI*seatAmount);
  float settling=city.phase<508?0:Exp(-Abs(city.phase-510)*2)*Sin((city.phase-510)*6);
  position+=Vector3.up*(.004f*city.velocity*Sin(Time.time*4))+Vector3.forward*(.024f*settling);
  position+=Quaternion.Euler(0,yaw,0)*Vector3.right*(.015f*stride*Sin(walk));
  position=Suspension(position,seatAmount,Min(.05f,Time.deltaTime));
  position-=impulseAxis*(bounce*.038f)+Vector3.up*(contactSink*.015f);
  eye.transform.SetPositionAndRotation(position,Quaternion.Euler(pitch+foreTilt+bounce*.61f+contactSink*.51f,yaw,inertialRoll+impulseRoll*bounce*.82f+.16f*city.velocity*Sin(Time.time*1.17f)));
  RideView();storm.Inspecting=exploring;
  NetworkUpdate();city.UpdateFilm(Physical,storm.Announcing||storm.talking);
 }
 int seatFocus;
 void Move(Vector3 v){
  int parts=Max(1,CeilToInt(v.magnitude/.052f));
  for(int i=0;i<parts;i++){
   Vector3 q=player+Vector3.right*(v.x/parts);if(city.Walk(ref q,player))player=q;
   q=player+Vector3.forward*(v.z/parts);if(city.Walk(ref q,player))player=q;
  }
 }
 public static void Plate(Rect rect,Color color){
  GUI.color=color;GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=Color.white;
 }
 public void Label(string text,Rect rect,int size,bool heading=false,bool right=false,Color? color=null){
  var style=Caption(size,heading,right?TextAnchor.MiddleRight:TextAnchor.MiddleLeft,false);
  style.normal.textColor=color??Color.white;GUI.Label(rect,text,style);
 }
 static readonly Color dark=new(.024f,.024f,.024f,.89f),green=new(.975f,.975f,.975f),silver=new(.73f,.73f,.73f);
 void OnGUI(){
  if(intro){OpeningFrame();return;}
  if(!ready||review||city.current==null)return;
  float s=Min(Screen.width/1440f,Screen.height/810f);
  if(!menu&&removal==null)s=Min(s,Max(.86f,s*.81f));GUI.matrix=Matrix4x4.Scale(new(s,s,1));
  float w=Screen.width/s,h=Screen.height/s;var live=city.current.live;
  if(removal!=null){
   Plate(new(0,0,w,h),new Color(.01f,.015f,.019f,1));
   Label("GENORYN    /    SESSION ENDED",new(w*.5f-191,h*.5f-113,405,33),17,true,false,green);
   Label(removal,new(w*.5f-191,h*.5f-66,444,45),25,true);
   if(GUI.Button(new(w*.5f-191,h*.5f+14,210,44),"Leave world"))Application.Quit();
   return;
  }
  string status=live?(city.current.best>city.current.height+2?"SYNCING":"LIVE CHAIN"):"ARCHIVE";
  if(!menu){
   if(Abs(player.x)>4.6f||Abs(player.z)>37){
    var inspect=city.Inspect(eye);
    if(inspect!=null){Plate(new(29,103,351,37),dark);Label(inspect,new(43,107,330,28),14,false,false,green);}
   }
   Plate(new(23,23,346,43),dark);
   Plate(new(23,23,2,43),live?activeMint:silver);
   GUI.DrawTexture(new Rect(35,30,29,29),brand);
   Label(status+"  #"+city.current.height,new(75,29,185,30),14,false,false,live?green:silver);
   Label(self==0?"OFFLINE":(1+guests.Count)+" ONLINE",new(248,29,107,30),14,false,true);
   Plate(new(w*.5f-1,h*.5f-1,3,3),new Color(1,1,1,.64f));
   string prompt=Hint();

   if(exploring){
    Block b=city.current.history[city.selected];
    Plate(new(w*.5f-235,h-131,470,104),dark);
    Label("Block "+b.height,new(w*.5f-211,h-121,185,37),24,true);
    Label(b.units+" shares  /  "+b.ids.Length+" miner IDs",new(w*.5f-60,h-118,266,32),15,false,true,green);
    Label("Producer   "+b.producer.Substring(0,16).ToUpperInvariant(),new(w*.5f-211,h-86,346,21),13);
    Label("Arrow keys  Browse     End  Latest     E  Exit",new(w*.5f-211,h-58,439,20),13,false,false,silver);
   }else if(prompt!=""){
    Plate(new(w*.5f-203,h-84,406,46),dark);Label(prompt,new(w*.5f-183,h-77,368,30),16);
   }else if(!OnAir&&!writing&&Time.time-startup<9){
    Plate(new(w*.5f-276,h-84,552,46),dark);Label("WASD Walk   SHIFT Faster   Y Chat   F Talk   SPACE Menu",new(w*.5f-263,h-76,536,30),14);
   }
  }else{
   PassengerDeck(w,h,status);return;
  }
  TransitHUD(w,h);SocialHUD(w,h);ChatHUD(w,h);
  if(storm.Announcing&&(!menu||storm.ServerArrival)){
   float f=storm.Ceremony;
   Plate(new(w*.5f-216,83,432,50),new Color(.049f,.018f,.024f,.91f*f));
   Plate(new(w*.5f-216,83,3,50),new Color(1,.1f,.074f,f));
   Label(storm.ServerArrival?"Zarazi Sokani has joined the server.":"Zarazi Sokani has entered the assembly hall.",new(w*.5f-197,93,410,30),17,true,false,new Color(1,.88f,.85f,f));
  }
 }
 IEnumerator View(string name,Vector3 from,Vector3 to,float fov=60){
  eye.fieldOfView=fov;eye.transform.position=from;eye.transform.LookAt(to);
  for(int j=0;j<12;j++)yield return new WaitForEndOfFrame();
  int width=Env("QUALITY")=="2"?3200:1920;int height=width*9/16;
  if(name=="Launcher"){width=456;height=378;}
  var buffer=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,1);
  var old=RenderTexture.active;eye.targetTexture=buffer;eye.Render();RenderTexture.active=buffer;
  var tex=new Texture2D(width,height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,width,height),0,0);tex.Apply();
  eye.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(buffer);
  File.WriteAllBytes(Path.Combine(reviewDir,name+".png"),tex.EncodeToPNG());Destroy(tex);
  Debug.Log("Captured "+name);
 }
}
