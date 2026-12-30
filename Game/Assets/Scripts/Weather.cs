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
 static readonly string[] mapNames={"_Basalt","_BasaltNormal","_BasaltGloss","_Steel","_SteelNormal","_SteelGloss"};
 static readonly string[] assetNames={"granite_tile_02_diff","granite_tile_02_nor_gl","granite_tile_02_rough","metal_plate_02_diff","metal_plate_02_nor_gl","metal_plate_02_rough"};
 bool mapsLoading;
 public bool LoadingMaps=>mapsLoading;
 string MapFile(int i,bool large)=>"Atmosphere/"+assetNames[i]+(large?"_4k":"_2k");
 void BindMap(int i,Texture2D tex){
  var old=Shader.GetGlobalTexture(mapNames[i]);
  if(!tex||tex==old)return;
  Shader.SetGlobalTexture(mapNames[i],tex);
  if(old&&old.name.StartsWith(assetNames[i],System.StringComparison.Ordinal))Resources.UnloadAsset(old);
 }
 void LoadMaps(bool large){
  loadedLarge=large;
  Shader.SetGlobalTexture("_StormSky",Resources.Load<Texture2D>("Atmosphere/wasteland_clouds_puresky_4k"));
  for(int i=0;i<mapNames.Length;i++)BindMap(i,Resources.Load<Texture2D>(MapFile(i,large)));
 }
 System.Collections.IEnumerator SwapMaps(){
  mapsLoading=true;
  while(loadedLarge!=(Tier>=2)){
   bool large=Tier>=2;
   for(int i=0;i<mapNames.Length;i++){
    var request=Resources.LoadAsync<Texture2D>(MapFile(i,large));
    yield return request;
    BindMap(i,request.asset as Texture2D);
   }
   loadedLarge=large;
  }
  mapsLoading=false;
 }
 AudioLowPassFilter rainFilter;
 float cover=1;
 float burst;
 public static Material Mat(string n)=>new Material(Resources.Load<Shader>(n));
 void Awake(){
  eye=GetComponent<Camera>();
  eye.allowHDR=true;eye.allowMSAA=true;eye.farClipPlane=1100;eye.nearClipPlane=.052f;
  optics=Mat("Lens");Workshop.skin=Mat("Surface");Workshop.pavement=Mat("Paving");
  RenderSettings.skybox=Mat("Vault");RenderSettings.fog=false;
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
  rainField=rain;rainBounds=rain.bounds;SetupLens();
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
 AudioSource motor,rumble,sound;
 Transform bolt;
 public float flashAt=14,lastThunder=-100,oldSpeed;

 AudioClip squall;float closeAt=64;bool heavyStrike;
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
  if(!squall)squall=Resources.Load<AudioClip>("Squall");
  heavyStrike=!stormFrame&&Time.time>=closeAt;
  if(heavyStrike)closeAt=Time.time+Random.Range(76,144);
  bolt=t.Build("Sheet lightning").transform;
  bolt.position=new(side*(heavyStrike?112:184),0,depth);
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
  SetupRadio();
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
 float ambienceLevel=1;
 void Update(){
  FlushLook();
  if(!radio)Soundscape();
  MixRadio();
  burst=reviewRain>=0?reviewRain:Downpour(Time.time);Shader.SetGlobalFloat("_Downpour",burst);
  // Filter the rain bus alone. The music, traction and voices stay clear.
  float inside=1-SmoothStep(0,1,InverseLerp(7.38f,9.25f,transform.position.x));
  cover=Lerp(cover,sheltered?1:inside,1-Exp(-Time.deltaTime*5));
  canopy=Lerp(canopy,sheltered?0:UnderRoof(transform.position),1-Exp(-Time.deltaTime*6));
  float target=ServerArrival?.105f:Announcing?.28f:talking?.30f:boarding.isPlaying?.51f:1;
  ambienceLevel=Lerp(ambienceLevel,target,1-Exp(-Time.deltaTime*(target<ambienceLevel?28:4)));
  float duck=ambienceLevel;
  MixFoley(duck);DryTraces();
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
  if(d>(heavyStrike?.39f:.78f)&&lastThunder<flashAt){
   bool near=heavyStrike&&squall;
   sound.volume=(talking||Announcing?.115f:near?.69f:.32f)*Lerp(1,near?.69f:.51f,cover)*(1-.29f*canopy);
   if(near)sound.PlayOneShot(squall);else sound.Play();
   lastThunder=Time.time;
  }
  if(d>2)flashAt=Time.time+Random.Range(8f,21f)/Max(.74f,burst);
  float flash=d<0?0:Exp(-d*8)+.39f*Exp(-Abs(d-.275f)*13);
  Shader.SetGlobalFloat("_Lightning",flash*(heavyStrike?.52f:.36f));
 }
 Camera mirror;
 RenderTexture reflection;
 readonly RenderTexture[] paneRef=new RenderTexture[3];
 static readonly string[] paneTex={"_LeftGlass","_RightGlass","_EndGlass"};
 static readonly string[] paneMatrix={"_LeftVP","_RightVP","_EndVP"};
 void GlassView(int k,Vector3 inward,Vector3 onPlane,float fade){
  if(fade<=.001f)return;
  var rt=paneRef[k];
  int w=Max(128,(int)(eye.pixelWidth*GlassScale)),h=Max(96,(int)(eye.pixelHeight*GlassScale));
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
  GuidePass();
  var p=transform.position;float y=p.y>4.51f?District.Deck:0;
  Shader.SetGlobalFloat("_MirrorY",-30);
  Shader.SetGlobalVector("_PaneGain",Vector4.zero);
  if(p.y-y<.06f||p.y>9.33f||p.x< -8||p.x>26||Abs(p.z)>52.45f)return;
  if(!mirror){mirror=Workshop.Object<Camera>("Deck reflection");mirror.enabled=false;}
  float scale=ImageScale;
  int w=Max(128,(int)(eye.pixelWidth*scale)),h=Max(96,(int)(eye.pixelHeight*scale));
  if(!reflection || reflection.width!=w||reflection.height!=h){
   if(reflection){reflection.Release();Destroy(reflection);}
   reflection=new RenderTexture(w,h,24,RenderTextureFormat.ARGBHalf){useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear};
   reflection.Create();
  }
  mirror.CopyFrom(eye);mirror.enabled=false;mirror.targetTexture=reflection;mirror.allowMSAA=false;
  mirror.cullingMask=eye.cullingMask & ~((1<<8)|(1<<9)|(1<<10));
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
  if(Tier>0&&Abs(p.x)<7.64f&&Abs(p.z)<52.45f){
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
  ConfigurePlate(false);
  EndFootfalls();
  if(radio)Destroy(radio);
  foreach(var r in paneRef)if(r){r.Release();Destroy(r);}
  if(vapor)Destroy(vapor);
  if(reflection){reflection.Release();Destroy(reflection);}
  if(mirror)Destroy(mirror.gameObject);
  if(guide)Destroy(guide.gameObject);Release(ref gbuffer);
  if(resolve)Destroy(resolve);if(optics)Destroy(optics);
 }
 void OnRenderImage(RenderTexture src,RenderTexture dst){Finish(src,dst);}
}
