using UnityEngine;
using static UnityEngine.Mathf;
using System;
using System.Globalization;

// Presentation preferences are local only. Never change the network simulation clock.
public sealed partial class Weather {
 public int Tier{get;private set;}
 public int Cycle{get;private set;}
 public bool Motion{get;private set;}
 public float Stops{get;private set;}
 public float Day{get;private set;}
 public float Hour{get;private set;}
 public bool FixedHour;
 public float CheckHour=0;
 public bool Inspecting;
 public readonly static string[] Grades={"Low","Medium","High","Ultra"};
 static readonly float[] ReflectScale={.31f,.43f,.58f,.78f};
 static readonly float[] PaneScale={0,.23f,.31f,.42f};
 static readonly int[] RainBudget={15200,29800,47200,62720};
 static readonly float[] DepthScale={0,.4f,.56f,.75f};
 public float ImageScale=>ReflectScale[Tier];
 public float GlassScale=>PaneScale[Tier];
 public float Beam=>dayBeam;
 float dayBeam,focusHold,aperture,ambient,frameExposure;
 bool isTest,initialized,priorReady;
 Camera guide;
 Matrix4x4 priorVP;
 Quaternion priorRotation;
 Vector3 priorPosition;
 Material resolve;
 Shader geometry;
 RenderTexture gbuffer;
 Mesh rainField;
 Bounds rainBounds;
 static string Option(string key)=>Environment.GetEnvironmentVariable("GNRWORLD_"+key)??"";
 void SetupLens(){
  isTest=Option("PERF")!=""||Option("CAPTURE")!=""||Option("TRANSITTEST")!=""||Option("WALKTEST")!="";
  var capable=SystemInfo.graphicsMemorySize;
  int preset=capable>=12000?3:capable>=6000?2:capable>=3000?1:0;
  if(isTest&&int.TryParse(Option("TIER"),out var test))preset=Clamp(test,0,3);
  else if(!isTest)preset=PlayerPrefs.GetInt("Meridian.Preset",preset);
  geometry=Resources.Load<Shader>("DepthGuide");
  resolve=Mat("Irradiance");
  int cycle=isTest?0:PlayerPrefs.GetInt("Meridian.Sun",0);
  ApplyLook(preset,cycle,isTest?0:PlayerPrefs.GetFloat("Meridian.EV",0),isTest||PlayerPrefs.GetInt("Meridian.Motion",1)!=0,false);
  LightClock();
 }
 int pendingTier=-1,pendingCycle;
 bool pendingBlur;
 float pendingEV;
 public void RequestLook(int tier,int mode,float ev,bool blur){
  pendingTier=tier;pendingCycle=mode;pendingEV=ev;pendingBlur=blur;
 }
 void FlushLook(){
  if(pendingTier<0)return;
  int grade=pendingTier;pendingTier=-1;
  ApplyLook(grade,pendingCycle,pendingEV,pendingBlur);
 }
 public void ApplyLook(int grade,int cycle,float ev,bool motion,bool save=true){
  grade=Clamp(grade,0,3);
  Cycle=Clamp(cycle,0,2);Motion=motion;Stops=Clamp(ev,-1.5f,1.5f);
  if(!initialized||grade!=Tier){
   Tier=grade;
   if(!initialized||(isTest&&!save&&loadedLarge!=(Tier>=2)))LoadMaps(Tier>=2);
   else if(!mapsLoading&&loadedLarge!=(Tier>=2))StartCoroutine(SwapMaps());
   QualitySettings.antiAliasing=Tier<1?0:Tier==3?4:2;
   eye.allowMSAA=Tier>0;
   Shader.SetGlobalFloat("_Grade",Tier);
   Shader.SetGlobalInt("_FogSteps",Tier==0?15:Tier==1?22:Tier==2?30:40);
   var sub=rainField.GetSubMesh(0);sub.indexCount=6*RainBudget[Tier];
   rainField.SetSubMesh(0,sub,UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
   rainField.bounds=rainBounds;
   Release(ref gbuffer);Release(ref reflection);
   for(int i=0;i<3;i++)Release(ref paneRef[i]);
   priorReady=false;initialized=true;
  }
  if(!isTest&&save){
   PlayerPrefs.SetInt("Meridian.Preset",Tier);PlayerPrefs.SetInt("Meridian.Sun",Cycle);
   PlayerPrefs.SetInt("Meridian.Motion",Motion?1:0);PlayerPrefs.SetFloat("Meridian.EV",Stops);
   PlayerPrefs.Save();
  }
 }
 static void Release(ref RenderTexture target){
  if(!target)return;
  target.Release();Destroy(target);target=null;
 }
 bool loadedLarge;
 Vector3 sun;
 void LightClock(){
  // The optional 24 minute cycle follows UTC. North and the sun stay fixed relative
  // to the network even as the vehicle banks around the towers.
  float wanted=FixedHour?CheckHour:Cycle==0?1.15f:Cycle==1?6.84f:(float)(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()%1440000L)/60000f;
  Hour=priorReady&&!FixedHour?Repeat(Hour+DeltaAngle(Hour*15,wanted*15)/15*(1-Exp(-Time.unscaledDeltaTime*1.8f)),24):wanted;
  float angle=(Hour-6)*PI/12;
  sun=new Vector3(Cos(angle),.76f*Sin(angle),-.65f*Sin(angle)).normalized;
  float day=SmoothStep(0,1,InverseLerp(-.094f,.44f,sun.y));
  float warm=SmoothStep(0,1,InverseLerp(-.10f,.07f,sun.y))*(1-SmoothStep(0,1,InverseLerp(.05f,.47f,sun.y)));
  Day=day;dayBeam=warm;
  var local=Shader.GetGlobalMatrix("_ToCity").transpose.MultiplyVector(sun).normalized;
  Shader.SetGlobalVector("_Solar",new Vector4(sun.x,sun.y,sun.z,day));
  Shader.SetGlobalVector("_SunLocal",new Vector4(local.x,local.y,local.z,warm));
  // Exposure tracks windows and outdoor adaptation without any GPU readback.
  float exterior=InverseLerp(6.65f,10.1f,Abs(transform.position.x));
  float setpoint=day*(.18f+.76f*exterior);
  ambient=Lerp(ambient,setpoint,!priorReady||FixedHour?1:1-Exp(-Time.deltaTime*1.57f));
  frameExposure=Pow(2,Stops-ambient);
 }
 void GuidePass(){
  LightClock();
  if(Tier==0)return;
  if(!guide){guide=Workshop.Object<Camera>("Screen geometry");guide.enabled=false;}
  int w=Max(112,RoundToInt(eye.pixelWidth*DepthScale[Tier])),h=Max(68,RoundToInt(eye.pixelHeight*DepthScale[Tier]));
  if(!gbuffer||gbuffer.width!=w||gbuffer.height!=h){
   Release(ref gbuffer);
   gbuffer=new RenderTexture(w,h,24,RenderTextureFormat.ARGBHalf){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
   gbuffer.Create();
  }
  guide.CopyFrom(eye);guide.enabled=false;guide.targetTexture=gbuffer;guide.allowMSAA=false;
  guide.cullingMask=eye.cullingMask&~((1<<9)|(1<<10));guide.clearFlags=CameraClearFlags.SolidColor;
  guide.backgroundColor=new Color(.5f,.5f,1,0);
  guide.transform.SetPositionAndRotation(transform.position,transform.rotation);
  guide.ResetWorldToCameraMatrix();guide.projectionMatrix=eye.projectionMatrix;
  guide.RenderWithShader(geometry,"RenderType");
 }
 void Finish(RenderTexture src,RenderTexture dst){
  float fy=Tan(eye.fieldOfView*Deg2Rad*.5f);
  Matrix4x4 vp=eye.projectionMatrix*eye.worldToCameraMatrix;
  float angle=priorReady?Quaternion.Angle(priorRotation,eye.transform.rotation):0;
  bool valid=priorReady&&angle<19&&(priorPosition-transform.position).sqrMagnitude<1.2f;
  var forward=eye.transform.forward;
  float portrait=Shader.GetGlobalFloat("_Portrait");
  float target=Inspecting?1:portrait;
  focusHold=Lerp(focusHold,target,1-Exp(-Time.deltaTime*6));
  aperture=Tier>=2?focusHold:0;
  var solar=new Vector3(Shader.GetGlobalVector("_SunLocal").x,Shader.GetGlobalVector("_SunLocal").y,Shader.GetGlobalVector("_SunLocal").z);
  var pos=eye.WorldToViewportPoint(transform.position+solar*180);
  optics.SetVector("_BeamScreen",new Vector4(pos.x,pos.y,pos.z>0?SmoothStep(0,1,InverseLerp(.61f,.93f,Vector3.Dot(forward,solar)))*(Day+.92f*dayBeam):0,0));
  optics.SetVector("_LensData",new Vector4(frameExposure,aperture,Motion&&valid&&Tier>=2?Clamp(.006f/Max(.008f,Time.deltaTime),0,.66f):0,Tier));
  optics.SetMatrix("_PriorView",valid?priorVP:vp);
  optics.SetMatrix("_EyeWorld",eye.cameraToWorldMatrix);
  priorVP=vp;priorPosition=transform.position;priorRotation=eye.transform.rotation;priorReady=true;
  var tan=new Vector4(fy*eye.aspect,fy,0,0);
  optics.SetVector("_Tan",tan);
  RenderTexture lighting=null;
  if(Tier>0&&gbuffer){
   int w=gbuffer.width,h=gbuffer.height;
   lighting=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGBHalf);
   lighting.filterMode=FilterMode.Bilinear;
   resolve.SetTexture("_Guide",gbuffer);
   resolve.SetVector("_Tan",tan);
   Vector3 l=eye.transform.InverseTransformDirection(transform.position.x>8&&Day>.12f?solar:new Vector3(.31f,1,.28f).normalized);
   resolve.SetVector("_Lamp",new Vector4(l.x,l.y,-l.z,0));
   Graphics.Blit(src,lighting,resolve,0);
   optics.SetTexture("_Bounce",lighting);optics.SetTexture("_Guide",gbuffer);
  }
  var a=RenderTexture.GetTemporary(Max(src.width/3,1),Max(src.height/3,1),0,RenderTextureFormat.ARGBHalf);
  var b=RenderTexture.GetTemporary(Max(src.width/6,1),Max(src.height/6,1),0,RenderTextureFormat.ARGBHalf);
  var c=RenderTexture.GetTemporary(Max(src.width/12,1),Max(src.height/12,1),0,RenderTextureFormat.ARGBHalf);
  var d=RenderTexture.GetTemporary(Max(src.width/24,1),Max(src.height/24,1),0,RenderTextureFormat.ARGBHalf);
  Graphics.Blit(src,a,optics,0);Graphics.Blit(a,b,optics,1);optics.SetTexture("_Glow",b);
  Graphics.Blit(b,c,optics,1);Graphics.Blit(c,d,optics,1);optics.SetTexture("_Wide",d);
  Graphics.Blit(src,dst,optics,2);
  RenderTexture.ReleaseTemporary(a);RenderTexture.ReleaseTemporary(b);
  RenderTexture.ReleaseTemporary(c);RenderTexture.ReleaseTemporary(d);
  if(lighting)RenderTexture.ReleaseTemporary(lighting);
 }
}
