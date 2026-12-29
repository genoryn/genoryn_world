float _Lightning, _Assembly;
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
 glow+=float3(.094,.112,.125)*exp(-abs(p.z-30.5)*.65)*exp(-abs(side)*.35);
 glow+=float3(.116,.195,.268)*_Lightning*(.22+.78*window);
 float servers=exp(-abs(side-6.12)*1.52)*smoothstep(3.74,2.73,abs(p.z+16.));
 if(p.y<4.29)glow+=float3(.018,.146,.094)*servers;
 float call=arrivalMask(p);
 glow=lerp(glow,float3(.53,.015,.012)*(.3+lamp+.48*exp(-abs(p.z-30.5)*.52))+.28*glow,call);
 return (ambient+glow)*(.37+.27*smoothstep(.0,.49,y));
}
