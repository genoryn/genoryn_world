Shader "World/Pane"{
 SubShader{Tags{"Queue"="Transparent"} ZWrite Off Cull Back Blend SrcAlpha OneMinusSrcAlpha Pass{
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
 struct o{float4 pos:SV_POSITION;float2 u:TEXCOORD0;float3 world:TEXCOORD1;float side:TEXCOORD2;};
 o vs(app v){
  o a;a.pos=UnityObjectToClipPos(v.vertex);a.side=abs(v.normal.x);
  a.u=abs(v.normal.z)>.5?v.vertex.xy:v.vertex.zy;a.world=v.vertex.xyz;return a;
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
  float attenuation=1.-smoothstep(1.1,5.6,distance(i.world,_WorldSpaceCameraPos));
  float sheen=water.y*attenuation;
  float a=saturate((.223*water.x+.281*water.y)*attenuation*_Downpour);
  float3 light=float3(.49,.71,.81)*(.74+_Lightning*1.5)+float3(.5,.35,.17)*saturate(sin(u.x*1.22));
  float3 reflected=0.;
  if(i.side>.5){
   if(i.world.x<0)reflected=_PaneGain.x*glassSample(mul(_LeftVP,float4(i.world,1)),_LeftGlass);
   else reflected=_PaneGain.y*glassSample(mul(_RightVP,float4(i.world,1)),_RightGlass);
  }else if(i.world.z*_PaneGain.w>0)reflected=_PaneGain.z*glassSample(mul(_EndVP,float4(i.world,1)),_EndGlass);
  reflected+=float3(.046,.134,.102)*water.y;
  float3 eye=normalize(_WorldSpaceCameraPos-i.world);
  float edge=pow(1.-abs(i.side>.5?eye.x:eye.z),3.);
  float glass=.046+.069*edge+.047*smoothstep(52.,21.,_Altitude);
  float alpha=a+glass*(1.-a);
  float3 film=light*saturate(sheen*1.4)*a+min(reflected,2.2)*glass*(1.-a);
  return wetLens(i.pos.xy,water,attenuation,film,alpha);
 }
 ENDCG
 }}
}
