using UnityEngine;
using static UnityEngine.Mathf;
using System;
using System.Globalization;

// Presentation preferences are local only. Never change the network simulation clock.
public sealed partial class Weather {
 public int Tier{get;private set;}
 public int GlassRain{get;private set;}
 public bool Motion{get;private set;}
 public float Stops{get;private set;}
 public bool Inspecting;
 public readonly static string[] Grades={"Low","Medium","High","Ultra"};
 static readonly float[] ReflectScale={.31f,.43f,.58f,.78f};
 static readonly float[] PaneScale={0,.23f,.31f,.42f};
 static readonly int[] RainBudget={15200,29800,47200,62720};
 static readonly float[] DepthScale={0,.4f,.56f,.75f};
 public float ImageScale=>ReflectScale[Tier];
 public float GlassScale=>PaneScale[Tier];
 float focusHold,aperture,ambient,frameExposure;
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
  if(!isTest&&PlayerPrefs.HasKey("Meridian.Sun")){PlayerPrefs.DeleteKey("Meridian.Sun");PlayerPrefs.Save();}
  int glass=isTest?1:PlayerPrefs.GetInt("Meridian.Glass",1);
  ApplyLook(preset,glass,isTest?0:PlayerPrefs.GetFloat("Meridian.EV",0),isTest||PlayerPrefs.GetInt("Meridian.Motion",1)!=0,false);
  NightLight();
 }
 int pendingTier=-1,pendingGlassRain;
 bool pendingBlur;
 float pendingEV;
 public void RequestLook(int tier,int mode,float ev,bool blur){
  pendingTier=tier;pendingGlassRain=mode;pendingEV=ev;pendingBlur=blur;
 }
 void FlushLook(){
  if(pendingTier<0)return;
  int grade=pendingTier;pendingTier=-1;
  ApplyLook(grade,pendingGlassRain,pendingEV,pendingBlur);
 }
 public void ApplyLook(int grade,int glass,float ev,bool motion,bool save=true){
  grade=Clamp(grade,0,3);
  GlassRain=Clamp(glass,0,2);
  Shader.SetGlobalFloat("_WetGlass",GlassRain==0?.52f:GlassRain==1?1f:1.55f);
  Motion=motion;Stops=Clamp(ev,-1.5f,1.5f);
  if(!initialized||grade!=Tier){
   Tier=grade;
   ConfigurePlate(Tier>=2);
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
   PlayerPrefs.SetInt("Meridian.Preset",Tier);PlayerPrefs.SetInt("Meridian.Glass",GlassRain);
   PlayerPrefs.SetInt("Meridian.Motion",Motion?1:0);PlayerPrefs.SetFloat("Meridian.EV",Stops);
   PlayerPrefs.Save();
  }
 }
 static void Release(ref RenderTexture target){
  if(!target)return;
  target.Release();Destroy(target);target=null;
 }
 bool loadedLarge;
 // Fixed city-space night. Window exposure eases as the viewer walks outside.
 static readonly Vector3 moon=new Vector3(1f,.253f,-.266f).normalized;
 void NightLight(){
  var local=Shader.GetGlobalMatrix("_ToCity").transpose.MultiplyVector(moon).normalized;
  Shader.SetGlobalVector("_MoonWorld",new Vector4(moon.x,moon.y,moon.z,0));
  Shader.SetGlobalVector("_MoonLocal",new Vector4(local.x,local.y,local.z,0));
  float exterior=InverseLerp(7.2f,12f,transform.position.x);
  ambient=Lerp(ambient,.145f*exterior,!priorReady?1:1-Exp(-Time.deltaTime*1.57f));
  frameExposure=Pow(2,Stops-ambient);
 }
 void GuidePass(){
  NightLight();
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
  Vector3 moonward=Shader.GetGlobalVector("_MoonLocal");
  var pos=eye.WorldToViewportPoint(transform.position+moonward*180);
  optics.SetVector("_BeamScreen",new Vector4(pos.x,pos.y,pos.z>0?SmoothStep(0,1,InverseLerp(.61f,.93f,Vector3.Dot(forward,moonward)))*.16f:0,0));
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
   Vector3 l=eye.transform.InverseTransformDirection(transform.position.x>8?moonward:new Vector3(.31f,1,.28f).normalized);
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
