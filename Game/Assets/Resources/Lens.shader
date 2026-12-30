Shader "World/Lens"{
 Properties { _MainTex ("Source",2D)="black"{} _Glow ("Glow",2D)="black"{} _Wide ("Wide",2D)="black"{} }
 SubShader{Cull Off ZWrite Off ZTest Always
 CGINCLUDE
 #include "UnityCG.cginc"
 sampler2D _MainTex,_Glow,_Wide;float _Portrait,_Resolve;
 float4 _MainTex_TexelSize;
 sampler2D _Guide,_Bounce;
 float2 _Tan;
 float4 _LensData,_BeamScreen;
 float4x4 _EyeWorld,_PriorView;
 float2 aligned(float2 uv){
  #if UNITY_UV_STARTS_AT_TOP
  if(_MainTex_TexelSize.y<0)uv.y=1.-uv.y;
  #endif
  return uv;
 }
 float4 blur(float2 u,float step){
  float2 v=_MainTex_TexelSize.xy*step;
  float3 x=tex2D(_MainTex,u).rgb*4.;
  x+=tex2D(_MainTex,u+v).rgb+tex2D(_MainTex,u-v).rgb;
  x+=tex2D(_MainTex,u+float2(v.x,-v.y)).rgb+tex2D(_MainTex,u-float2(v.x,-v.y)).rgb;
  return float4(x/8.,1.);
 }
 float4 down(v2f_img i):SV_Target{return max(blur(i.uv,.89)-.34,0);}
 float4 spread(v2f_img i):SV_Target{return blur(i.uv,1.09);}
 // Integrate the soft shaft at closest approach, clipped at the scene depth.
 float _Assembly;
 float3 hallAir(float2 uv,float depth){
  float3 start=mul(_EyeWorld,float4(0,0,0,1)).xyz;
  if(start.y<.1||start.y>4.02||start.z< -3||start.z>40||abs(start.x)>7.6)return 0;
  float3 d=mul((float3x3)_EyeWorld,float3((uv*2.-1.)*_Tan,-1.));
  float inv=rcp(max(dot(d.xz,d.xz),.0001));
  float haze=0;
  [unroll]for(int side=-1;side<=1;side+=2){
   [unroll]for(int j=0;j<5;j++){
    float3 l=float3(side*3.64,3.789,10.+j*5.);
    float t=dot(l.xz-start.xz,d.xz)*inv;
    float3 p=start+t*d;
    float height=l.y-p.y;
    float w=.155+.258*max(0,height);
    float2 x=(p.xz-l.xz)/w;
    float falloff=exp2(-2.9*dot(x,x))*saturate(1.-height*.258);
    float vis=smoothstep(.0,w,depth-t)*saturate(t)*smoothstep(0.,.18,height)*saturate(p.y);
    haze+=falloff*vis;
   }
  }
  return lerp(float3(.049,.066,.082),float3(.141,.008,.004),saturate(_Assembly))*min(haze,1.15);
 }
 float4 finish(v2f_img i):SV_Target{
  float2 u=i.uv;float4 closeFrame=tex2D(_MainTex,u);float3 c=closeFrame.rgb;
  float2 uv=aligned(u);
  float mode=_LensData.w;
  if(mode>.5){
   float4 g=tex2D(_Guide,uv);
   float4 light=tex2D(_Bounce,uv);
   float depth=g.w<.05?600.:g.w;
   float2 move=0.;
   if(_LensData.z>.001){
    float4 world=mul(_EyeWorld,float4(float3((uv*2.-1.)*_Tan,-1.)*depth,1.));
    float4 last=mul(_PriorView,world);
    float2 delta=aligned(.5+.5*last.xy/max(.01,last.w))-u;
    move=delta*min(.013/max(.0001,length(delta)),_LensData.z);
   }
   float focus=smoothstep(3.4,11.,depth)*_LensData.y;
   if(focus>.01||dot(move,move)>1.e-7){
    float3 sum=c;
    [unroll]for(int k=1;k<=6;k++){
     float a=k*2.399963;
     float2 coc=focus*float2(cos(a),sin(a))*float2(.0022,.0036);
     sum+=tex2Dlod(_MainTex,float4(u+move*((k-3.5)/6.)+coc,0,0)).rgb;
    }
    c=lerp(c,sum/7.,saturate(focus+length(move)*450.));
   }
   c=c*lerp(light.a,1.,smoothstep(.23,1.1,max(c.r,c.g)))+light.rgb;
   if(mode>1.5)c+=hallAir(uv,depth);
   if(mode>1.5&&_BeamScreen.z>.001){
    float2 sun=aligned(_BeamScreen.xy);
    float2 path=sun-u;
    float energy=0.;
    [unroll]for(int b=0;b<10;b++){
     float2 at=u+path*((b+.5)*.052);
     float z=tex2Dlod(_Guide,float4(aligned(at),0,0)).a;
     energy+=(1.-b*.062)*(z<.01||z>70?1.:0.);
    }
    c+=float3(1.,.799,.542)*energy*.011*_BeamScreen.z*exp(-length(path)*5.);
   }
  }
  float3 glow=tex2D(_Glow,u).rgb;
  c+=.27*glow+.356*tex2D(_Wide,u).rgb;
  if(mode>1.5){
   float3 streak=0.;
   [unroll]for(int j=-4;j<=4;j++)streak+=tex2D(_Glow,u+float2(j*.008,0)).rgb*(5.-abs(j));
   c+=float3(.76,.951,1.)*.0031*streak;
  }
  c*=_LensData.x*(1.-.26*dot(uv-.5,uv-.5));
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
  c*=.97+.03*smoothstep(.042,.34,max(c.r,max(c.g,c.b)));
  c=(c*(2.12*c+.115))/(c*(2.08*c+.82)+.22);
  c*=lerp(float3(.88,1.036,1.09),float3(1.024,1.,.985),saturate(c.g*1.23));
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
