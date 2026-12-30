Shader "Meridian/PassengerDistance" {
 SubShader { Tags {"RenderType"="Opaque"} Pass { Cull Off
 CGPROGRAM
 #pragma vertex vs
 #pragma fragment ps
 #pragma target 4.0
 #include "UnityCG.cginc"
 #include "Interior.cginc"
 struct V {float4 pos:POSITION;float3 n:NORMAL;float3 dye:TEXCOORD0;};
 struct F {float4 pos:SV_POSITION;float3 n:TEXCOORD0;float3 w:TEXCOORD1;float3 dye:TEXCOORD2;};
 F vs(V v){
  F o;o.pos=UnityObjectToClipPos(v.pos);o.n=UnityObjectToWorldNormal(v.n);
  o.w=mul(unity_ObjectToWorld,v.pos).xyz;o.dye=v.dye;return o;
 }
 half4 ps(F i):SV_Target{
  half3 n=normalize(i.n),v=normalize(_WorldSpaceCameraPos-i.w);
  if(dot(v,n)<0)n=-n;
  half3 r=reflect(-v,n);
  half fres=pow(1.-saturate(dot(n,v)),3.);
  half3 mint=lerp(half3(.39,1,.84),half3(1,.11,.04),arrivalMask(i.w));
  half key=saturate(dot(r,half3(.66,.79,-.57)));
  half overhead=pow(saturate(r.y),16.);
  half strip=pow(saturate(abs(r.x)*.97+r.y*.17),32.);
  half3 edge=.046*mint+.062;
  half3 light=i.dye.x*(.069+.147*saturate(n.y));
  half3 colour=light+fres*edge+(.143*pow(key,25.)+.032*pow(key,6.)+.049*overhead)+mint*.074*strip;
  if(i.dye.y>2.5)colour=i.dye.y>4.5?mint*i.dye.z+i.dye.x*(.5+2.*overhead):.001+fres*.013;
  return half4(colour,1);
 }
 ENDCG
 }}
}
