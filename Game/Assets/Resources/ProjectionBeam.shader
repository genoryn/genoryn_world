Shader "Meridian/ProjectionBeam"{
 SubShader{Tags{"Queue"="Transparent"}
 Pass{Cull Off ZWrite Off Blend One One
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 struct Data{float4 pos:SV_POSITION;float3 q:TEXCOORD0;};
 Data vert(float4 p:POSITION){Data i;i.pos=UnityObjectToClipPos(p);i.q=p.xyz;return i;}
 float4 frag(Data i):SV_Target{
 float t=saturate((i.q.z-33.13)*.18);
 float dust=frac(sin(dot(floor(i.q.xy*38+_Time.y*float2(.4,1.1)),float2(25.78,7.23)))*189.9);
 return float4(float3(.56,.87,1)*(.001+.036*pow(1-t,4)+.002*dust),0);
 }
 ENDCG
 }
 }
}
