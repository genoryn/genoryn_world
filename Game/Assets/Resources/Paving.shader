Shader "World/Paving"{
 SubShader{Cull Off Pass{
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 4.0
 #include "Obsidian.cginc"
 sampler2D _Water;
 float4x4 _RefVP;float4 _Foot[8];
 float2 ripple(float2 p,float t){
  float2 c=floor(p);float r=random2(c);
  float2 u=frac(p)-.5+.34*float2(r-.5,random2(c+71.)-.5);
  float life=frac(r*53.+t);float d=length(u);float k=d-life*.41;
  return u/(d+.01)*cos(k*118.)*exp(-abs(k)*32.)*(1.-life)*smoothstep(.41,.28,d);
 }
 float4 frag(interp i):SV_Target{
  float3 p=i.world,V=_WorldSpaceCameraPos-p;float d=length(V);V/=d;
  float2 uv=p.xz;
  float arch=5.22+.87*pow(saturate(abs(p.x-14.23)/5.99),4.);
  float dry=smoothstep(arch-.15,arch+.26,abs(p.z+15.))*(1.-smoothstep(19.92,20.29,p.x));
  float2 surface=uv/6.72;
  float stone=tex2D(_Basalt,surface).r;
  float damp=tex2D(_BasaltGloss,surface).g;
  float2 imperfections=tex2D(_BasaltNormal,surface).rg-.5;
  float2 tile=(uv-float2(16.8,-15))/float2(1.68,1.71);
  float2 dd=abs(frac(tile+.5)-.5)/max(fwidth(tile),.00001);
  float gap=smoothstep(.06,1.02,min(dd.x,dd.y));
  float2 waves=ripple(uv*1.88,_Time.y*1.37)+ripple(uv*2.84+12.,_Time.y*1.65);
  waves+=.5*ripple(uv*4.78+1.,_Time.y*2.3);
  waves*=_Downpour*(1.-dry)*(1.-smoothstep(5.,19.,d));
  float pools=smoothstep(.27,.67,fbmG(uv*.71)+.159*_Downpour);
  float2 warp=imperfections*.012+waves*.021;
  float4 proj=mul(_RefVP,float4(p,1.));
  float2 q=proj.xy/max(.001,proj.w)*.5+.5;
  float3 reflection=tex2Dlod(_Water,float4(q+warp,0,.37+dry*1.26+.91*damp-.36*pools)).rgb;
  float f=pow(1.-saturate(V.y),3.);
  float3 col=reflection*(.184+.195*f-.12*dry+.061*pools);
  col+=float3(.004,.006,.008)*(.51+1.35*stone)+.034*length(waves);
  float lanes=abs(abs(p.z+15)-1.28);
  float ring=abs(length(p.xz-float2(19.76,-15))-3.53);
  col+=mint()*(.051*exp(-ring*6.)+.039*exp(-lanes*6.)*smoothstep(16.,14.,p.x));
  col+=float3(.082,.093,.095)*exp(-abs(p.x-25.22)*2.9);
  col+=.035*_Lightning*(1.-dry);
  float2 seat=float2((p.x-10.6)/2.4,abs(p.z+15.)-8.54);
  float under=length(float2(frac(seat.x+.5)-.5,seat.y*.61));
  if(seat.x>-.42&&seat.x<3.42)col*=.32+.68*smoothstep(.08,.3,under);
  col+=.018*dry*exp(-abs(abs(p.z+15.)-9.62)*2.);
  col+=mint()*.029*exp(-abs(abs(p.z+15.)-5.43)*3.)*dry;
  col*=.54+.46*gap;
  float ao=1;
  [unroll]for(int k=0;k<8;k++){
    float3 a=_Foot[k].xyz;
    ao*=1-.84*_Foot[k].w*exp(-dot(p.xz-a.xz,p.xz-a.xz)*8.);
  }
  return float4(col*ao,1);
 }
 ENDCG
 }}
}