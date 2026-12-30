Shader "World/Canopy runoff" {
 SubShader {Tags{"Queue"="Transparent+12" "RenderType"="Transparent"}
 Blend One One ZWrite Off Cull Off
 Pass{
 CGPROGRAM
 #pragma vertex vs
 #pragma fragment fs
 #pragma target 4.0
 #include "Obsidian.cginc"
 struct Drop{float4 clip:SV_POSITION;float3 local:TEXCOORD0;float3 world:TEXCOORD1;};
 Drop vs(app a){
  Drop o;o.local=a.vertex.xyz;o.clip=UnityObjectToClipPos(a.vertex);
  o.world=mul(unity_ObjectToWorld,a.vertex).xyz;return o;
 }
 float4 fs(Drop i):SV_Target{
  float dist=distance(i.world,_WorldSpaceCameraPos);
  float y=i.local.y-4.4;
  float t=_Time.y;
  float side=step(-15.,i.local.z);
  float s=(i.local.x-8.24)*.66778+side*19.;
  float fall=sqrt(max(.01,4.21-y)*.204);
  float wobble=.021*sin(5.*fall-t*2.2+s)*fall+.032*sin(4.*fall+t+s*3.)*fall;
  float x=s+wobble;
  float conduit=abs(frac(x+.5)-.5);
  float w=max(.001,fwidth(x));
  float centre=1.-smoothstep(.001,.0028+w,conduit);
  float wick=exp(-conduit*38.);
  float cord=smoothstep(.19,.77,noiseG(float2(floor(s+.5),fall*8.-t*8.)));
  float xt=x*56.;
  float jitter=random2(float2(floor(xt),side));
  float filament=abs(frac(xt)-.5);
  float stream=1.-smoothstep(.02,.08+w*32.,filament);
  float pulse=smoothstep(.67,.91,frac((fall-t)*(2.+jitter*3.)+jitter*19.));
  float drops=stream*pulse*step(.67,jitter)*(.06+.65*wick);
  float glint=(.2+.8*cord)*centre*.7/(1.+w*220.)+drops*.62/(1.+w*33.);
  float haze=exp(-y*4.)*(.024+.053*wick);
  float3 radiance=lerp(float3(.31,.62,.69),float3(.77,.9,.97),saturate(y/3.8));
  float fade=smoothstep(.29,1.32,dist)*(1.-smoothstep(10.,36.,dist))*smoothstep(.12,1.43,_Downpour);
  return float4(radiance*fade*(glint+haze)*(.75+.92*_Lightning),0.);
 }
 ENDCG
 }}
}
