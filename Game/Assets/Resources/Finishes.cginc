// Split-sum approximation for overhead panels and the broad reflection of the windows.
float facet(float3 N,float3 V,float3 L,float rough,float f0){
 float3 H=normalize(V+L);
 float NoL=saturate(dot(N,L)),NoV=max(.012,dot(N,V)),NoH=saturate(dot(N,H));
 float a=rough*rough, a2=a*a;
 float d=NoH*NoH*(a2-1.)+1.;
 float k=.125*(rough+1.)*(rough+1.);
 float g=1./max(.001,(NoV*(1.-k)+k)*(NoL*(1.-k)+k));
 float f=f0+(1.-f0)*pow(1.-saturate(dot(H,L)),5.);
 return min(2.1,(a2*g*f*NoL)/max(.00001,12.56637*d*d));
}
float3 panelRadiance(float3 p,float3 n,float3 v,float rough,float metal){
 float lobe=frac((p.z+2.5)*.2)*5.-2.5;
 float side=abs(p.x);
 float lane=side<3.21?1.14:5.28;
 float3 delta=float3((p.x>0?lane:-lane)-p.x,p.y<4.27?3.8-p.y:8.17-p.y,-lobe);
 float att=rcp(.75+.31*dot(delta,delta));
 float3 L=normalize(delta);
 float3 r=reflect(-v,n);
 float strip=exp(-abs(r.x-sign(p.x)*.73)*(28.-17.*rough))*max(0.,r.y);
 float glare=facet(n,v,L,rough,metal)*att;
 float3 cold=float3(.72,.876,.987);
 float3 sky=moonTint()*.37+.064;
 float3 tint=lerp(cold,float3(.37,.918,.739),.78*exp(-abs(p.z+16.)*.16));
 float fres=pow(1.-saturate(dot(n,v)),5.);
 return (.34*glare+.052*strip*metal)*tint+sky*fres*.19+moonTint()*.21*facet(n,v,_MoonLocal.xyz,rough,metal);
}
float3 veneer(float3 pt,float3 normal,float3 v,float3 ambient){
 float2 plane=pt.xz;
 float2 p=float2(plane.x*.86,plane.y*3.6);
 float warp=.58*fbmG(p*float2(.83,.68))+.13*noiseG(p*float2(2.1,1.3));
 float phase=plane.y*137.+28.*warp+1.58*sin(p.x*3.);
 float pores=noiseG(float2(plane.x*36.,phase*4.));
 float wood=.38+.32*warp+.17*sin(phase)+.073*cos(phase*2.3)+.085*pores;
 float fade=saturate(1.-fwidth(phase)*.32);
 float3 oak=lerp(float3(.071,.03,.013),float3(.36,.217,.13),lerp(.52,wood,fade));
 return oak*(.074+ambient*3.24+moonTint()*.073)+panelRadiance(pt,normal,v,.38+.12*pores,.058);
}
// A very shallow tread of wet rubber on the exposed stone. World-space records
// are measured in metres. A single, fixed size buffer is shared by all views.
float4 _Soles[14];
float4 _Treads[14];
float residualWater(float3 p){
 float result=0.;
 [loop] for(int j=0;j<14;j++){
  float4 w=_Soles[j];
  float2 off=p.xz-w.xy;
  if(w.w<=0.||abs(p.y-w.z)>.073||dot(off,off)>.037)continue;
  float4 q=_Treads[j];
  float2 xy=float2(dot(off,float2(q.y,-q.x)),dot(off,q.xy));
  float head=length((xy-float2(.004,.049))/float2(.053,.091));
  float heel=length((xy+float2(.003,.088))/float2(.043,.057));
  float footprint=1.-smoothstep(.88,1.,min(head,heel));
  float linework=abs(frac((xy.y+.49*abs(xy.x))*61.)-.5);
  float toothed=smoothstep(.045,.18,linework);
  result=max(result,footprint*(.36+.64*toothed)*w.w);
 }
 return result;
}
