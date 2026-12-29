Shader "World/Vault" {
 SubShader { Tags {"Queue"="Background"} Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vs
 #pragma fragment fs
 #pragma target 4.0
 #include "Obsidian.cginc"
 struct Out{float4 pos:SV_POSITION;float3 dir:TEXCOORD0;};
 Out vs(float4 vertex:POSITION){Out o;o.pos=UnityObjectToClipPos(vertex);o.pos.z=0.0*o.pos.w;o.dir=vertex.xyz;return o;}
 float4 fs(Out i):SV_Target{return float4(sky(normalize(i.dir)),1);}
 ENDCG
 }
 }
}
