Shader "Meridian/Irradiance" {
 Properties { _MainTex ("Radiance",2D)="black"{} }
 SubShader { ZWrite Off ZTest Always Cull Off Pass{
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment passGI
 #pragma target 4.0
 #include "UnityCG.cginc"
 sampler2D _Guide,_MainTex;
 float4 _MainTex_TexelSize;
 float2 _Tan;
 float3 _Lamp;
 float _Grade;
 float3 unpackAt(float2 uv,float z){return float3((uv*2.-1.)*_Tan,-1.)*z;}
 float2 source(float2 uv){
  #if UNITY_UV_STARTS_AT_TOP
  if(_MainTex_TexelSize.y<0.)uv.y=1.-uv.y;
  #endif
  return uv;
 }
 // Screen-space diffuse transfer, ambient obscurance and contact rays.
 float4 passGI(v2f_img i):SV_Target{
  float2 uv=i.uv;
  float4 center=tex2Dlod(_Guide,float4(uv,0,0));
  if(center.w<.045||center.w>55)return float4(0,0,0,1);
  float3 p=unpackAt(uv,center.w),n=center.xyz*2.-1.;
  float occ=0.;float3 bounce=0.;
  float radius=min(1.84,.51+center.w*.072);
  float count=_Grade>2.5?16:(_Grade>1.5?11:6);
  float2 rot=float2(.379,.925);
  [loop]for(int j=0;j<count;j++){
   float fracRad=(j+.65)/count;
   float2 q=uv+rot*(fracRad*fracRad+.025)*radius/(max(.65,center.w)*_Tan*2.);
   rot=float2(dot(rot,float2(-.7374,-.6755)),dot(rot,float2(.6755,-.7374)));
   float4 other=tex2Dlod(_Guide,float4(q,0,0));
   float3 d=unpackAt(q,other.w)-p;
   float dist2=dot(d,d)+.000015;
   float3 dir=d*rsqrt(dist2);
   float distanceWeight=saturate(1.-dist2/(radius*radius));
   float angle=saturate(dot(n,dir)-.054-.002*center.w*rsqrt(dist2));
   float w=distanceWeight*angle*step(.04,other.w);
   occ+=w;
   float orient=saturate(dot(other.xyz*2.-1.,-dir));
   float3 rad=tex2Dlod(_MainTex,float4(source(saturate(q)),0,0)).rgb;
   bounce+=min(1.35,max(rad,0.))*w*(.15+.85*orient);
  }
  float shadow=0.;
  if(_Grade>=2&&dot(n,_Lamp)>.01&&center.w<29){
   float3 from=p+n*(.009+center.w*.0012);
   [unroll]for(int k=1;k<=8;k++){
    float3 ray=from+_Lamp*(k*k*.0095);
    float2 q=.5-.5*ray.xy/(_Tan*min(-.01,ray.z));
    float z=tex2Dlod(_Guide,float4(q,0,0)).w;
    float hit=-ray.z-z;
    float shadowing=smoothstep(.007+.0012*z,.026+.002*z,hit)*(1.-smoothstep(.082,.187,hit));
    shadow=max(shadow,shadowing*(1.-k*.076)*step(.1,z));
   }
  }
  float fade=1.-smoothstep(25.,55.,center.w);
  return float4(.63*bounce*fade/count,1.-fade*min(.67,1.41*occ/count+shadow*.252));
 }
 ENDCG
 }}
}
