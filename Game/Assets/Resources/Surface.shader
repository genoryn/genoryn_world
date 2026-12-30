Shader "World/Obsidian" {
 Properties{_RailBed("Viaduct",Float)=0}
SubShader { Tags {"RenderType"="Opaque"} Cull Off Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 4.0
 #include "Obsidian.cginc"
 #include "Finishes.cginc"
 float _LecternState;
 sampler2D _Water;
 float4x4 _RefVP; float _MirrorY;
 float4 frag(interp i):SV_Target{
  float3 p=i.world;float3 V=_WorldSpaceCameraPos-p;float dist=max(length(V),.001);V/=dist;
  // Also protect against long triangles on banked support columns.
  if(_RailBed>.5 && abs(p.z)<60. && abs(p.x)<9. && p.y>-.96) discard;
  float3 n=normalize(i.normal);if(dot(n,V)<0)n=-n;
  float3 r=reflect(-V,n);
  float lv=i.data.x,mat=round(i.data.y),e=i.data.z;
  float3 L=normalize(float3(-.42,.64,.49));float3 H=normalize(L+V);
  float edge=pow(1.-saturate(dot(n,V)),4.);
  float soft=.037+.072*saturate(n.y)+.18*saturate(dot(n,L))+.03*saturate(dot(n,-L));
  float rim=pow(saturate(dot(n,H)),48.);
  float strip=pow(saturate(1.-abs(abs(r.x)-.6)*6.),4.)*smoothstep(0.,.7,r.y);
  float3 silver=float3(.94,.973,1.);
  float3 sheen=silver*(.071*edge+.024*rim+.094*strip+.023*pow(saturate(r.y),9.));
  float3 col=lv*soft+sheen;
  if(mat==2 || mat==5)col=lv*.049+sheen*.84+.021*pow(saturate(1.-abs(r.y+.2)*8.),3.);
  if(mat==4)col=lv*(.024+soft*.55+rim*.64)+sheen*1.21;
  if(mat==4||mat==20){
   float2 uv=abs(n.y)>.69?p.xz:(abs(n.z)>.64?p.xy:p.zy);
   float3 metal=tex2D(_Steel,uv*.33).rgb;
   float2 relief=tex2D(_SteelNormal,uv*.33).rg-.5;
   float gloss=1.-tex2D(_SteelGloss,uv*.33).r;
   sheen*=.76+.46*gloss+.21*dot(metal,float3(.23,.68,.09));
   float sail=saturate(1.-abs(abs(r.x+.06*relief.r)-.72)*11.);
   sheen+=silver*(.082*pow(sail,3.)+.023*edge);
  }
  if(mat==7)col=.0006;
  if(mat==11||mat==12)col=lv*(.07+soft)+.043*edge;
  if(mat==14)col=.13+soft+.32*rim+.64*edge;
  if(abs(p.x)<8.1&&(abs(p.z)<46.5||mat==21||mat==22||mat==23)&&p.y>-.55&&p.y<9.5){
   float3 indirect=cabinLight(p,n);
   if(mat!=7)col=col*.097+lv*indirect;
   if(mat==4)col=.61*col+sheen*.21;
   if(mat==2)col=col*.105+float3(.004,.005,.006)+sheen*.19;
   if(mat==1)col*=.53;
   if(mat==23)col=.135*indirect+sheen*.15;
   if(mat==22)col=.098*indirect+sheen*.31;
   if(mat==20)col=.125*indirect+sheen*.12;
   if(mat==21){
    float2 uv=p.xz/float2(2.22,3.2);
    float2 grid=abs(frac(uv+.5)-.5)/max(fwidth(uv),.00001);
    float seam=1.-smoothstep(0.,1.,min(grid.x,grid.y));
    float2 ground=p.xz*.264;
    float stone=tex2D(_Basalt,ground).r;
    float polish=1.-tex2D(_BasaltGloss,ground).r;
    float2 slope=tex2D(_BasaltNormal,ground).rg-.5;
    float trace=dist<6.&&p.y>4.?residualWater(p):0.;
    col=(.032+.038*stone)*indirect+.0015;
    col+=.007*exp(-abs(abs(p.x)-6.8)*5.);
    col+=float3(.002,.019,.012)*exp(-abs(abs(p.x)-1.11)*9.)*smoothstep(4.99,5.28,abs(p.z))*(p.y>2.?1.:smoothstep(4.1,6.,abs(p.z+41.7)));
    if(abs(p.y-_MirrorY)<.012&&n.y>.8){
     float4 proj=mul(_RefVP,float4(p,1.));
     float2 q=proj.xy/max(.001,proj.w)*.5+.5;
     q+=slope*.0046*(1.-trace);
     float3 mirror=tex2Dlod(_Water,float4(q,0,1.64-.58*polish+saturate(dist*.048)-.53*trace)).rgb;
     col+=panelRadiance(p,normalize(n+float3(slope.x,0,slope.y)*.16),V,.424-.15*polish,.043)*.38;
     col+=trace*(.072*mirror+.005);
     col+=float3(.012,.015,.018)*stone*.86;
     col+=mirror*(.047+.016*polish+.082*edge);
    }
    col*=1.-seam*.53;
    float2 seat=float2((abs(p.x)-1.35)/1.12,(p.z-13.)/1.43);
    if(p.y<1&&all(seat>-.5)&&seat.x<4.5&&seat.y<9.5)col*=.21+.79*smoothstep(.22,.57,length(frac(seat+.5)-.5));
   }
  }else col=col*.38+lv*_Lightning*float3(.51,.65,.82)*(.47+.6*saturate(n.y));
  if(mat==24||mat==25){
   float gloss=pow(saturate(dot(r,normalize(float3(-.54,.71,.18)))),18.);
   float longLight=pow(saturate(1.-abs(r.y-.31)*2.3),7.);
   float3 satin=float3(.78,.86,.93)*(.09+.21*max(n.y,0.)+.16*abs(n.z)+.08*abs(n.x)+_Lightning*.49);
   col=lv*satin+sheen*(mat==24?.77:.32)+float3(.61,.93,.86)*(.098*longLight+.09*gloss+.058*edge);
  }
  if(mat==27||mat==28){
   float softbox=.157+.158*dot(n,normalize(float3(-.51,.75,.46)))+.066*abs(n.x);
   float under=smoothstep(.16,.65,p.y-4.4*step(4.,p.y));
   float3 bounce=float3(.70,.84,.91)*softbox+float3(.042,.11,.089)*saturate(n.z);
   float key=pow(saturate(dot(n,normalize(V+normalize(float3(.58,.73,-.51))))),21.);
   float3 base=mat==27?lv*(bounce+.013)+sheen*1.31+key*.23:lv*(.22*bounce+.015)+.23*sheen+.063*key;
   float slit=pow(saturate(1.-abs(abs(r.x)-.782)*8.),3.);
   base+=float3(.52,.77,.83)*slit*(mat==27?.072:.012);
   col=base*(.21+.79*under)+float3(.052,.12,.108)*edge+_Lightning*.22*lv;
  }
  // Use object-space projections for the upholstery rails and panelling.
  if(dist<29.&&e<.001&&(mat==4||mat==20||mat==24||mat==25||mat==27||mat==28)){
   float3 an=abs(n);
   float2 st=an.y>.67?p.xz:an.x>an.z?p.zy:p.xy;
   float2 axis=st*.384;
   float roughness=tex2D(_SteelGloss,axis).r;
   float weather=tex2D(_Steel,axis).r;
   float2 fine=tex2D(_SteelNormal,axis).rg-.5;
   float3 tangent=an.x>an.z&&an.y<.67?float3(0,0,1):float3(1,0,0);
   float3 micro=normalize(n+.165*(fine.x*tangent+fine.y*cross(n,tangent)));
   float brushing=noiseG(st*float2(38.,1370.));
   float scratch=pow(abs(brushing*2.-1.),5.)*(1.-smoothstep(.15,2.4,dist));
   float rough=clamp(.248+.24*roughness+.16*scratch-.06*weather,.223,.69);
   float metal=mat==28?.082:mat==24?.43:.596;
   float3 worn=panelRadiance(p,micro,V,rough,metal);
   float weight=1.-smoothstep(14.,29.,dist);
   col*=1.+weight*(.107*(weather-.21)-.042*scratch);
   col+=weight*worn;
  }
  if(mat==29)col=veneer(p,n,V,cabinLight(p,n));
  // Brushed titanium with champagne edge, fired porcelain and perforated steel.
  if(mat==30){
   float2 q=float2(p.x+p.z,p.y+.07*p.x);
   float grain=noiseG(q*float2(34.,710.));
   float3 plating=float3(.856,.663,.454);
   col=plating*(lv*(.15+.86*soft)+sheen*2.62+.07*edge+.41*rim+panelRadiance(p,n,V,.28+.1*grain,.73));
  }
  if(mat==31){
   float glaze=pow(saturate(dot(n,normalize(V+normalize(float3(.12,.95,-.28))))),56.);
   col=lv*float3(.976,.956,.921)*(.21+.84*soft+.075*n.y)+.37*glaze+1.44*sheen+panelRadiance(p,n,V,.19,.051);
  }
  if(mat==32){
   float2 tile=p.zy*float2(77.,65.);
   tile.x+=step(.5,frac(tile.y*.5))*.5;
   float pitch=max(fwidth(tile.x),fwidth(tile.y));
   float holes=1.-smoothstep(.28,.42,length(frac(tile)-.5));
   float grille=lerp(holes,.41,smoothstep(.3,1.,pitch));
   col=(.024+lv*soft*.53+sheen*.64)*(1.-.92*grille);
  }
  if(mat==33){
   float bank=floor(p.y*6.01);
   float phase=random2(float2(floor(p.z*7.),bank));
   e*=.13+.87*smoothstep(.29,.85,sin(phase*73.+_Time.y*(2.+phase*6.))*.5+.5);
   col+=e*lerp(float3(.094,.86,.67),float3(.99,.66,.37),step(.932,phase));
   e=0.;
  }
  if(mat==34){
   float lens=.72+.34*pow(saturate(dot(n,V)),.51);
   col=float3(1.,.845,.663)*lens*e*(.87+.13*sin(p.y*276.));
   e=0.;
  }
  if(p.x>10.8&&p.x<17.6&&p.y>4.9&&p.y<5.75&&abs(abs(p.z+15.)-8.31)<.78){
   float3 eyelet=float3(p.x<14.2?11.8:16.6,5.26,-15.+sign(p.z+15.)*8.31);
   float3 delta=eyelet-p;
   float3 dir=normalize(delta+.00001);
   float glare=pow(saturate(dot(r,dir)),29.);
   float sharp=pow(saturate(dot(n,normalize(V+dir))),47.);
   float power=1./(1.+17.*dot(delta,delta));
   float diffuse=saturate(dot(n,dir));
   float3 tint=float3(1.,.83,.64);
   if(mat!=34&&e<.001){
    col*=.48+.39*diffuse;
    col+=tint*power*(.82*glare+.27*sharp+lv*.84*diffuse);
    if(mat==2&&n.y>.97&&p.y<5.058){
     float2 desk=delta.xz*float2(1.,sign(p.z+15.));
     float nearCup=min(length(desk-float2(.236,.16)),length(desk-float2(-.248,.107)));
     float shade=smoothstep(.05,.108,min(nearCup,length(desk+float2(.135,.22))));
     col*=.09+.91*shade;
    }
   }
  }
  // A separate fine wire weave for the PA capsule, filtered at distance.
  if(mat==36){
   float3 axis=normalize(float3(.82,.32,.57));
   float3 side=normalize(cross(float3(0,1,0),axis));
   float3 q=p-float3(-.262,1.53,30.009);
   float2 crossSection=float2(dot(q,side),dot(q,cross(axis,side)));
   float2 net=float2(atan2(crossSection.y,crossSection.x+.000001)*11.46,dot(q,axis)*283.);
   float fade=1.-smoothstep(.21,.87,max(fwidth(net.x),fwidth(net.y)));
   float2 thread=cos(6.283185*(net.xy+net.yx*float2(.44,-.47)));
   float wire=saturate(.49+.48*max(thread.x,thread.y)*fade);
   col=(.011+wire*wire*.083+sheen*(.49+.73*wire))*(.49+.51*saturate(n.y));
  }
  if(mat==35){
   col=_LecternState>1.5?float3(.21,2.71,1.39):_LecternState>.5?float3(.37,.42,.45):float3(.018,.021,.023);
  }
  float signal=arrivalMask(p);
  if(mat==26)col=float3(1.,.021,.006)*e;
  else col+=lerp(mat==9?mint()*1.57:mat==15?float3(.79,.876,1.)*.48:silver*.86,float3(2.4,.023,.012),signal)*e;
  col+=float3(.08,.001,.0003)*signal*edge;
  if((abs(p.x)>8.3||abs(p.z)>46.||p.y<-.6||p.y>9.7)&&dist>9.)
   col=aerial(col,p,V,dist);
  return float4(max(col,0.),saturate(dist/15.));
 }
 ENDCG
 }}
}
