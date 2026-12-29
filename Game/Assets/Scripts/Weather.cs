using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

public sealed partial class Weather:MonoBehaviour{
 Camera eye;Material optics;
 public bool sheltered;
 public float speed;
 AudioSource storm,wind,roof;
 Texture3D vapor;
 float canopy;
 public float RainLevel=>burst;
 public float Shelter=>canopy;
 public float reviewRain=-1;
 public bool stormFrame;
 static void LoadMaps(){
  void Map(string uniform,string asset)=>Shader.SetGlobalTexture(uniform,Resources.Load<Texture2D>("Atmosphere/"+asset));
  Map("_StormSky","wasteland_clouds_puresky_4k");
  Map("_Basalt","granite_tile_02_diff_2k");Map("_BasaltNormal","granite_tile_02_nor_gl_2k");Map("_BasaltGloss","granite_tile_02_rough_2k");
  Map("_Steel","metal_plate_02_diff_2k");Map("_SteelNormal","metal_plate_02_nor_gl_2k");Map("_SteelGloss","metal_plate_02_rough_2k");
 }
 AudioLowPassFilter rainFilter;
 float cover=1;
 float burst;
 public static Material Mat(string n)=>new Material(Resources.Load<Shader>(n));
 void Awake(){
  eye=GetComponent<Camera>();
  eye.allowHDR=true;eye.allowMSAA=true;eye.farClipPlane=1100;eye.nearClipPlane=.052f;
  optics=Mat("Lens");Workshop.skin=Mat("Surface");Workshop.pavement=Mat("Paving");
  RenderSettings.skybox=Mat("Vault");RenderSettings.fog=false;LoadMaps();
  var source=Resources.Load<TextAsset>("Stratus");
  vapor=new Texture3D(192,64,192,TextureFormat.RG16,false){wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear};
  vapor.wrapModeV=TextureWrapMode.Clamp;vapor.SetPixelData(source.bytes,0);vapor.Apply(false,true);
  Shader.SetGlobalTexture("_Stratus",vapor);
  Resources.UnloadAsset(source);
  var rng=new System.Random(562);var tex=new Texture2D(256,256,TextureFormat.RGBA32,true,true);
  var pix=new Color32[256*256];
  for(int j=0;j<pix.Length;j++)pix[j]=new Color32((byte)rng.Next(256),(byte)rng.Next(256),0,255);
  tex.SetPixels32(pix);tex.wrapMode=TextureWrapMode.Repeat;tex.filterMode=FilterMode.Trilinear;tex.Apply(true,true);
  Shader.SetGlobalTexture("_Dither",tex);
  storm=Workshop.Object<AudioSource>("Rain outside",transform);
  storm.clip=Resources.Load<AudioClip>("Rainfall");storm.loop=true;storm.volume=0;storm.Play();
  roof=RoofRain();
  rainFilter=storm.gameObject.AddComponent<AudioLowPassFilter>();rainFilter.lowpassResonanceQ=1;rainFilter.cutoffFrequency=830;wind=Ambience(142,.026f);
  PrepareFoley();
  var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
  float R()=>(float)rng.NextDouble();
  for(int j=0;j<62720;j++){
   var p=new Vector3(R(),R(),R());int n=v.Count;
   for(int a=0;a<4;a++)v.Add(p);
   uv.Add(new(-1,-1));uv.Add(new(-1,1));uv.Add(new(1,1));uv.Add(new(1,-1));
   tri.AddRange(new[]{n,n+1,n+2,n+2,n+3,n});
  }
  var rain=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};rain.SetVertices(v);rain.SetUVs(0,uv);rain.SetTriangles(tri,0);rain.bounds=new Bounds(Vector3.zero,Vector3.one*3500);
  Workshop.Part("Rain",rain,Mat("Weather"),null).layer=9;
 }
 AudioSource Ambience(int seed,float filter){
  var rng=new System.Random(seed);float R()=>((float)rng.NextDouble()*2-1);
  const int Hz=24000;var buffer=new float[Hz*8];float a=0,b=0;
  for(int j=0;j<buffer.Length;j++){
   a+=filter*(R()-a);b+=(R()-b)*.021f;buffer[j]=a*.32f+b*.38f;
  }
  var clip=AudioClip.Create("Storm",buffer.Length,1,Hz,false);clip.SetData(buffer,0);
  var a1=Workshop.Object<AudioSource>("Wind",transform);a1.clip=clip;a1.volume=0;a1.loop=true;a1.Play();return a1;
 }
 public float train;
 public bool muted,talking;
 AudioSource music,motor,rumble,sound;
 Transform bolt;
 public float flashAt=14,lastThunder=-100,oldSpeed;
 int song=4;
 Vector3 flashDirection=Vector3.right;
 public void Strike(float side=1,float depth=0){
  if(bolt){Destroy(bolt.GetComponent<MeshFilter>().sharedMesh);Destroy(bolt.gameObject);}
  var t=new Workshop();
  var rng=new System.Random(803+(int)(flashAt*13));
  float R()=>(float)rng.NextDouble()-.5f;
  void Fork(Vector3 a,Vector3 b,float w,int depthLeft,bool branches){
   if(depthLeft==0){t.Beam(a,b,w,w,.13f,8,w>.1f?14:6);return;}
   var mid=(a+b)*.5f+(b-a).magnitude*.31f*new Vector3(R(),R()*.42f,R());
   Fork(a,mid,w,depthLeft-1,branches);Fork(mid,b,w*.97f,depthLeft-1,branches);
   if(branches&&depthLeft>=3&&R()>.04)
    Fork(mid,mid+new Vector3(R()*43,-11-11*R(),R()*61),w*.47f,depthLeft-2,false);
  }
  Fork(new(-23,128,21),new(12,-45,-17),.21f,7,true);
  bolt=t.Build("Sheet lightning").transform;
  bolt.position=new(side*184,0,depth);
  flashDirection=(bolt.position+Vector3.up*56).normalized;
 }
 AudioSource RoofRain(){
  var src=Workshop.Object<AudioSource>("Rain on the roof",transform);
  src.clip=storm.clip;src.pitch=.684f;src.time=3.64f;
  var skin=src.gameObject.AddComponent<AudioLowPassFilter>();
  skin.lowpassResonanceQ=1.3f;skin.cutoffFrequency=2950;
  src.volume=0;src.loop=true;src.Play();return src;
 }
 public static float UnderRoof(Vector3 p){
  float u=Abs(p.x-14.23f)/5.99f;
  float lip=5.22f+.87f*Pow(Clamp01(u),4);
  float z=Abs(p.z+15);
  if(p.y<4.37f||p.y>8.6f||z>10.52f)return 0;
  return SmoothStep(0,1,InverseLerp(lip-.21f,lip+.61f,z))*SmoothStep(1,0,InverseLerp(.92f,1.02f,u));
 }
 public static float Downpour(float t){
  float longWave=.5f+.5f*Sin(t*TauRain/292+.36f);
  float squall=.5f+.5f*Sin(t*TauRain/48+.91f*Sin(t*.048f));
  return .43f+.65f*longWave+.36f*squall+.043f*Sin(t*.71f);
 }
 const float TauRain=2*PI;
 void Soundscape(){
  music=gameObject.AddComponent<AudioSource>();music.volume=0;
  motor=gameObject.AddComponent<AudioSource>();rumble=gameObject.AddComponent<AudioSource>();
  sound=gameObject.AddComponent<AudioSource>();
  int rate=24000;float[] hum=new float[rate*4],clap=new float[rate*6];
  var rng=new System.Random(31);float roll=0,low=0;
  for(int j=0;j<clap.Length;j++){
   float t=j/(float)rate;
   float noise=(float)rng.NextDouble()*2-1;
   roll+=.04f*(noise-roll);low+=.028f*(roll-low);
   clap[j]=Clamp((low*4+roll*.46f)*Exp(-t*.65f)*(.53f+.47f*Sin(t*11)*Sin(t*7))+.16f*noise*Exp(-t*12),-.9f,.9f);
   if(j<hum.Length)hum[j]=.29f*Sin(2*PI*t*51)+.21f*Sin(2*PI*t*102)+.057f*Sin(2*PI*t*612+Sin(PI*t)*.34f)+.19f*roll;
  }
  motor.clip=AudioClip.Create("Traction",hum.Length,1,rate,false);motor.clip.SetData(hum,0);motor.loop=true;motor.volume=0;motor.Play();
  sound.clip=AudioClip.Create("Distant thunder",clap.Length,1,rate,false);sound.clip.SetData(clap,0);
  rumble.clip=wind.clip;rumble.loop=true;rumble.volume=0;rumble.Play();
 }
 void Update(){
  if(!music)Soundscape();
  if(!music.isPlaying&&!muted){
   music.clip=Resources.Load<AudioClip>("Licensed/Night"+song);
   if(music.clip){music.Play();Debug.Log("Meridian radio "+song+" / "+music.clip.length+" s");}
   song=song%10+1;
  }
  music.volume=MoveTowards(music.volume,muted?0:(talking||Announcing)?.016f:sheltered?.076f:.028f,Time.deltaTime*.27f);
  burst=reviewRain>=0?reviewRain:Downpour(Time.time);Shader.SetGlobalFloat("_Downpour",burst);
  // Filter the rain bus alone. The music, traction and voices stay clear.
  float inside=1-SmoothStep(0,1,InverseLerp(7.38f,9.25f,transform.position.x));
  cover=Lerp(cover,sheltered?1:inside,1-Exp(-Time.deltaTime*5));
  canopy=Lerp(canopy,sheltered?0:UnderRoof(transform.position),1-Exp(-Time.deltaTime*6));
  float duck=Announcing?.32f:talking||boarding.isPlaying?.51f:1;
  MixFoley(duck);
  rainFilter.cutoffFrequency=Exp(Lerp(Lerp(Log(14500),Log(1850),canopy),Log(830),cover));
  storm.volume=Lerp(Lerp(.156f,.072f,canopy),.024f+.005f*train,cover)*burst*duck;
  storm.pitch=.94f+.042f*burst+.026f*Sin(.72f*Time.time);
  roof.volume=.044f*(canopy+.17f*cover)*burst*duck;
  wind.volume=Lerp(wind.volume,Lerp((.108f+speed*.019f)*(1-.72f*canopy),.012f+.013f*train,cover)*duck,Time.deltaTime*3);
  motor.pitch=.57f+1.02f*train;float change=Abs(oldSpeed-train);oldSpeed=Lerp(oldSpeed,train,Time.deltaTime*.64f);
  motor.volume=duck*(.004f+.039f*train+.26f*Min(.45f,change));
  rumble.pitch=.3f+.72f*train;rumble.volume=duck*train*(.132f+.089f*Pow(Max(0,Sin(District.Travel(servicePhase)*.885f)),10));
  float d=stormFrame?.11f:Time.time-flashAt;
  if(d>=0&&d<.22f&&!bolt){if(stormFrame)Strike(1,-97);else Strike(Random.value<.62f?1:-1,Random.Range(-136f,136f));}
  Shader.SetGlobalVector("_FlashDir",Shader.GetGlobalMatrix("_ToCity").MultiplyVector(flashDirection));
  if(bolt&&(d>=.22f||d<0)){Destroy(bolt.GetComponent<MeshFilter>().sharedMesh);Destroy(bolt.gameObject);bolt=null;}
  if(d>.78f&&lastThunder<flashAt){sound.volume=(talking?.13f:.36f)*Lerp(1,.51f,cover)*(1-.29f*canopy);sound.Play();lastThunder=Time.time;}
  if(d>2)flashAt=Time.time+Random.Range(16f,43f)/Max(.74f,burst);
  float flash=d<0?0:Exp(-d*8)+.39f*Exp(-Abs(d-.275f)*13);
  Shader.SetGlobalFloat("_Lightning",flash*.36f);
 }
 Camera mirror;
 RenderTexture reflection;
 readonly RenderTexture[] paneRef=new RenderTexture[3];
 static readonly string[] paneTex={"_LeftGlass","_RightGlass","_EndGlass"};
 static readonly string[] paneMatrix={"_LeftVP","_RightVP","_EndVP"};
 void GlassView(int k,Vector3 inward,Vector3 onPlane,float fade){
  if(fade<=.001f)return;
  var rt=paneRef[k];
  int w=Max(128,(int)(eye.pixelWidth*.44f)),h=Max(96,(int)(eye.pixelHeight*.44f));
  if(!rt||rt.width!=w||rt.height!=h){
   if(rt){rt.Release();Destroy(rt);}
   rt=paneRef[k]=new RenderTexture(w,h,24,RenderTextureFormat.ARGBHalf){filterMode=FilterMode.Bilinear};
   rt.Create();
  }
  mirror.CopyFrom(eye);mirror.enabled=false;mirror.targetTexture=rt;mirror.allowMSAA=false;
  mirror.cullingMask=1<<11;mirror.clearFlags=CameraClearFlags.SolidColor;mirror.backgroundColor=Color.black;
  Vector3 p=transform.position;
  p-=2*Vector3.Dot(inward,p-onPlane)*inward;
  mirror.transform.SetPositionAndRotation(p,Quaternion.LookRotation(Vector3.Reflect(transform.forward,inward),Vector3.Reflect(transform.up,inward)));
  mirror.ResetWorldToCameraMatrix();mirror.ResetProjectionMatrix();
  var vp=mirror.worldToCameraMatrix;
  var n=vp.MultiplyVector(inward);var at=vp.MultiplyPoint(onPlane+inward*.014f);
  mirror.projectionMatrix=mirror.CalculateObliqueMatrix(new Vector4(n.x,n.y,n.z,-Vector3.Dot(n,at)));
  Shader.SetGlobalMatrix(paneMatrix[k],mirror.projectionMatrix*vp);
  mirror.Render();Shader.SetGlobalTexture(paneTex[k],rt);
 }
 void OnPreCull(){
  var p=transform.position;float y=p.y>4.51f?District.Deck:0;
  Shader.SetGlobalFloat("_MirrorY",-30);
  Shader.SetGlobalVector("_PaneGain",Vector4.zero);
  if(p.y-y<.06f||p.y>9.33f||p.x< -8||p.x>26||Abs(p.z)>52.45f)return;
  if(!mirror){mirror=Workshop.Object<Camera>("Deck reflection");mirror.enabled=false;}
  float scale=QualitySettings.antiAliasing>=4?.82f:.62f;
  int w=Max(128,(int)(eye.pixelWidth*scale)),h=Max(96,(int)(eye.pixelHeight*scale));
  if(!reflection || reflection.width!=w||reflection.height!=h){
   if(reflection){reflection.Release();Destroy(reflection);}
   reflection=new RenderTexture(w,h,24,RenderTextureFormat.ARGBHalf){useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear};
   reflection.Create();
  }
  mirror.CopyFrom(eye);mirror.enabled=false;mirror.targetTexture=reflection;mirror.allowMSAA=false;
  mirror.cullingMask=eye.cullingMask & ~((1<<8)|(1<<9));
  Vector3 f=transform.forward;p.y=2*y-p.y;f.y=-f.y;
  mirror.transform.SetPositionAndRotation(p,Quaternion.LookRotation(f,Vector3.up));
  mirror.ResetWorldToCameraMatrix();mirror.ResetProjectionMatrix();
  var vp=mirror.worldToCameraMatrix;var n=vp.MultiplyVector(Vector3.up);
  var point=vp.MultiplyPoint(new Vector3(0,y+.013f,0));
  mirror.projectionMatrix=mirror.CalculateObliqueMatrix(new Vector4(n.x,n.y,n.z,-Vector3.Dot(n,point)));
  // The cabin surfaces also render into this camera. Never sample its own active target.
  Shader.SetGlobalTexture("_Water",Texture2D.blackTexture);
  mirror.Render();
  Shader.SetGlobalMatrix("_RefVP",mirror.projectionMatrix*vp);
  Shader.SetGlobalTexture("_Water",reflection);Shader.SetGlobalFloat("_MirrorY",y);
  if(Abs(p.x)<7.64f&&Abs(p.z)<52.45f){
   var fwd=transform.forward;
   float left=InverseLerp(.28f,-.17f,fwd.x)*InverseLerp(14,3,7.66f+p.x);
   float right=InverseLerp(-.28f,.17f,fwd.x)*InverseLerp(14,3,7.66f-p.x);
   float end=InverseLerp(19,37,Abs(p.z))*InverseLerp(.01f,.61f,fwd.z*Sign(p.z));
   GlassView(0,Vector3.right,Vector3.left*7.66f,left);
   GlassView(1,Vector3.left,Vector3.right*7.66f,right);
   GlassView(2,-Sign(p.z)*Vector3.forward,Vector3.forward*Sign(p.z)*(p.y>4.51f?51.74f:56.92f),end);
   Shader.SetGlobalVector("_PaneGain",new Vector4(left,right,end,Sign(p.z)));
  }
 }
 void OnDestroy(){
  foreach(var r in paneRef)if(r){r.Release();Destroy(r);}
  if(vapor)Destroy(vapor);
  if(reflection){reflection.Release();Destroy(reflection);}
  if(mirror)Destroy(mirror.gameObject);
 }
 void OnRenderImage(RenderTexture src,RenderTexture dst){
  var a=RenderTexture.GetTemporary(Max(src.width/3,1),Max(src.height/3,1),0,RenderTextureFormat.ARGBHalf);
  var b=RenderTexture.GetTemporary(Max(src.width/6,1),Max(src.height/6,1),0,RenderTextureFormat.ARGBHalf);
  Graphics.Blit(src,a,optics,0);Graphics.Blit(a,b,optics,1);optics.SetTexture("_Glow",b);
  var c=RenderTexture.GetTemporary(Max(src.width/12,1),Max(src.height/12,1),0,RenderTextureFormat.ARGBHalf);
  var d=RenderTexture.GetTemporary(Max(src.width/24,1),Max(src.height/24,1),0,RenderTextureFormat.ARGBHalf);
  Graphics.Blit(b,c,optics,1);Graphics.Blit(c,d,optics,1);optics.SetTexture("_Wide",d);
  Graphics.Blit(src,dst,optics,2);
  RenderTexture.ReleaseTemporary(a);RenderTexture.ReleaseTemporary(b);
  RenderTexture.ReleaseTemporary(c);RenderTexture.ReleaseTemporary(d);
 }
}