using UnityEngine;
using static UnityEngine.Mathf;
using static UnityEngine.Vector3;

public sealed partial class District {
 static readonly int micState=Shader.PropertyToID("_LecternState");
 public static void MicLight(bool seated,bool transmitting){
  Shader.SetGlobalFloat(micState,!seated?0:transmitting?2:1);
 }
 // Seat 101 faces -Z. Keep the boom on the viewer's right, inside the dais.
 static void FitMicrophone(Workshop b,Vector3 origin){
  var foot=origin+new Vector3(-.686f,.146f,-.493f);
  b.Disk(foot,.174f,.155f,.039f,.29f,2);
  b.Disk(foot+up*.039f,.155f,.083f,.037f,.33f,24);
  b.Ring(foot+up*.042f,.153f,.004f,.009f,.21f,35);
  b.Disk(foot+up*.076f,.031f,.025f,.885f,.31f,4,0,20);
  b.Disk(foot+up*.947f,.039f,.039f,.067f,.29f,30,0,24);
  b.Disk(foot+up*1.01f,.019f,.019f,.135f,.41f,24,0,20);
  var start=foot+up*1.14f;
  var end=origin+new Vector3(-.262f,1.53f,-.491f);
  var dir=new Vector3(.82f,.32f,.57f).normalized;
  Vector3 Curve(float t){
   float u=1-t;
   return start*(u*u*u)+(start+up*.32f)*(3*u*u*t)+(end-dir*.21f)*(3*u*t*t)+end*(t*t*t);
  }
  // Closed tubes with rings normal to the gooseneck, rather than upright disks.
  void Tube(Vector3 a,Vector3 z,float ra,float rz,int material,float l){
   Vector3 w=(z-a).normalized;
   var h=Cross(w,forward).normalized;var v=Cross(w,h);
   Vector3 Unit(int n)=>h*Cos(n*PI/10)+v*Sin(n*PI/10);
   for(int j=0;j<20;j++){
    var m=Unit(j);var n=Unit(j+1);
    b.Quad(a+m*ra,a+n*ra,z+n*rz,z+m*rz,l,material);
   }
  }
  for(int j=0;j<26;j++)Tube(Curve(j/26f),Curve((j+1)/26f),.014f,.014f,j%4==0?24:2,.19f);
  void Collar(float a,float z,float ra,float rz,int mat,float l=.32f)=>Tube(end+a*dir,end+z*dir,ra,rz,mat,l);
  Collar(-.018f,.038f,.019f,.031f,24);
  Collar(.038f,.047f,.032f,.032f,35);
  Collar(.047f,.122f,.033f,.038f,2);
  Collar(.122f,.126f,.039f,.039f,30);
  Collar(.126f,.147f,.039f,.044f,36);
  Collar(.147f,.199f,.044f,.044f,36);
  Collar(.199f,.214f,.044f,.035f,36);
  Collar(.214f,.221f,.035f,0,36);
  Collar(.174f,.178f,.045f,.045f,24);
 }
}
