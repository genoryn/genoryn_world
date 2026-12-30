Shader "Meridian/Brushed coachwork" {
 Properties { _DistrictCube("Local environment",Cube)="black"{} }
 SubShader {Tags{"RenderType"="Opaque"} Cull Off
 Pass {
 CGPROGRAM
 #pragma target 4.0
 #pragma vertex coachVert
 #pragma fragment coachFrag
 #include "Obsidian.cginc"
 samplerCUBE _DistrictCube;
 float _CaptureWeight;
 struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float3 local:TEXCOORD2;float3 data:TEXCOORD3;};
 V coachVert(app v){
  V o;
  o.pos=UnityObjectToClipPos(v.vertex);
  o.normal=UnityObjectToWorldNormal(v.normal);
  o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
  o.local=v.vertex.xyz;o.data=v.data;
  return o;
 }
 float3 paint(V i,float3 d,float dist){
  float m=round(i.data.x);
  if(m==3.)return float3(.08,2.78,1.92);
  if(m==4.)return float3(3.9,4.51,4.72);
  if(m==10.)return float3(.123,.157,.162)*(.66+.31*step(.38,frac(i.data.y*26.)));
  if(m==9.)return float3(3.8,.064,.016);
  float3 n=normalize(i.normal);
  if(dot(n,d)<0)n=-n;
  float3 p=i.local;
  float2 uv=abs(n.y)>.76?p.xz:abs(n.x)>.67?p.zy:p.xy;
  float2 grain=tex2D(_SteelNormal,uv*float2(.83,1.8)).rg-.5;
  float brushed=tex2D(_Steel,uv*.72).r;
  float detail=1.-smoothstep(4.,15.,dist);
  // Water beads keep their position on the vehicle as it banks.
  float2 cell=uv*float2(101.,87.);
  float seed=random2(floor(cell));
  float2 droplet=frac(cell)-.4-seed*.22;
  float drops=detail*smoothstep(.57,.82,seed)*(1.-smoothstep(.03,.19,length(droplet)));
  n=normalize(n+float3(grain.x,grain.y,grain.x)*.047*detail+float3(droplet.xy,droplet.x)*drops*1.8);
  float3 r=reflect(-d,n);
  float edge=pow(1-saturate(dot(n,d)),4.);
  float3 cool=float3(.86,.925,1.);
  float3 ice=float3(.2,1.,.75);
  float3 amber=float3(1.,.514,.154);
  float3 key=normalize(float3(-.48,.77,.3));
  float fresnel=.045+.83*edge;
  float diffuse=.21+.56*saturate(n.y)+.36*saturate(dot(n,key));
  float3 tint=m==7?amber:cool;
  float dark=m==1||m==5;
  float soft=m==2||m==8;
  float rough=soft?.62:m==5?.09:m==1?.23:m==6?.18:.27;
  float3 probe=texCUBElod(_DistrictCube,float4(r,rough*5.)).rgb*_CaptureWeight;
  float3 env=lerp(float3(.001,.003,.005),float3(.089,.13,.194),smoothstep(-.2,1.,r.y));
  env+=probe*(1.25+.38*edge);
  // Long reflections of the station's linear luminaires and track induction strips.
  float3 axis=normalize(mul((float3x3)unity_WorldToObject,r));
  float belt=abs(axis.y-.36+.135*axis.z);
  float bevel=abs(axis.y+.37+.12*axis.x);
  float ribbon=abs(axis.x+.58+.36*axis.y);
  float h=exp(-belt*21.)+.67*exp(-belt*146.);
  float3 shine=cool*(.31*h+.51*exp(-ribbon*59.)+.26*exp(-abs(axis.y-.855)*56.));
  shine+=ice*(.13*exp(-bevel*9.)+.57*exp(-bevel*126.));
  shine+=cool*3.4*pow(saturate(dot(r,key)),132.);
  float wire=exp(-abs(axis.y+.078)*85.);
  shine+=ice*wire*.18;
  float3 reflection=env+shine*(soft?.13:.87);
  float3 result;
  if(soft){
   float2 pores=uv*131.;
   pores.x+=.5*frac(.5*floor(pores.y))*2.;
   float aa=1.-smoothstep(.19,.52,length(fwidth(pores)));
   float cut=(1.-smoothstep(.09,.21,length(frac(pores)-.5)))*aa;
   float nap=.96+.09*brushed-.46*cut;
   result=cool*(m==2?.031:.009)*diffuse*nap+reflection*(.038+.14*edge);
   result+=cool*pow(edge,.66)*.026*diffuse;
  }else if(dark){
   result=(m==5?float3(.003,.009,.011):float3(.011,.016,.022))*diffuse+reflection*(fresnel+(m==5?.17:.07));
  }else{
   result=tint*((m==6?.052:.193)*diffuse*(.89+.24*brushed)+reflection*(.56+.32*edge));
  }
  result+=cool*(.24+drops*.62)*_Lightning*(.3+saturate(n.y))*(soft?.15:1.);
  result+=float3(.5,.67,.82)*drops*.22;
  return result;
 }
 float4 coachFrag(V i):SV_Target {
  float3 toEye=_WorldSpaceCameraPos-i.world;
  float dist=max(.001,length(toEye));float3 d=toEye/dist;
  float3 lit=paint(i,d,dist);
  if(dist>8.)lit=lerp(lit,gulf(lit,_WorldSpaceCameraPos,-d,dist),smoothstep(8.,26.,dist));
  return float4(lit,1.);
 }
 ENDCG
 }
 }
}
