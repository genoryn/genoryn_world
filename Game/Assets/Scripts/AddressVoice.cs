using System;
using static UnityEngine.Mathf;

// One per incoming talker. The room has already normalized speech at 16 kHz.
// Only its authenticated public-address feed gets the capsule and hall response.
public sealed class AddressVoice {
 float dc,low;
 float[] taps;
 int cursor;
 public void Clear(){
  dc=low=0;cursor=0;
  if(taps!=null)Array.Clear(taps,0,taps.Length);
 }
 public void Decode(byte[] pcm,float[] dst,bool address,float level){
  if(address&&taps==null)taps=new float[1024];
  for(int i=0;i<dst.Length;i++){
   float x=(short)(pcm[2*i]|pcm[2*i+1]<<8)/32768f;
   if(address){
    // Filter rumble and give consonants presence. Two low-level early
    // reflections, no delayed feedback or persistent room-wide reverb.
    dc+=.031f*(x-dc);
    float dry=x-dc;
    low+=.46f*(dry-low);
    float focus=dry+.23f*(dry-low);
    float hall=.077f*taps[(cursor-283)&1023]+.045f*taps[(cursor-619)&1023];
    taps[cursor]=focus;cursor=(cursor+1)&1023;
    x=(focus+hall)*2.32f;
   }else x*=1.14f;
   x*=level;
   float over=Abs(x)-.67f;
   dst[i]=over>0?Sign(x)*(.67f+.25f*over/(over+.25f)):x;
  }
 }
}
