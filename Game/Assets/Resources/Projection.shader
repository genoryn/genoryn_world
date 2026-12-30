Shader "Meridian/Projection"{
 Properties{_MainTex("Screen",2D)="black"{}}
 SubShader{Tags{"RenderType"="Opaque"}
 Pass{Cull Off
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 frag(v2f_img i):SV_Target{
   float2 p=i.uv-.5;
   float3 c=tex2D(_MainTex,i.uv).rgb;
   return float4(c*(.93-.41*dot(p,p))+float3(.006,.009,.01),1);
 }
 ENDCG
 }
 }
}
