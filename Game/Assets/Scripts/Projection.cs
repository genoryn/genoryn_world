using UnityEngine;
using UnityEngine.Video;
using static UnityEngine.Mathf;
using static Workshop;
using System.IO;

// Eight physical seats, two local reels. The only network data is a server-owned clock.
public sealed partial class District {
 public static bool IsCinema(int n)=>n>=192&&n<=199;
 static readonly float[] cinemaX={-2.28f,-1.03f,1.03f,2.28f};
 static Vector3 CinemaPlace(int n)=>new(cinemaX[(n-192)%4],Deck,34.05f+1.81f*((n-192)/4));
 VideoPlayer projector;
 RenderTexture picture;
 AudioSource programme;
 Material screenMat;
 TextMesh listing;
 float filmZero,retryAfter,lastSeek;
 bool filmMuted;
 int reel=-1;
 public void SyncFilm(int secs){filmZero=Time.unscaledTime-Clamp(secs,0,179);lastSeek=-20;}
 public bool FilmMuted=>filmMuted;
 public void ToggleFilm(){filmMuted=!filmMuted;}
 float ShowTime=>Repeat(Time.unscaledTime-filmZero,180);
 public bool PlayingFilm=>projector&&projector.isPlaying&&projector.frame>0;
 void ScreeningRoom(Transform root,Workshop trim,Mesh model){
  var suite=Node("The Lantern • Deck 02",root).transform;
  suite.localPosition=Vector3.up*Deck;
  var set=new Workshop();
  for(int n=192;n<=199;n++){
   Vector3 pos=Chair(n);
   var seat=Part("Gallery chair "+(n-191),model,skin,root);
   seat.transform.localPosition=pos;
   trim.Disk(pos,.39f,.32f,.17f,.17f,24);
   trim.Ring(pos+up*.063f,.392f,.019f,.014f,.29f,15,.66f,32);
   Sign("L0"+(n-191),new(0,.854f,-.492f),.069f,0,seat.transform);
  }
  set.Box(0,1.97f,38.95f,5.74f,3.64f,.188f,.082f,4);
  set.Box(0,2.066f,38.83f,5.51f,3.147f,.084f,.31f,24);
  for(int i=-1;i<=1;i+=2){
   set.Box(i*2.843f,1.965f,38.84f,.075f,3.87f,.24f,.28f,24);
   set.Box(i*2.807f,1.96f,38.694f,.018f,3.31f,.011f,.25f,9,.9f);
   set.Box(i*.44f,.015f,35.62f,.029f,.014f,5.86f,.26f,15,.43f);
   for(int j=0;j<23;j++)set.Box(i*2.948f,.31f+.143f*j,38.91f,.184f,.052f,.15f,.22f,24);
   for(int j=0;j<11;j++)set.Box(i*3.11f,3.93f,33.33f+.493f*j,.25f,.16f,.325f,.17f,4);
   set.Box(i*3f,.01f,35.6f,.064f,.019f,5.71f,.28f,24);
   set.Box(i*.31f,3.808f,32.57f,.05f,.64f,.051f,.34f,24);
  }
  set.Box(0,3.518f,32.56f,.85f,.365f,.945f,.17f,4);
  set.Box(0,3.513f,33.056f,.492f,.247f,.074f,.26f,24);
  set.Box(0,3.513f,33.108f,.2f,.126f,.03f,.57f,8,2.3f);
  for(int i=0;i<12;i++)set.Box(-.345f+i*.064f,3.55f,32.08f,.028f,.16f,.024f,.25f,24);
  set.Box(0,3.02f,32.14f,3.84f,.411f,.075f,.045f,4);
  Sign("THE LANTERN    /    CINEMA     08",new(0,3.025f,32.084f),.146f,0,suite);
  Sign("THE LANTERN     •     02",new(0,1.83f,39.06f),.187f,180,suite);
  set.Build("Acoustic surround • L08",suite);
  var cone=new Workshop();
  Vector3 lens=new(0,3.513f,33.13f);
  Vector3 corner(int j)=>new(j==0||j==3?-2.65f:2.65f,j<2?.576f:3.556f,38.71f);
  for(int i=0;i<4;i++)cone.Quad(lens,lens+(corner(i)-lens)*.001f,corner(i),corner((i+1)%4),.23f);
  cone.Build("Dust in projector light",suite,Weather.Mat("ProjectionBeam"));
  screenMat=Weather.Mat("Projection");
  var surface=new Mesh{name="Lantern • 16 by 9"};
  surface.vertices=new[]{corner(0),corner(1),corner(2),corner(3)};
  surface.uv=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
  surface.triangles=new[]{0,2,1,0,3,2};
  var wall=Part("Projection screen",surface,screenMat,suite);
  listing=Sign("MERIDIAN PICTURES",new(0,.318f,38.775f),.119f,0,suite);
  projector=wall.AddComponent<VideoPlayer>();projector.playOnAwake=false;
  projector.source=VideoSource.Url;projector.renderMode=VideoRenderMode.RenderTexture;
  projector.waitForFirstFrame=true;projector.skipOnDrop=true;
  programme=Object<AudioSource>("Cinema speakers",suite);
  programme.transform.localPosition=new(0,2.06f,38.55f);
  programme.playOnAwake=false;programme.spatialBlend=.44f;programme.dopplerLevel=0;programme.volume=0;
  programme.rolloffMode=AudioRolloffMode.Linear;programme.minDistance=4;programme.maxDistance=10;
  projector.audioOutputMode=VideoAudioOutputMode.AudioSource;projector.controlledAudioTrackCount=1;
  projector.EnableAudioTrack(0,true);projector.SetTargetAudioSource(0,programme);
  projector.errorReceived+=(v,error)=>{Debug.LogWarning("Projector failed: "+error);retryAfter=Time.unscaledTime+24;listing.text="PROJECTION PAUSED";};
  projector.prepareCompleted+=v=>{
   if(!picture||reel<0)return;
   double at=ShowTime-(reel==1?120:0);
   if(v.canSetTime&&at>0&&at<v.length)v.time=at;
   v.Play();lastSeek=Time.unscaledTime;
  };
 }
 public void DisposeFilm(){
  if(projector){projector.Stop();projector.targetTexture=null;}
  if(screenMat)screenMat.mainTexture=null;
  if(picture){picture.Release();UnityEngine.Object.Destroy(picture);picture=null;}
  if(programme)programme.volume=0;
  reel=-1;
 }
 public void UpdateFilm(Vector3 pos,bool duck){
  if(!projector)return;
  float d=Abs(pos.z-36f);
  if(pos.y<3.9f||d>17){
   if(picture)DisposeFilm();
   return;
  }
  if(d>14&&!picture)return;
  if(retryAfter>0){
   if(Time.unscaledTime<retryAfter)return;
   DisposeFilm();retryAfter=0;
  }
  float seconds=ShowTime;int wanted=seconds<120?0:1;
  if(reel!=wanted){
   projector.Stop();reel=wanted;
   if(!picture){
    picture=new RenderTexture(1280,720,0,RenderTextureFormat.ARGB32);
    picture.Create();projector.targetTexture=picture;screenMat.mainTexture=picture;
   }
   listing.text=reel==0?"NOW SHOWING     /     THE NEXT BLOCK":"NOW SHOWING     /     MERIDIAN";
   projector.url=Path.Combine(Application.streamingAssetsPath,reel==0?"TheNextBlock.mp4":"Meridian.mp4");
   projector.Prepare();
  }
  if(projector.isPlaying&&projector.canSetTime&&Time.unscaledTime-lastSeek>6){
   double target=seconds-(reel==1?120:0);
   if(Abs((float)(projector.time-target))>1.8f&&target<projector.length-.3)projector.time=target;
   lastSeek=Time.unscaledTime;
  }
  float level=InverseLerp(6.6f,3.5f,d)*InverseLerp(4.55f,2.59f,Abs(pos.x))*InverseLerp(39.4f,38.45f,pos.z);
  programme.volume=MoveTowards(programme.volume,filmMuted?0:level*(duck?.052f:.29f),Time.unscaledDeltaTime*.8f);
 }
}
