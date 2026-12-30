using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;
using static Workshop;

public sealed partial class District {
 // Tableware shares the opaque batch. The lip and recessed dark liquid leave
 // a real rim in profile, including when observed in the floor reflection.
 static void Coffee(Workshop b,Vector3 p,int hand){
  b.Disk(p,.061f,.082f,.012f,.69f,31,0,24);
  b.Disk(p+up*.012f,.082f,.079f,.003f,.45f,30,0,24);
  p+=up*.015f;
  b.Disk(p,.032f,.045f,.078f,.91f,31,0,24);
  b.Disk(p+up*.0783f,.042f,.042f,.001f,.064f,2,0,24);
  b.Ring(p+up*.08f,.043f,.004f,.005f,.79f,31,0,24);
  b.Ring(p+up*.063f,.043f,.0018f,.004f,.63f,30,0,24);
  Vector3 Loop(float a)=>p+right*(hand*(.036f+.034f*Cos(a)))+up*(.041f+.025f*Sin(a));
  for(int k=-4;k<4;k++)b.Beam(Loop(k*.39f),Loop((k+1)*.39f),.008f,.009f,.84f,31);
 }
 static void Flask(Workshop b,Vector3 p){
  b.Disk(p,.055f,.055f,.015f,.21f,2,0,24);
  b.Disk(p+up*.015f,.054f,.051f,.187f,.43f,24,0,24);
  b.Disk(p+up*.202f,.051f,.033f,.026f,.5f,30,0,24);
  b.Disk(p+up*.228f,.033f,.034f,.046f,.17f,2,0,24);
  b.Ring(p+up*.251f,.034f,.002f,.004f,.16f,15,.49f,24);
  b.Ring(p+up*.051f,.054f,.003f,.016f,.26f,30,0,24);
 }
 static void Folio(Workshop b,Vector3 p,int side){
  b.Box(p.x,p.y+.004f,p.z,.161f,.008f,.226f,.16f,28);
  b.Box(p.x,p.y+.014f,p.z,.156f,.014f,.219f,.64f,31);
  b.Box(p.x,p.y+.024f,p.z,.161f,.006f,.226f,.17f,25);
  b.Box(p.x+.055f*side,p.y+.028f,p.z,.012f,.003f,.226f,.28f,30);
  b.Box(p.x-.021f*side,p.y+.028f,p.z+.056f,.063f,.002f,.004f,.29f,30);
  b.Box(p.x-.021f*side,p.y+.028f,p.z+.043f,.034f,.002f,.003f,.31f,30);
  Vector3 nib=p+new Vector3(side*.115f,.006f,-.063f);
  Vector3 pen=new Vector3(-side*.022f,0,.131f);
  b.Beam(nib,nib+pen,.011f,.011f,.27f,24);
  b.Beam(nib+pen*.84f,nib+pen,.012f,.012f,.54f,30);
 }
 static void Blade(Workshop b,int s,int row,int rack,float y,float z){
  if((row+2*rack)%4!=0)b.Box(s*6.209f,y,z-.06f,.009f,.083f,.575f,.16f,32);
  for(int t=-1;t<=1;t+=2){
   float a=z+.411f*t;
   b.Box(s*6.214f,y,a,.04f,.107f,.043f,.22f,2);
   b.Box(s*6.185f,y,a,.015f,.111f,.021f,row%4==0?.36f:.29f,row%4==0?30:24);
  }
  b.Box(s*6.194f,y-.044f,z+.32f,.008f,.008f,.107f,.1f,33,1.19f);
 }
 static void SalonRose(Workshop b,float level,float z,float radius){
  var c=new Vector3(0,level+.008f,z);
  b.Ring(c,radius,.028f,.006f,.31f,30,0,112);
  b.Ring(c,radius*.925f,.009f,.005f,.24f,15,.43f,112);
  b.Ring(c,radius*.59f,.012f,.004f,.23f,24,0,84);
  b.Ring(c,radius*.16f,.019f,.004f,.3f,30,0,48);
  for(int k=0;k<64;k++){
   var v=new Vector3(Sin(k*PI/32),0,Cos(k*PI/32));
   var t=Cross(up,v);
   b.Beam(c+v*radius*(k%4==0?.827f:.878f),c+v*radius*.915f,.013f,.005f,.37f,k%4==0?15:30,k%4==0?.54f:0);
   if(k%8!=0)continue;
   var apex=c+v*(radius*(k%16==0?.802f:.54f));
   var hub=c+v*radius*.173f;
   b.Quad(hub,hub+t*.065f,apex,apex-t*.002f,.29f,24);
   b.Quad(hub-t*.065f,hub,apex+t*.002f,apex,.44f,30);
  }
 }
 // The rear of each chair has a low reading light and individual inlaid fluting.
 static void PanoramaInlay(Workshop b,Vector3 p,float yaw){
  Quaternion q=Quaternion.Euler(0,yaw,0);
  Vector3 At(float x,float y,float z)=>p+q*new Vector3(x,y,z);
  for(int i=-1;i<=1;i+=2){
   b.Beam(At(.331f*i,.58f,-.354f),At(.311f*i,1.205f,-.464f),.019f,.016f,.39f,30);
   b.Beam(At(.303f*i,1.204f,-.46f),At(.18f*i,1.331f,-.482f),.023f,.016f,.37f,30);
  }
  b.Beam(At(-.17f,.78f,-.477f),At(.17f,.78f,-.477f),.013f,.01f,.25f,15,.81f);
 }
}
