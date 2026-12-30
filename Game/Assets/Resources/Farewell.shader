Shader "Meridian/Farewell"{
 SubShader{Tags{"Queue"="Geometry+12" "RenderType"="Opaque"}
 Pass{
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct Input{float4 p:POSITION;float3 n:NORMAL;float3 data:TEXCOORD0;};
 struct Out{float4 pos:SV_POSITION;float3 color:TEXCOORD0;};
 Out vert(Input i){
  Out o;
  float k=i.data.x;
  float t=saturate((_Time.y-i.data.z-.12*k)/(.67+k*.62));
  float a=k*284.41;
  float3 v=float3(cos(a),.6+frac(k*13.5),sin(a))*(.4+frac(k*4.61)*1.8);
  float3 p=i.p.xyz+v*(1-exp(-2.5*t))*.57;
  p.y+=.82*t-.76*t*t;
  o.pos=UnityObjectToClipPos(float4(p,1));
  o.color=lerp(float3(.1,1,.61),float3(.81,1,1),smoothstep(.45,.82,k))*(.93+.55*i.n.y)*(1.7+.7*sin(37*k+9*t))*(1-smoothstep(.21,.99,t));
  if(t>=.93)o.pos=float4(0,0,-2,0);
  return o;
 }
 float4 frag(Out o):SV_Target{return float4(o.color,1);}
 ENDCG
 }
 }
}
