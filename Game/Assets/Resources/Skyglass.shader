Shader "World/Skyglass"{
 SubShader{Tags{"Queue"="Transparent"} ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha Pass{
 CGPROGRAM
 #pragma vertex vs
 #pragma fragment fs
 #pragma target 4.0
 #include "Obsidian.cginc"
 #include "Meniscus.cginc"
 float _TrainSpeed,_Travel,_WetGlass;
 sampler2D _LeftGlass,_RightGlass,_EndGlass;
 float4x4 _LeftVP,_RightVP,_EndVP;
 float4 _PaneGain;
 float3 glassSample(float4 proj,sampler2D pane){
  float2 uv=.5+.5*proj.xy/max(.001,proj.w);
  return tex2D(pane,saturate(uv)).rgb;
 }
 struct o{float4 pos:SV_POSITION;float2 u:TEXCOORD0;float3 world:TEXCOORD1;float side:TEXCOORD2;float3 normal:TEXCOORD3;float roof:TEXCOORD4;};
 o vs(app v){
  o a;a.pos=UnityObjectToClipPos(v.vertex);a.world=v.vertex.xyz;a.normal=v.normal;
  a.roof=1.-step(1.5,v.data.y);a.side=abs(v.normal.x);
  a.u=lerp(float2(atan2(v.vertex.x/7.66,max(.0001,abs(v.vertex.z)-46.)/11.6)*9.15,v.vertex.y),float2(v.vertex.x,v.vertex.z),a.roof);
  return a;
 }
 // Each drop has a slightly offset, time-dependent highlight on its windward rim.
 float2 bead(float2 uv,float seed,float2 stretch,float t){
  float2 id=floor(uv);
  float h=random2(id+seed);
  float r=.045+.108*pow(h,3.);
  float2 d=frac(uv)-.5+float2(random2(id+5.),random2(id+33.))*.59-.295;
  d/=stretch;
  float width=max(.004,max(fwidth(uv.x),fwidth(uv.y))*.59);
  float fade=1.-smoothstep(.29,1.42,width);
  float keep=smoothstep(.22,.42,h)*smoothstep(.01,.36,.5+.5*sin(t*(.34+.51*h)+93.*h));
  float edge=length(d);
  float area=1.-smoothstep(r-width,r+width,edge);
  float rim=1.-smoothstep(0.,.27*r+width,abs(edge-.8*r));
  float shine=1.-smoothstep(.012,.48*r+width,length(d-float2(.31,-.46)*r));
  return float2(area*.43,rim*area*.44+shine)*keep*fade;
 }
 float4 fs(o i):SV_Target{
  float t=_Time.y;
  float2 u=i.u;
  u.y-=i.roof*.032*_Travel;
  float2 beads=bead(u*float2(26,21),6.,float2(1.,1.22),t);
  beads+=bead(u*float2(51,47),22.,float2(.83,1.),t)*.14;
  // Sliding drops accelerate, leaving a narrow clear trail in the fine mist.
  float drift=lerp(-_Air.x*.0032,(_Travel-_Air.y)*.0042,i.side);
  float2 wind=float2(drift,.129*t);
  float2 run=float2((u.x+drift*.21)*9.6,u.y*2.6);
  float lane=floor(run.x);
  float h=random2(float2(lane,7));
  run.y+=t*(.33+.26*h)+h*31.+.038*sin(t*3.7+h*44.);
  float x=frac(run.x)-.5-.24*(h-.5)-.03*sin(12.*run.y+lane);
  float tail=frac(run.y)-.14;
  float ribbon=(1.-smoothstep(.012,.074,abs(x)))*smoothstep(-.04,.03,tail)*(1.-smoothstep(.03,.71,tail));
  float head=1.-smoothstep(.017,.063,length(float2(x,tail*2.6)));
  float fade=1.-smoothstep(.04,.3,fwidth(run.x));
  beads*=1.-.87*ribbon*fade;
  beads+=float2(head+.35*ribbon,1.53*head+.17*ribbon)*fade*smoothstep(.15,.8,_Downpour);
  float2 flow=u+wind;flow.x+=.008*sin(18.*flow.y+flow.x*45.);
  float2 runners=bead(flow*float2(21.,5.8),41.,float2(.77,.69),t*.66);
  float2 small=bead((u+wind*1.91)*float2(31,14),16.,float2(1.,1.05),t);
  float2 water=(beads+runners*1.11+small*.46)*_WetGlass;
  float attenuation=1.-smoothstep(1.1,10.2,distance(i.world,_WorldSpaceCameraPos));
  float sheen=water.y*attenuation;
  float a=saturate((.223*water.x+.281*water.y)*attenuation*_Downpour);
  float3 light=float3(.49,.71,.81)*(.74+_Lightning*1.5)+float3(.5,.35,.17)*saturate(sin(u.x*1.22));
  float3 eye=normalize(_WorldSpaceCameraPos-i.world);
  float3 n=normalize(i.normal+float3(0.,.000001,0.));
  float fresnel=pow(1.-saturate(abs(dot(n,eye))),3.);
  float3 r=reflect(-eye,n);
  float roll=pow(saturate(dot(r,normalize(float3(-.52,.54,.65)))),18.);
  float skyline=pow(saturate(1.-abs(r.y-.103)*4.6),5.);
  float glint=pow(saturate(1.-abs(abs(r.x)-.72)*14.),4.);
  float outside=step(8.18,abs(_WorldSpaceCameraPos.x))+step(9.72,_WorldSpaceCameraPos.y)+step(53.,abs(_WorldSpaceCameraPos.z));
  float3 reflected=0.;
  if(i.world.z*_PaneGain.w>0&&_PaneGain.z>.001){
    float4 proj=mul(_EndVP,float4(i.world,1));
    proj.xy+=proj.w*.068*n.xy;
    reflected=_PaneGain.z*glassSample(proj,_EndGlass);
  }
  float3 cloud=cloudLight(townDirection(r));
  float3 env=float3(.055,.114,.135)*(.24+.4*skyline+glint*.27)+float3(.122,.169,.18)*roll+cloud;
  float rain=saturate(a*.69);
  if(outside>.5){
   float alpha=.32+.52*fresnel+.13*i.roof;
   float3 paint=env*(.36+.86*fresnel)+float3(.031,.083,.072)*glint+.087*skyline+.013*water.y;
   return float4(paint+light*rain,alpha);
  }
  float glass=.021+.07*fresnel+.023*smoothstep(52.,21.,_Altitude);
  float alpha=rain+glass*(1.-rain);
  float3 film=light*saturate(sheen*1.43)*rain+min(reflected,1.6)*glass*(1.-rain)*(.82-.47*i.roof)+env*glass*.68;
  return wetLens(i.pos.xy,water,attenuation,film,alpha);
 }
 ENDCG
 }}
}
