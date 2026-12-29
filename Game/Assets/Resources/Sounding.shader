Shader "World/Survey lamp" {
 SubShader{Tags{"Queue"="Transparent-20"} ZWrite Off Cull Off Blend One One
 Pass{
 CGPROGRAM
 #pragma vertex vs
 #pragma fragment fs
 #pragma target 4.0
 #include "UnityCG.cginc"
 float _Downpour, _Altitude;
 struct Vary {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 local:TEXCOORD1;};
 Vary vs(float4 vertex:POSITION){
  Vary o;o.world=mul(unity_ObjectToWorld,vertex).xyz;
  o.pos=UnityObjectToClipPos(vertex);o.local=vertex.xyz;return o;
 }
 float4 fs(Vary i):SV_Target{
  float3 eye=mul(unity_WorldToObject,float4(_WorldSpaceCameraPos,1)).xyz;
  float3 c=float3(0,-4.,0);
  float3 v=normalize(i.local-eye);
  float3 w=c-eye;
  float dp=dot(v,w);
  float y=clamp((eye.y+dp*v.y+4.)/(v.y*v.y-1.001),0.,47.);
  float3 centre=c-float3(0,y,0);
  float d=length(cross(centre-eye,v));
  float k=1.-smoothstep(.1,.59+y*.18,d);
  float fade=(1.-smoothstep(110.,236.,distance(i.world,_WorldSpaceCameraPos)))*smoothstep(0.,25.,i.world.y+_Altitude);
  float intensity=k*k*(1.-smoothstep(2.,44.,y))*(.17+.31*_Downpour)/(.83+.13*y);
  return float4(float3(.38,.72,.86)*intensity*fade,0.);
 }
 ENDCG
 }}
}
