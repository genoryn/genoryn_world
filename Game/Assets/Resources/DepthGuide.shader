Shader "Meridian/DepthGuide" {
 SubShader{ Tags { "RenderType"="Opaque" } Pass { Cull Off
 CGPROGRAM
 #pragma vertex vs
 #pragma fragment ps
 #pragma target 4.0
 #include "UnityCG.cginc"
 struct g { float4 clip:SV_POSITION; float3 normal:TEXCOORD0; float3 eye:TEXCOORD1; };
 g vs(float4 p:POSITION,float3 n:NORMAL){
  g o;o.clip=UnityObjectToClipPos(p);
  o.eye=UnityObjectToViewPos(p);
  o.normal=mul((float3x3)UNITY_MATRIX_V,UnityObjectToWorldNormal(n));return o;
 }
 float4 ps(g i):SV_Target{
  float3 n=normalize(i.normal);
  n=dot(i.eye,n)>0?-n:n;
  return float4(.5+.5*n,-i.eye.z);
 }
 ENDCG
 }}
}
