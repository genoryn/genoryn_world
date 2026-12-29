Shader "World/Type"{
 Properties{_MainTex("Glyph",2D)="white"{}}
 SubShader {Tags{"Queue"="Transparent"} ZTest LEqual ZWrite Off Cull Back Blend SrcAlpha OneMinusSrcAlpha
 Pass{
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 float4 frag(v2f_img i):SV_Target{return float4(1.14,1.14,1.13,tex2D(_MainTex,i.uv).a);}
 ENDCG
 }
 }
}
