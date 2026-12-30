Shader "World/Network Architecture"{
 Properties{_ScaleModel("Miniature",Float)=0 _Active("Activity",Float)=0}
 SubShader{ Tags{"RenderType"="Opaque"} Cull Off
 Pass{
 CGPROGRAM
 #pragma vertex vs
 #pragma fragment fs
 #pragma target 4.0
 #include "Obsidian.cginc"
 float _ScaleModel,_Active;
 struct Frame{float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float3 data:TEXCOORD2;float3 objectPoint:TEXCOORD3;float3 objectNormal:TEXCOORD4;};
 Frame vs(app v){
  Frame f;f.pos=UnityObjectToClipPos(v.vertex);f.world=mul(unity_ObjectToWorld,v.vertex).xyz;
  f.normal=UnityObjectToWorldNormal(v.normal);f.data=v.data;
  f.objectPoint=v.vertex.xyz;f.objectNormal=v.normal;return f;
 }
 float4 fs(Frame i):SV_Target{
  float3 p=i.objectPoint;
  float3 dir=_WorldSpaceCameraPos-i.world;float dist=length(dir);dir/=max(.001,dist);
  float3 n=normalize(i.normal);if(dot(dir,n)<0)n=-n;
  float3 L=normalize(float3(-.38,.762,.52));
  float3 R=reflect(-dir,n);
  float edge=pow(1.-saturate(dot(dir,n)),3.);
  float lum=i.data.x,m=round(i.data.y),le=i.data.z;
  float3 cool=float3(.955,.981,1.),mintColor=float3(.18,1.,.69);
  float3 base=lum*cool*(.096+.19*saturate(dot(n,L))+.21*saturate(n.y));
  float spec=pow(saturate(dot(R,L)),24.);
  float skyshine=exp(-7.*abs(R.y+.054));
  float2 wall=float2(dot(p.xz,float2(-i.objectNormal.z,i.objectNormal.x)),p.y);
  if(m==5 && abs(n.y)<.86){
   // Deep louvers with moving data channels, instead of apartment windows.
   float2 g=wall*float2(.84,.54);
   float2 aa=clamp(fwidth(g),.005,.51);
   float2 f=abs(frac(g)-.5);
   float2 inset=1.-smoothstep(.452-aa*.45,.452+aa*.45,f);
   float stripe=random2(float2(floor(g.x),floor(p.y*.039)));
   float segment=exp(-abs(frac(g.y*.076+stripe-_Time.y*.093)-.48)*27.);
   float lines=smoothstep(.27,.34,f.x)*(1.-smoothstep(.34,.41,f.x));
   float3 reflected=stormSky(townDirection(R),3);
   float trim=smoothstep(.42,.49,f.x);
   float luminance=.0025+.011*stripe+.013*edge+.006*skyshine;
   base=lerp(cool*.0026,(luminance*cool+reflected*(.7+.54*edge)),inset.x*inset.y);
   base+=cool*(.021*trim+.047*spec+.49*segment*lines*step(.77,stripe))*(1.-saturate(aa.x));
   float optic=smoothstep(.06,.2,f.x)*(1.-smoothstep(.2,.281,f.x));
   float slot=1.-smoothstep(.041,.115+aa.y,abs(f.y-.17));
   float pin=step(.882,random2(floor(g)+7.91));
   base+=cool*(.24+.91*stripe)*pin*slot*optic;
   base+=mintColor*step(.895,stripe)*(.37+segment)*lines*inset.y*(1.-aa.x);
   base+=float3(.034,.079,.073)*exp(-abs(p.y-91.64)*1.4);
   base+=cool*.18*pow(saturate(1.-abs(abs(dot(normalize(i.objectNormal),normalize(float3(.7,0.,.31))))-.6)*5.),4.)*edge;
  }else if(m==4){
   base+=cool*(.009*skyshine+.022*edge+.147*spec);
  }else if(m==2)base=float3(.012,.022,.03)+cool*(.21*edge+.48*spec);
  if(m==7)base=.0022;
  if(m==16){
   float pulse=exp(-abs(frac(p.y*.029-_Time.y*.19)-.56)*17.);
   le*=.085+1.84*pulse;
  }
  if(m==4||m==5){
   float crease=1.-smoothstep(.013,.069+fwidth(p.y),abs(frac(p.y*.75)-.5));
   float edgeAO=1.-.32*crease*(1.-smoothstep(.1,.51,fwidth(p.y)));
   float exposed=pow(saturate(dot(n,normalize(_MoonLocal.xyz+float3(0.,.18,0.)))),2.);
   base=base*edgeAO+cool*.014*exposed+.24*cool*pow(saturate(dot(R,_MoonLocal.xyz)),48.);
  }
  float3 light=m==16?float3(.49,.82,.93):m==9?mintColor:m==15?float3(1.,.98,.944):float3(.92,.967,1.);
  if(_ScaleModel>.5){
   clip(i.world.y-.884);
   base=dot(base,float3(.22,.71,.07))*1.43+(.012+.074*edge)*cool;
   base+=_Active*pow(edge,4.)*mintColor*.047;
   base+=le*lerp(light,mintColor,_Active*.65)*1.03;
   return float4(base,1.);
  }
  base+=moonTint()*(.113+.41*saturate(dot(n,_MoonLocal.xyz)))*(.4+lum);
  base=base*.67+(.013+lum*.18)*_Lightning*cool;
  base+=le*light*(m==9?1.52:1.);
  float3 toCore=-townPoint(i.world);
  float coreLight=pow(saturate(dot(normalize(toCore),townDirection(n))),2.)*exp(-length(toCore)*.009);
  base+=coreLight*float3(.011,.022,.037);
  if(m==4||m==2){
   float3 brushed=tex2D(_Steel,wall*.064).rgb;
   float rough=tex2D(_SteelGloss,wall*.064).r;
   base*=.82+.32*dot(brushed,float3(.21,.72,.07));
   base+=stormSky(townDirection(R),2.+rough*3.)*(.38+edge);
  }
  return float4(gulf(base,_WorldSpaceCameraPos,-dir,dist),1);
 }
 ENDCG
 }}
}
