Shader "Meridian/Silver" {
 Properties { _MainTex("Glass",2D)="black"{} }
 SubShader {
 Tags {"Queue"="Geometry+2" "RenderType"="Opaque"}
 Pass {
  Cull Off
  CGPROGRAM
  #pragma vertex vert
  #pragma fragment frag
  #include "UnityCG.cginc"
  sampler2D _MainTex;
  struct In { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
  struct Out { float4 position:SV_POSITION;float2 uv:TEXCOORD0; };
  Out vert(In v){Out f; f.position=UnityObjectToClipPos(v.vertex);f.uv=v.uv;return f;}
  half4 frag(Out i):SV_Target{
   float2 p=abs(i.uv-.5)*2.;
   float r=smoothstep(.7,1.,max(p.x,p.y));
   float3 facing=tex2D(_MainTex,i.uv).rgb;
   return half4(facing*float3(1.08,1.11,1.12)*(1.-r*.16)+float3(.007,.010,.012),1);
  }
  ENDCG
 }
 }
}
