float _Lightning, _Assembly,_Grade;
float4 _Solar,_SunLocal;
float arrivalMask(float3 p){
 return _Assembly*smoothstep(8.4,11.,p.z)*(1.-smoothstep(32.5,35.5,p.z))*(1.-smoothstep(4.04,4.32,p.y))*(1.-smoothstep(7.63,8.,abs(p.x)));
}
float3 cabinLight(float3 p,float3 n){
 float side=abs(p.x),y=p.y>4.26?p.y-4.4:p.y;
 float dz=frac(p.z/5.0+.5)*5.-2.5;
 float dx=min(abs(side-5.32),abs(side-1.03));
 float lamp=1./(1.+.5*dz*dz+.71*dx*dx);
 float ceiling=.72+.28*saturate(n.y);
 float window=smoothstep(2.,7.8,side);
 float center=exp(-abs(p.z+16.)*.29)*exp(-side*.14);
 if(p.x>8.05&&p.x<26&&abs(p.z+15)<10.55&&p.y>4.3){
  float nearSeat=abs(abs(p.z+15)-8.54);
  float source=length(float2(frac((p.x-11.8)/4.8+.5)*4.8-2.4,nearSeat));
  return float3(.008,.011,.016)+float3(.21,.252,.302)*(.77*exp(-source*1.46)+.054*saturate(n.y))+_Lightning*.14;
 }
 float3 ambient=float3(.009,.012,.016)*(.72+.28*n.y);
 float3 glow=float3(.103,.118,.133)*lamp*ceiling+float3(.017,.027,.036)*window+float3(.016,.059,.043)*center;
 if(p.y>=4.39){
   float z=p.z;
   float nearest=min(min(abs(z-42.),abs(z+7.)),min(abs(frac((z-11.)*.125+.5)-.5)*8.,abs(frac((z+37.)*.125+.5)-.5)*8.));
   float dl=length(float2(side-5.5,nearest));
   glow+=float3(.34,.322,.306)*exp(-dl*1.15);
 }
 // The acoustic stairwell and the conference lamps cast separate pools of light.
 float deckMask=1.-smoothstep(3.8,4.36,p.y);
 float row=deckMask*smoothstep(7.,10.,p.z)*(1.-smoothstep(30.,33.,p.z));
 float3 ray=float3(sign(p.x)*3.64-p.x,3.81-p.y,-dz);
 float d2=dot(ray,ray);
 float lampCos=saturate(dot(n,normalize(ray)));
 float cone=saturate(ray.y*rsqrt(max(d2,.0005)));
 glow+=row*float3(.77,.803,.83)*cone*cone*(.65+2.18*lampCos)/(1.32+d2);
 float foot=exp(-5.4*abs(side-1.05)-2.95*abs(y))*(.62+.38*cos((p.z-12.78)*4.394));
 glow+=row*float3(.29,.387,.404)*foot;
 float stair=exp(-1.7*abs(side-2.08)-.85*abs(p.y-(p.z+4.8)*.458-1.02))*(1.-smoothstep(4.8,5.4,abs(p.z)));
 glow+=float3(.069,.269,.196)*stair;
 float diffuse=.33+.67*saturate(dot(n,_SunLocal.xyz));
 float facing=.41+.59*saturate(sign(p.x)*_SunLocal.x);
 float bay=1.-smoothstep(.37,.485,abs(frac((p.z+_SunLocal.z*(7.6-side))/3.64)-.5));
 float3 skylight=float3(.51,.737,.896)*_Solar.w+float3(.87,.525,.25)*_SunLocal.w;
 glow+=skylight*(.056+window*.36+bay*.29*facing)*diffuse;
 glow+=float3(.094,.112,.125)*exp(-abs(p.z-30.5)*.65)*exp(-abs(side)*.35);
 glow+=float3(.116,.195,.268)*_Lightning*(.22+.78*window);
 float servers=exp(-abs(side-6.12)*1.52)*smoothstep(3.74,2.73,abs(p.z+16.));
 if(p.y<4.29)glow+=float3(.018,.146,.094)*servers;
 float call=arrivalMask(p);
 glow=lerp(glow,float3(.53,.015,.012)*(.3+lamp+.48*exp(-abs(p.z-30.5)*.52))+.28*glow,call);
 return (ambient+glow)*(.46+.32*smoothstep(.0,.49,y));
}
