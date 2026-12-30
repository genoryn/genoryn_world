#include "UnityCG.cginc"
sampler2D _Dither;
#include "Interior.cginc"
float _RailBed;
float _Arrival;
float3 _Focus;
float _Roof;
float random2(float2 p){
 float3 p3=frac(float3(p.xyx)*.1031);p3+=dot(p3,p3.yzx+33.33); return frac((p3.x+p3.y)*p3.z);
}
float noiseG(float2 p){return tex2Dlod(_Dither,float4((p+.5)/256.,0,0)).r;}
float fbmG(float2 p){
 return .52*noiseG(p)+.26*noiseG(p*2.13)+.135*noiseG(p*4.31)+.06*noiseG(p*9.1)+.025*noiseG(p*18.7);
}
float3 mint(){return float3(.14,1.,.59);}
sampler3D _Stratus;
sampler2D _CloudLights;
sampler2D _StormSky,_SteelNormal,_Basalt,_Steel,_BasaltGloss,_SteelGloss,_BasaltNormal;
float4x4 _ToCity;
float _Downpour,_Altitude;
int _FogSteps;
float3 moonTint(){return float3(.021,.034,.053);}
float4 _Air; // horizontal advection x/z, crosswind, squall
float3 _FlashDir;
float3 townPoint(float3 p){return mul(_ToCity,float4(p,1.)).xyz;}
float3 townDirection(float3 d){return mul((float3x3)_ToCity,d);}
float3 cloudLight(float3 v){
 float flash=pow(saturate(dot(v,_FlashDir)),23.);
 return moonTint()*(.32+.33*pow(saturate(dot(v,_MoonWorld.xyz)),5.))+float3(.0026,.0051,.0094)+float3(.0016,.0023,.0043)*_Downpour+_Lightning*(.044+.33*flash)*float3(.45,.67,1.);
}
// Integrate to the first solid surface. The density field is continuous
// between solid pixels, sky and the second, reflected, camera.
float3 gulf(float3 light,float3 origin,float3 ray,float limit){
 float3 o=townPoint(origin),d=townDirection(ray);
 float reach=min(limit,840.);
 float toward=dot(-normalize(o.xz+.001),d.xz);
 float haze=1.-exp(-.0011*max(0.,reach-34.));
 float3 scatter=cloudLight(d);
 float3 atten=lerp(light,scatter*.38,haze*.83);
 if(min(o.y,o.y+d.y*reach)>58.||reach<.1)return atten;
 float start=0.;
 if(o.y>58.)start=(58.-o.y)/min(-.0001,d.y);
 if(d.y<-.0001)reach=min(reach,(-9.-o.y)/d.y);
 if(d.y>.0001)reach=min(reach,(58.-o.y)/d.y);
 if(start>=reach)return atten;
 float3 wind=float3(-_Air.x,0.,-_Air.y);
 float3 rgb=0.;float transmission=1.;

 float3 offset=(o+wind+float3(0.,14.,0.))/float3(384.,72.,384.);
 float3 dv=d/float3(384.,72.,384.);
 float u=start;
 // A fixed stratification tied to the slab, without a screen-space noise mask.
 [loop] for(int j=0;j<_FogSteps;j++){
  float stepL=min(reach-u,min((2.25+.087*(u-start))*40./_FogSteps,40.));
  if(stepL<.001||transmission<.006)break;
  float t=u+stepL*.5;
  float3 st=offset+dv*t;
  float2 mass=tex3Dlod(_Stratus,float4(st,0)).rg;
  float3 shape=float3(st.z*1.73,st.y,st.x*1.73)+float3(-.0021*_Air.x,.069,.28+.0013*_Air.y);
  float2 detail=tex3Dlod(_Stratus,float4(shape,0)).rg;
  float depth=.82*mass.r+.18*detail.r;
  // Erode the moonlit outer boundary while retaining a dense, continuous core.
  float openness=1.;
  if(_Grade>1.5&&depth>.002){
   float3 key=normalize(_MoonWorld.xyz+float3(0.,.42,0.));
   float3 lunarRay=key/float3(384.,72.,384.);
   float cover=tex3Dlod(_Stratus,float4(st+lunarRay*7.,0)).r;
   if(_Grade>2.5)cover+=.62*tex3Dlod(_Stratus,float4(st+lunarRay*19.,0)).r;
   openness=exp2(-2.35*cover);
   float filament=tex3Dlod(_Stratus,float4(st.z*4.2,st.y,st.x*4.2,0)).g;
   depth=max(.0001,depth*(.63+.69*filament)-.022*(1.-filament)*openness);
  }
  float optical=(.239+.049*_Downpour)*depth+.0027*smoothstep(53.,32.,o.y+d.y*t);
  float absorb=1.-exp(-stepL*optical);
  float diffuse=mass.g*.79+detail.g*.21;
  float3 pos=o+t*d;
  float beam=exp(-length(pos.xz)*.013);
  float facing=pow(saturate(.54+.44*toward),4.);
  float backLight=pow(saturate(dot(d,normalize(float3(.88,.08,-.39)))),6.);
  float gleam=.21+.79*smoothstep(.23,.93,diffuse);
  float3 source=scatter*(.12+1.17*gleam*gleam+facing*.15+backLight*.36)
    +float3(.01,.021,.026)*beam*diffuse;
  float2 lamp=tex2Dlod(_CloudLights,float4(pos.xz/1024.+.5,0,0)).rg;
  float uplight=exp(-abs(pos.y-32.)*.028);
  float lining=.13+1.28*gleam*gleam+.7*detail.g*detail.g;
  float3 shaft=float3(.137,.178,.237)*lamp.x+float3(.005,.107,.078)*lamp.y;
  float pockets=smoothstep(.21,.83,detail.g*.47+mass.g*.53);
  shaft*=.46+.86*pockets;
  source+=moonTint()*pow(saturate(dot(d,_MoonWorld.xyz)),8.)*gleam*gleam*.59;
  source+=shaft*lining*(.43+.79*uplight)*(.93+.13*_Air.w);
  source+=float3(.15,.25,.24)*pow(saturate(lamp.y),4.)*gleam;
  source*=lerp(1.,.45+.74*openness,step(1.5,_Grade));
  source+=openness*moonTint()*.092*pow(saturate(dot(d,_MoonWorld.xyz)),12.);
  // In cloud, the twin forward lamps and the side sill wash are themselves visible.
  float3 local=origin+t*ray;
  float2 lo=abs(local.xz);
  float beyond=max(0.,lo.y-49.);
  float lateral=abs(lo.x-4.46);
  float cone=rcp(1.+.016*beyond*beyond);
  float width=1.42+.17*beyond;
  float spot=exp(-dot(float2(lateral,local.y+.7),float2(lateral,local.y+.7))/(width*width));
  float lampEdge=exp(-abs(lo.x-8.1)*.18-abs(local.y-4.12)*.49-.17*max(0.,lo.y-46.));
  source+=float3(.31,.42,.55)*smoothstep(47.,54.,local.z)*cone*spot;
  source+=float3(.004,.052,.033)*lampEdge*(.52+gleam);
  float trace=exp(-abs(length(pos.xz)-249.)*.071);
  source+=float3(.003,.013,.011)*trace*mass.g;
  rgb+=source*(absorb*transmission);
  transmission*=1.-absorb;
  u+=stepL;
 }
 return rgb+atten*transmission;
}
float3 stormSky(float3 d,float mip){
 float2 uv=float2(atan2(d.z,d.x)*.159155+.5+_Air.x*.00044,asin(clamp(abs(d.y)*.95+.047,.0,.9999))*.31831+.5);
 float3 source=tex2Dlod(_StormSky,float4(uv,0,mip)).rgb;
 float v=dot(source,float3(.23,.7,.07));
 float grey=pow(saturate((v-.24)/(1.26+v)),3.61);
 float piles=fbmG(d.xz*3.5/(abs(d.y)+.29)-_Air.xy*.015);
 float nearFlash=pow(saturate(dot(d,_FlashDir)),37.);
 float corona=pow(saturate(dot(d,_FlashDir)),72.);
 float mist=exp(-abs(d.y)*5.);
 float density=lerp(.97,.65,saturate(_Downpour));
 float3 sky=(.00012+(.019+.072*piles)*grey*density)*float3(.285,.509,1.);
 float2 layer=d.xz*6.1/(abs(d.y)+.21)-_Air.xy*.023;
 float shelf=fbmG(layer+.82*piles);
 float depth=smoothstep(.3,.73,piles*.63+.37*shelf);
 float rim=pow(saturate(1.-2.4*abs(shelf-.54)),4.)*depth;
 sky+=float3(.0013,.0024,.005)*mist+float3(.0041,.0086,.0127)*(.29*depth+rim)*(.63+.37*_Downpour);
 // Wind-blown banks above the train. Sample along the world-space ray so
 // turning, descending and both reflection passes see the same formations.
 if(d.y>.008){
  float3 origin=townPoint(_WorldSpaceCameraPos);
  float2 upper=origin.xz+d.xz*(213.-origin.y)/max(.065,d.y);
  float2 slow=(upper-_Air.xy*1.55)/122.;
  float2 soft=float2(fbmG(slow+2.8),fbmG(slow.yx+70.31));
  float billow=fbmG(slow*2.57+soft*2.28);
  float2 low=origin.xz+d.xz*(152.-origin.y)/max(.065,d.y);
  float ragged=fbmG((low-_Air.xy*2.65)/32.+soft);
  float field=.37*soft.x+.48*billow+.15*ragged;
  float mask=smoothstep(.411,.63,field+.041*(_Downpour-1.));
  float edge=pow(saturate(1.-abs(field-.514)*6.2),2.);
  float glimmer=pow(saturate(dot(d,normalize(float3(-.68,.55,.39)))),6.);
  float3 light=lerp(float3(.018,.027,.048),float3(.037,.069,.075),glimmer);
  float3 bank=light*(.24+.48*billow+.96*edge+.32*ragged)+float3(.18,.31,.42)*_Lightning*(.46+ragged);
  sky=lerp(sky,bank,mask*smoothstep(.01,.168,d.y)*.89);
 }
 sky+=float3(.6,.81,1.)*_Lightning*(.013+.43*nearFlash+1.08*corona)*(.24+grey+piles*.49);
 // A masked lunar disc in the same sky as the storm. Camera motion never
 // drags the moon with the train, even in glass and polished deck reflections.
 float facing=saturate(dot(d,_MoonWorld.xyz));
 float2 axis=d.zy/max(.22,d.x);
 float veil=fbmG(d.xz*3.9/(abs(d.y)+.31)-_Air.xy*.012);
 float rangeSky=saturate((v-.21)/(1.96+v));
 sky+=float3(.014,.022,.037)*rangeSky*(.4+.6*veil);
 sky+=moonTint()*(.2+.37*shelf+grey+.36*mist)*(.51+.72*veil)*(.72+.52*rangeSky);
 if(facing>.72){
  float r=length(d-_MoonWorld.xyz);
  float2 wind=float2(_Air.x,_Air.y*.37);
  float2 cells=axis*float2(7.2,19.)-wind*.011;
  float wisps=fbmG(cells+float2(piles,veil)*.76);
  float filaments=fbmG(cells*2.9+float2(wisps,.52*wisps)-wind*.013);
  float coverage=.49*wisps+.27*filaments+.24*veil+.058*(_Downpour-1.);
  float reveal=1.-smoothstep(.389,.622,coverage);
  float halo=exp(-r*8.5)*(.072+.64*reveal)+.72*exp(-r*38.)*(.32+reveal);
  float rim=exp(-r*5.)*pow(saturate(1.-abs(coverage-.51)*7.),3.);
  float disc=1.-smoothstep(.018,.0198,r);
  float rock=fbmG((d-_MoonWorld.xyz).zy*126.);
  sky+=float3(.197,.288,.379)*(halo+.38*rim)*smoothstep(.72,.85,facing);
  sky+=float3(.81,.925,1.)*disc*(.12+2.78*reveal)*(.59+.78*rock);
 }
 // The outward sky is clear of the mining core. Trace the disc in a
 // tangent plane so sky, wet floors and windows use the same angular radius.
 float3 originBH=townPoint(float3(0.,0.,0.));
 float3 poleBH=normalize(float3(originBH.x,0.,originBH.z)+float3(.0001,0.,0.));
 float3 hole=normalize(poleBH+float3(0.,.186,0.));
 if(dot(d,hole)>.91){
  float3 across=normalize(cross(float3(0,1,0),hole));
  float2 xy=float2(dot(d,across),dot(d,cross(hole,across)))/.063;
  xy=mul(float2x2(.984,-.178,.178,.984),xy);
  float rr=length(xy);
  float field=1.-smoothstep(3.3,5.6,rr);
  float arc=length(xy*float2(1.,1.1))-.99;
  float lens=exp(-abs(arc)*28.)+.21*exp(-abs(arc)*6.);
  float discY=xy.y-.14/(.19+xy.x*xy.x);
  float discR=length(float2(xy.x,discY*6.3));
  float stripe=noiseG(float2(discR*39.-_Time.y*.84,xy.x*1.6+_Time.y*.36));
  float band=(.16+stripe*stripe)*exp(-abs(discY)*7.)*smoothstep(.67,1.13,discR);
  float beams=exp(-abs(discY)*53.)*.65;
  float glow=field*(lens*(.47+.46*veil)+band+beams+.074*exp(-abs(arc)*1.94));
  float shadow=smoothstep(-.075,.015,arc);
  sky=sky*lerp(.008,1.,shadow)+float3(1.,.68,.39)*glow*shadow*(1.26-.47*depth)*saturate(.86-.085*xy.x);
 }
 return sky;
}
float3 sky(float3 ray){
 float3 d=townDirection(ray);
 return gulf(stormSky(d,0),_WorldSpaceCameraPos,ray,880.);
}
float3 aerial(float3 color,float3 pos,float3 V,float dist){
 return gulf(color,_WorldSpaceCameraPos,-V,dist);
}
struct app {float4 vertex:POSITION;float3 normal:NORMAL;float3 data:TEXCOORD0;};
struct interp {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float3 data:TEXCOORD2;};
interp vert(app v){
 interp o;o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
 if(_RailBed>.5){
  // The near rail follows the bogie tangent beneath the rigid carriage.
  // The pressure hull extends to z = +/- 57.6. Include a full extra rail
  // segment and both shoulders, even when the far end overhangs a bend.
  float align=(1.-smoothstep(66.,104.,abs(o.world.z)))*(1.-smoothstep(21.,48.,abs(o.world.x)));
  o.world.y=lerp(o.world.y,min(o.world.y,-1.58),align);
 }
 o.normal=UnityObjectToWorldNormal(v.normal);o.data=v.data;
 if(v.data.y==6.)o.world.x+=sin(_Time.y*2.+o.world.z*2.2+o.world.x)*.016;
 o.pos=mul(UNITY_MATRIX_VP,float4(o.world,1.));return o;
}
float pool(float3 p,float3 centre,float radius){
 float3 d=(p-centre)/radius;return rcp(1.+dot(d,d)*2.);
}
