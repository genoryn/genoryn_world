Shader "World/Weather"{
 SubShader{ Tags{"Queue"="Transparent+5"} ZWrite Off Cull Off Blend One One
 Pass{
 CGPROGRAM
 #pragma vertex vs
 #pragma fragment fs
 #pragma target 4.0
 #include "UnityCG.cginc"
 struct O{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 tint:TEXCOORD1;};
 float4 _Air;
 float3 _CoasterWind;
 float _ServiceMetres,_AtStop,_Downpour,_Travel,_TrainSpeed,_Lightning;
 O vs(float4 vertex:POSITION,float2 uv:TEXCOORD0){
  O o;float3 r=vertex.xyz;
  float gust=_Air.z;
  // Velocity must be independent of the initial height or the entire storm
  // converges on a single horizontal sheet as the tile wraps.
  float fall=16.4+9.25*frac(r.x*73.13+r.z*53.27);
  float eddy=.17*sin(_Time.y*2.4+r.z*13.);
  // An integral number of tile lengths per service cycle avoids a jump at departure.
  float3 p=r*32.+float3(_Air.x+eddy,-fall*_Time.y,-_Travel*(round(_ServiceMetres/32.)*32./max(1.,_ServiceMetres))+_Air.y);
  p+=32.*round((_WorldSpaceCameraPos-p)/32.);
  float3 v=_WorldSpaceCameraPos-p;
  float dist=max(length(v),.001);
  float3 drift=float3(gust,-fall,1.17+.91*sin(.186*_Time.y)-_TrainSpeed)-_CoasterWind;
  float3 tangent=normalize(cross(v/dist,drift)+.00001);
  float energy=smoothstep(.58,1.6,dist)*(1.-smoothstep(11.7,15.84,dist))*_Downpour;
  energy*=smoothstep(frac(r.y*397.121)-.06,frac(r.y*397.121)+.08,.25+.74*_Downpour);
  float head=frac(r.z*182.17);
  float radius=lerp(.00155,.0036,head*head);
  float px=dist/max(_ScreenParams.y,1.);
  float size=max(.62*px,radius);
  float shutter=lerp(.0058,.0141,frac(r.x*38.211));
  p+=drift*(uv.y*.5*shutter)+tangent*uv.x*size;
  // Reject the entire drop inside the train. The terrace is outside.
  float3 baseP=p-drift*(uv.y*.5*shutter)-tangent*uv.x*size;
  // The windshield slopes down to the nose. Keep droplets outside both observation decks.
  float endZ=abs(baseP.z);
  float insideCap=1.-pow(saturate((endZ-46.)/11.8),2.);
  float crown=9.88-8.10*pow(saturate((endZ-34.)/23.6),3.1);
  if(abs(baseP.x)<7.94*sqrt(insideCap)&&baseP.y<crown)energy=0;
  float arch=5.22+.87*pow(saturate(abs(baseP.x-14.23)/5.99),4.);
  if(_AtStop>.5&&baseP.y<8.56&&abs(baseP.z+15.)>arch&&abs(baseP.z+15.)<10.45&&baseP.x>8.1&&baseP.x<20.22)energy=0;
  if(_AtStop>.5&&baseP.x>7.5&&baseP.x<25.5&&abs(baseP.z+15)<10.54&&baseP.y<4.48)energy=0;
  float spec=.097+.39*head*head+pow(head,15.)*.68;
  float spray=exp(-abs(baseP.y-4.69)*3.)*_AtStop*smoothstep(8.,12.,baseP.x);
  energy*=.84+.43*_Air.w+.66*spray;
  float lamp=exp(-.49*abs(abs(baseP.x)-8.))*smoothstep(0.,4.,baseP.y);
  float3 light=lerp(float3(.55,.72,.88),float3(1.,.94,.8),lamp);
  float edge=abs(abs(baseP.z+15.)-arch);
  float canopy=_AtStop*smoothstep(7.,8.4,baseP.x)*smoothstep(21.,19.,baseP.x)*exp(-edge*1.85);
  float halo=_AtStop*exp(-abs(length(baseP.xz-float2(19.76,-15))-3.6)*2.3)*exp(-abs(baseP.y-4.4)*.72);
  light+=float3(.29,1.,.76)*(1.8*canopy+2.*halo);
  light+=float3(.16,.58,.45)*lamp*pow(saturate(.5+.5*cos(1.256637*baseP.z)),4.);
  o.tint=light*spec*energy*(radius/size)*(1.06+_Lightning*3.1);
  o.uv=uv;o.pos=mul(UNITY_MATRIX_VP,float4(p,1));return o;
 }
 float4 fs(O i):SV_Target{
  float profile=(1.-smoothstep(.02,1.,abs(i.uv.x)))*(1.-smoothstep(.09,1.,abs(i.uv.y)));
  return float4(i.tint*profile,0.);
 }
 ENDCG
 }}
}
