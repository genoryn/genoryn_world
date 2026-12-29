Shader "World/Lens"{
 Properties { _MainTex ("Source",2D)="black"{} _Glow ("Glow",2D)="black"{} _Wide ("Wide",2D)="black"{} }
 SubShader{Cull Off ZWrite Off ZTest Always
 CGINCLUDE
 #include "UnityCG.cginc"
 sampler2D _MainTex,_Glow,_Wide;float _Portrait,_Resolve;
 float4 _MainTex_TexelSize;
 float4 blur(float2 u,float step){
  float2 v=_MainTex_TexelSize.xy*step;
  float3 x=tex2D(_MainTex,u).rgb*4.;
  x+=tex2D(_MainTex,u+v).rgb+tex2D(_MainTex,u-v).rgb;
  x+=tex2D(_MainTex,u+float2(v.x,-v.y)).rgb+tex2D(_MainTex,u-float2(v.x,-v.y)).rgb;
  return float4(x/8.,1.);
 }
 float4 down(v2f_img i):SV_Target{return max(blur(i.uv,.89)-.34,0);}
 float4 spread(v2f_img i):SV_Target{return blur(i.uv,1.09);}
 float4 finish(v2f_img i):SV_Target{
  float2 u=i.uv;float4 closeFrame=tex2D(_MainTex,u);float3 c=closeFrame.rgb;
  float3 glow=tex2D(_Glow,u).rgb;
  c+=.228*glow+.238*tex2D(_Wide,u).rgb;
  if(_Resolve>.001){
    float2 grid=floor(u*float2(154.,90.));
    float noise=frac(sin(dot(grid,float2(12.53,78.233)))*43758.5);
    float phase=saturate(_Resolve*1.58-.22-(1.-u.y)*.29+noise*.41);
    float2 uv=(grid+.5)/float2(154.,90.);
    uv+=float2(noise-.5,.32-frac(noise*22.))*phase*.25;
    float3 color=tex2D(_MainTex,uv).rgb;
    float bead=pow(frac(noise+floor(_Time.y*11.)*.082),17.);
    c=lerp(c,.12*color+float3(.064,.74,.59)*bead,phase);
    c+=float3(.03,.23,.18)*phase*saturate(.6-abs(phase-.5));
  }
  c=max(c,0.);
  c*=.84+.16*smoothstep(.042,.34,max(c.r,max(c.g,c.b)));
  c=(c*(2.12*c+.115))/(c*(2.08*c+.82)+.22);
  return float4(c,1.);
 }
 ENDCG
 Pass{
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment down
 ENDCG
 }
 Pass{
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment spread
 ENDCG
 }
 Pass{
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment finish
 #pragma target 4.0
 ENDCG
 }
 }
}
