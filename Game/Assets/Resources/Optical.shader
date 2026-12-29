Shader "World/Optical" {
 SubShader { Tags {"Queue"="Transparent-12"} Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass{
 CGPROGRAM
 #pragma vertex vs
 #pragma fragment fs
 #pragma target 4.0
 #include "Obsidian.cginc"
 struct Feed{float4 pos:POSITION;float3 tangent:NORMAL;float4 info:TEXCOORD0;};
 struct F{float4 pos:SV_POSITION;float3 world:TEXCOORD0;float4 info:TEXCOORD1;float opacity:TEXCOORD2;};
 F vs(Feed v){
  F o;
  float3 p=mul(unity_ObjectToWorld,v.pos).xyz;
  float3 ray=_WorldSpaceCameraPos-p;
  float3 axis=normalize(cross(ray,UnityObjectToWorldDir(v.tangent))+.00001);
  float r=abs(v.info.y);
  float extent=max(r,1.18*length(ray)/(_ScreenParams.y*UNITY_MATRIX_P._m11));
  o.opacity=saturate(r/extent);
  o.world=p+axis*extent*sign(v.info.y);
  o.pos=mul(UNITY_MATRIX_VP,float4(o.world,1));
  o.info=v.info;o.info.y=sign(v.info.y);
  return o;
 }
 float4 fs(F i):SV_Target{
  float3 delta=_WorldSpaceCameraPos-i.world;
  float d=length(delta);
  float stripe=abs(i.info.y);
  float seed=i.info.z;
  float dist=i.info.x*i.info.w;
  float tick=frac((dist-_Time.y*(7.+fmod(seed,5.)))/72.+seed*.271);
  float pulse=pow(saturate(1.-abs(tick-.5)*10.),3.);
  float collar=smoothstep(.92,.985,cos(dist*.48));
  float fine=step(.2,frac(seed));
  float3 light=lerp(float3(.019,.029,.039),float3(.083,.68,.46),.75*saturate(1.-stripe*1.35));
  light+=float3(.36,.75,.66)*collar*.36+float3(.36,1.,.81)*pulse*1.74;
  light*=1.-fine*.51;
  light=aerial(light,i.world,delta/max(.01,d),d);
  return float4(light,i.opacity*(1.-smoothstep(.75,1.,stripe))*(1.-smoothstep(370.,620.,d)));
 }
 ENDCG
 }}
}
