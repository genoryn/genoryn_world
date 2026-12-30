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
   float4 _FabricMotion;
   struct V{float4 pos:POSITION;float3 n:NORMAL;float3 dye:TEXCOORD0;float3 rest:TEXCOORD1;};
   struct F{float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float3 dye:TEXCOORD2;float3 rest:TEXCOORD3;};
   F vert(V v){
    F f;f.w=mul(unity_ObjectToWorld,v.pos).xyz;
    float h=v.rest.y;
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
     c*=.22;
     c+=float3(.86,.94,1.)*.096*pow(saturate(dot(refl,normalize(float3(-.41,.84,-.37)))),17.);
     float velvet=pow(1.-saturate(dot(n,v)),2.)*saturate(.54+.46*cos(3.1*n.y+1.1*n.z));
     c+=float3(.065,.071,.081)*velvet;
     float sheen=.26+.075*k;
     c+=rim*fresnel+sheen*(.72*pow(spec,35.)+.11*pow(spec,6.))+(.055+.04*k)*ceiling+mint*.12*strip;
     c+=.047*pow(saturate(dot(refl,normalize(float3(-.94,.42,-.27)))),20.);
     if(lum<.011)c*=.28;
    }else if(k==3)c=.00041;
    else if(k==4)c=.0019+mint*(.065*strip+fresnel*.015)+.032*ceiling+.073*pow(spec,43.);
    else if(k==5)c=lum*(.35+.34*light+1.45*ceiling+1.06*strip+2.6*pow(spec,22.))+mint*f.dye.z;
    else if(k==7){
     float l=smoothstep(1.613,1.49,p.y);
     c=lum*(.65*light+.28)*(.21+.69*l)+.043*pow(spec,9.);
    }
    c+=_DressingLight*(.26*c+.032*rim+.017*pow(saturate(n.y+.55),2.)+float3(.085,.097,.105)*pow(saturate(dot(n,normalize(v+float3(.74,.49,0)))),8.));
    return float4(c*occlusion,1);
   }
   ENDCG
  }
 }
}
