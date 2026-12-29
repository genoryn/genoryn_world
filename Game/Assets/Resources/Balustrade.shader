Shader "World/Balustrade"{
 SubShader{Tags{"Queue"="Transparent"} ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha Pass{
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment fs
 #pragma target 4.0
 #include "Obsidian.cginc"
 float4 fs(interp i):SV_Target{
  float3 v=normalize(_WorldSpaceCameraPos-i.world);
  float grazing=pow(saturate(1.-abs(dot(v,i.normal))),4.);
  float foot=exp(-abs(i.world.y-4.5)*9.);
  return float4(.15,.21,.226,.036+.31*grazing+.18*foot);
 }
 ENDCG
 }}
}
