// Premultiplied film. Refract only the portion behind the rain, not reflections.
sampler2D _CabinPlate;
float _PlateReady;
float4 wetLens(float2 pixel,float2 water,float falloff,float3 film,float alpha){
 float2 slope=float2(ddx(water.x),ddy(water.x));
 float lens=saturate((water.x*1.56+water.y*.31)*falloff*_Downpour);
 if(_PlateReady>.5&&lens>.008){
  float2 uv=pixel/_ScreenParams.xy;
  float2 offset=clamp(slope*2.5,-1.,1.)*float2(.0036,.0058);
  float3 scene=tex2Dlod(_CabinPlate,float4(clamp(uv+offset,.001,.999),0,0)).rgb;
  float mask=.86*lens*(1.-alpha);
  film+=scene*mask*(.89+.34*saturate(water.y));
  alpha+=mask;
 }
 return float4(film/max(.0001,alpha),saturate(alpha));
}
