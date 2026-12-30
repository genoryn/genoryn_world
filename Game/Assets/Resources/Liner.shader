Shader "World/Carriage Material" {
 Properties{_MainTex("Surface",2D)="white"{} _Emit("Emission",2D)="black"{} _Grain("Grain",2D)="bump"{} _Light("Light",Float)=0 _Leather("Leather",Float)=0 _Alloy("Metal",Float)=0 _Bands("Transit",Float)=0}
 SubShader{Tags{"RenderType"="Opaque"} Cull Off
 Pass{
 CGPROGRAM
 #pragma vertex vs
 #pragma fragment fs
 #pragma multi_compile_instancing
 #pragma target 4.0
 #include "UnityCG.cginc"
 #include "Interior.cginc"
 struct I{float4 vertex:POSITION;float3 normal:NORMAL;float4 tangent:TANGENT;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct O{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 p:TEXCOORD1;float3 n:TEXCOORD2;float3 t:TEXCOORD3;float3 b:TEXCOORD4;};
 O vs(I i){UNITY_SETUP_INSTANCE_ID(i);O o;o.pos=UnityObjectToClipPos(i.vertex);o.uv=i.uv;o.p=mul(unity_ObjectToWorld,i.vertex).xyz;o.n=UnityObjectToWorldNormal(i.normal);o.t=UnityObjectToWorldDir(i.tangent.xyz);o.b=cross(o.n,o.t)*i.tangent.w;return o;}
 sampler2D _MainTex,_Grain,_Emit;float _Light,_Leather,_Alloy,_Bands;
 float4 fs(O i):SV_Target{
 float3 a=tex2D(_MainTex,i.uv).rgb;
 if(_Bands>.5){
  float across=frac(i.uv.y*13.5);
  float stripe=smoothstep(.907,.989,across);
  float f0=pow(.5+.5*sin(4.5*_Time.y-18.*i.uv.y),9);
  return float4(float3(.013,.034,.045)+float3(.08,.56,.37)*(.08+stripe*.74+f0*.41),1);
 }
 if(_Light>.9)return float4(a*.49,1);
 float3 n=normalize(i.n);float3 v=normalize(_WorldSpaceCameraPos-i.p);
 if(_Leather>.5){float3 g=UnpackNormal(tex2D(_Grain,i.uv));n=normalize(n+.145*(g.x*i.t+g.y*i.b));a=.017+a*.66;}
 if(dot(v,n)<0)n=-n;
 float3 r=reflect(-v,n);float edge=pow(1-saturate(dot(n,v)),3.);
 a=lerp(a,dot(a,float3(.21,.72,.07)).xxx,.77);
 float3 col=(a+.014)*cabinLight(i.p,n)*1.31;
 float highlight=pow(saturate(r.y),8)*.045+pow(saturate(abs(r.x)),12)*.038;
 col+=highlight*.51+.022*edge+tex2D(_Emit,i.uv).rgb*.45;
 if(_Leather>.5){
  // Broad overhead reflection across the curved upholstery with a grazing rim.
  float3 l=normalize(float3(.88*sign(i.p.x),.92,.23));
  float3 h=normalize(v+l);
  float f=pow(1.-saturate(dot(n,v)),4.);
  float sheen=pow(saturate(dot(n,h)),18.);
  float kick=pow(saturate(dot(n,normalize(float3(.37,.95,.07)))),5.);
  float seat=smoothstep(.16,.55,i.p.y-4.4*step(4.3,i.p.y));
  col+=seat*float3(.641,.831,.894)*(.051*sheen+.035*kick+.062*f);
  col+=(.014+.023*edge)*seat*float3(.59,.67,.74);
  if(i.p.x>8.2&&abs(i.p.z+15.)<10.35){
   float3 d=float3(i.p.x<14.2?11.8:16.6,5.26,-15.+sign(i.p.z+15.)*8.31)-i.p;
   float feather=saturate(dot(n,normalize(d)));
   float glint=pow(saturate(dot(r,normalize(d))),16.);
   col=col*(.59+.28*feather)+float3(1.,.839,.687)*seat*(.185*glint+.086*feather)/(1.+dot(d,d));
  }
  col+=float3(.43,.65,.8)*.042*pow(saturate(abs(r.x)*.84+r.y*.51),14.);
 }
 if(_Alloy>.5){
 float2 grid=i.uv*float2(94,110);
 float vein=pow(saturate(abs(frac(grid.x+sin(grid.y*.16))-.5)*2),14.);
 col=col*.12+float3(.053,.115,.127)*pow(saturate(r.y*.5+.5),2)+edge*float3(.009,.47,.28)+.31*pow(saturate(r.y),16)+.09*vein*float3(.05,.68,.51);
 }
 return float4(col+_Light*.71,1);
 }
 ENDCG
 }} }
