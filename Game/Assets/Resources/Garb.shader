Shader "Meridian/Wayfarer" {
 SubShader {
  Tags {"RenderType"="Opaque"}
  Pass {
   Cull Off
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 4.0
   #include "UnityCG.cginc"
   #include "Interior.cginc"
   float _DressingLight;
   float4 _FabricMotion, _Lap;
   struct V{float4 pos:POSITION;float3 n:NORMAL;float3 dye:TEXCOORD0;float3 rest:TEXCOORD1;float2 panel:TEXCOORD2;};
   struct F{float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float3 dye:TEXCOORD2;float3 rest:TEXCOORD3;};
   F vert(V v){
    float h=v.rest.y;
    // The host's long garment folds over the thighs below the bar. Work in
    // skinned model space so the crease stays attached during rolls and drops.
    float tuck=v.panel.x*_Lap.x*(1-smoothstep(.875,1.08,h));
    float3 fold=v.pos.xyz;
    float front=smoothstep(.10,.27,fold.z);
    float crease=.008*sin(fold.x*68.+fold.z*14.);
    float clearance=(.778+_Lap.y)/1.08+crease;
    fold.y-=front*max(0.,fold.y-clearance);
    fold.y=max(fold.y,lerp(.546,.172,smoothstep(.21,.39,fold.z))+crease);
    // Round the fold over the kneecap instead of cutting a square hem.
    float knee=smoothstep(.425,.54,fold.z)*smoothstep(.58,.725,fold.y);
    fold.y-=knee*(.039+.014*cos(fold.x*28.));
    fold.z=clamp(fold.z,-.184,.543+crease-.039*knee-.043*abs(fold.x));
    fold.x=clamp(fold.x,-.284,.284);
    fold.y-=front*.019*cos(fold.x*19.5)*smoothstep(.61,.72,fold.y);
    v.pos.xyz=lerp(v.pos.xyz,fold,tuck);
    F f;f.w=mul(unity_ObjectToWorld,v.pos).xyz;
    float loose=smoothstep(.08,.31,h)*(1-smoothstep(.37,.94,h));
    float sleeve=smoothstep(.175,.29,abs(v.rest.x))*smoothstep(.89,1.17,h)*(1-smoothstep(1.24,1.41,h));
    float tail=v.dye.y>6.5?.52*(1-smoothstep(1.405,1.585,h)):v.dye.y<2.5?loose+.42*sleeve:0;
    float ripple=saturate(1.-h+.34*v.rest.z);
    f.w.xz+=tail*(_FabricMotion.xy+_FabricMotion.zw*(ripple+v.rest.x));
    f.pos=mul(UNITY_MATRIX_VP,float4(f.w,1));f.n=UnityObjectToWorldNormal(v.n);f.dye=v.dye;f.rest=v.rest;return f;
   }
   float4 frag(F f):SV_Target{
    float3 v=normalize(_WorldSpaceCameraPos-f.w),n=normalize(f.n);
    if(dot(v,n)<0)n=-n;
    float3 p=f.rest;
    float lum=f.dye.x;int k=(int)round(f.dye.y);
    float fresnel=pow(1-saturate(dot(v,n)),3.);
    float3 refl=reflect(-v,n);
    float3 key=normalize(float3(.66,.79,-.57));
    float main=saturate(dot(n,key));
    float fill=saturate(dot(n,normalize(float3(-.86,.18,-.13))));
    float spec=saturate(dot(refl,key));
    float strip=pow(saturate(abs(refl.x)*.97+refl.y*.17),32.);
    float ceiling=pow(saturate(refl.y),16.);
    float edge=pow(saturate(dot(n,float3(-.71,.51,.48))),3.);
    float3 cabin=cabinLight(f.w,n);
    float assembly=arrivalMask(f.w);
    float3 mint=lerp(float3(.39,1,.84),float3(1,.11,.04),assembly);
    float3 light=float3(.69,.78,.91)*(.33+1.12*main+.24*fill)+mint*.91*edge+3.1*cabin;
    float occlusion=.65+.35*smoothstep(.08,.64,p.y);
    occlusion*=1.-.39*exp(-30*abs(p.y-1.434))*saturate(p.z*12.);
    occlusion*=1.-.37*exp(-48*abs(abs(p.x)-.208))*smoothstep(.7,.9,p.y)*smoothstep(1.44,1.27,p.y);
    float3 rim=mint*(.117*edge+.12*strip+.027)+float3(.86,.91,1.)*(.093*main+.08*max(0,n.y));
    float3 c=lum*light;
    if(k<=2){
     float pattern=cos(2180*p.y+1371*(p.x+p.z))*sin(1820*(p.z-p.x)+230*p.y);
     c*=1+.08*pattern*(1.-smoothstep(.00029,.0011,length(fwidth(p))));
     // Distinguish woven wool, bias-cut satin, waterproof twill and glove leather.
     float satin=k==1&&lum>.14?1.:0.;
     float shell=k==2?.79:k==1?.48:.31;
     float weave=saturate(1.-length(fwidth(p))*290.);
     float bias=sin((p.x-p.y+p.z)*1380.)*sin((p.x+p.y*.34)*1470.);
     float seams=pow(.5+.5*sin(315.*p.y+89.*p.x+25.*sin(4.*p.z)),9.);
     c*=(.34+.58*satin)*(.97+weave*(.085*bias+.042*seams));
     c+=float3(.86,.94,1.)*(.023+.051*shell)*pow(saturate(dot(refl,normalize(float3(-.41,.84,-.37)))),14.);
     float velvet=pow(1.-saturate(dot(n,v)),2.)*saturate(.54+.46*cos(3.1*n.y+1.1*n.z));
     c+=float3(.065,.071,.081)*velvet;
     float sheen=.12+.12*shell;
     float ribbon=pow(saturate(1.-abs(refl.y+.04*cos(19.*p.x)-.27)*4.),4.);
     float keyline=pow(saturate(1.-abs(abs(refl.x)-.62)*8.),5.)*saturate(refl.y+.42);
     c+=float3(.72,.84,.94)*(.015+.04*shell+.083*satin)*(keyline+.51*ribbon);
     c+=.018*pow(saturate(dot(normalize(key+v),n)),5.);
     c*=.78+.22*saturate(n.y+.4);
     c+=rim*fresnel*.66+sheen*(.72*pow(spec,32.)+.11*pow(spec,6.))+(.028+.027*k)*ceiling+mint*.064*strip;
     c+=.047*pow(saturate(dot(refl,normalize(float3(-.94,.42,-.27)))),20.);
     if(lum<.011)c*=.28;
    }else if(k==3)c=.00041;
    else if(k==4){
     // Smoked faceplate. The visor has no facial features.
     float band=abs(refl.y-.28-.07*refl.x);
     float softLine=exp(-band*29.);
     float catchLight=exp(-abs(band-.034)*181.)*smoothstep(.07,.87,abs(refl.x));
     float sideWindow=pow(saturate(1.-abs(abs(refl.x)-.73)*4.2),6.);
     c=.002+mint*(.031*strip+.05*fresnel+.039*softLine)
       +float3(.61,.79,.88)*(.044*ceiling+.084*pow(spec,56.)+.18*catchLight+.049*sideWindow);
     c*=.67+.55*smoothstep(1.49,1.72,p.y);
    }
    else if(k==5)c=lum*(.35+.34*light+1.45*ceiling+1.06*strip+2.6*pow(spec,22.))+mint*f.dye.z;
    else if(k==7){
     float l=smoothstep(1.613,1.49,p.y);
     float grain=.917+.083*sin(417.*p.x+17.*sin(26.*p.y));
     float root=smoothstep(1.608,1.493,p.y);
     c=lum*(.63*light+.26)*(.19+.63*l)*grain*(.62+.38*root)+.029*pow(spec,9.);
     c+=float3(.82,.88,1.)*.041*pow(saturate(1.-abs(refl.y-.19)*1.45),7.)*root;
    }
    // The raised letter, enamel and the two fine concentric rings share this rest-space disk.
    float coin=length(p.xy-float2(0,1.172));
    if(coin<.061 && p.z>.23 && p.z<.269){
     float pulse=.87+.13*sin(_Time.y*2.42);
     float glyph=smoothstep(.248,.252,p.z);
     float rimBand=1-smoothstep(.001,.004,abs(coin-.047));
     c+=pulse*(float3(.46,1.,.81)*(glyph*2.91+rimBand*1.61)+float3(.012,.074,.057));
    }
    c+=_DressingLight*(.26*c+.032*rim+.017*pow(saturate(n.y+.55),2.)+float3(.085,.097,.105)*pow(saturate(dot(n,normalize(v+float3(.74,.49,0)))),8.));
    return float4(c*occlusion,1);
   }
   ENDCG
  }
 }
}
