Shader "Meridian/RailMist" {
 SubShader {Tags{"Queue"="Transparent+6"} ZWrite Off Cull Off Blend One One
 Pass {
 CGPROGRAM
 #pragma target 4.0
 #pragma vertex vs
 #pragma fragment fs
 #include "UnityCG.cginc"
 float _Flow,_Clock;
 struct V{float4 pos:SV_POSITION;float3 color:TEXCOORD0;float2 edge:TEXCOORD1;};
 V vs(float4 vertex:POSITION,float3 data:TEXCOORD0){
  V o;
  float a=data.x,b=data.z,side=data.y*2.-1.;
  float t=frac(_Clock*(2.77+1.21*a+1.4*_Flow)+b);
  float3 p=float3(side*(1.02+t*(1.26+1.79*a)),-.216+(.42+2.74*b)*t-1.65*t*t,.53-(4.92+2.18*a)*t);
  float3 pos=p+float3(vertex.x,vertex.y,vertex.z*(.2+_Flow));
  o.pos=UnityObjectToClipPos(float4(pos,1));
  float amount=saturate(1.-t)*_Flow*(.041+.23*pow(b,7.));
  o.color=lerp(float3(.29,.63,.83),float3(.22,1.,.67),a)*amount;
  o.edge=sign(vertex.xy);
  return o;
 }
 float4 fs(V i):SV_Target{return float4(i.color*saturate(1.-dot(i.edge,i.edge)),1);}
 ENDCG
 }
 }
}
