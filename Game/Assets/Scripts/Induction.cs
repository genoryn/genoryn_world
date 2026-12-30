using UnityEngine;
using static UnityEngine.Mathf;
using static AeroMesh;

public sealed partial class District {
 Material wake;
 GameObject mist;
 void BuildInduction(){
  var arch=new AeroMesh();
  // Open, staggered fins on the lift, dive and brake runs. Keep the sky unobstructed.
  foreach(var set in new[]{(1.76f,5,5.2f),(8.96f,6,9.9f),(14.3f,4,9.2f),(19.08f,5,10f),(24.83f,4,7f),(30.13f,4,6f),(34.65f,6,10f),(40.57f,5,12f),(44.2f,6,11f),(49.5f,5,10f),(56.04f,6,6f)}){
   float start=TickDistance(set.Item1);
   for(int k=0;k<set.Item2;k++){
    float time=TrackTime(start+k*set.Item3);
    var q=RunOrientation(time);var pt=RunPoint(time,out _);
    foreach(int j in new[]{-1,1}){
     Vector3 Arc(float u,float r=0,float f=0){
      float a=Lerp(-1.25f,.69f,u);
      return pt+q*new Vector3(j*(3.23f+r)*Cos(a),1.26f+(2.96f+r)*Sin(a),-.49f*u+f);
     }
     arch.Tube(Carbon,24,.161f,u=>Arc(u),14);
     arch.Tube(Alloy,24,.057f,u=>Arc(u,.06f,-.118f));
     arch.Tube(Line,24,.031f,u=>Arc(u,-.126f,-.113f));
     arch.Tube(White,9,.043f,u=>Arc(.782f+u*.207f,-.173f));
     arch.Rod(Steel,pt-q*Vector3.up*.884f,Arc(0),.178f,12);
     arch.Rod(Steel,Arc(.37f),Arc(.37f,.398f),.099f,12);
    }
   }
  }
  arch.Finish("Induction stators • open crown",platform,metal);
  // Thin sprays originate below each wheel. Animate on the GPU without
  // instantiating particle objects or changing the network simulation.
  var plume=new Workshop();var rng=new System.Random(58);
  for(int j=0;j<440;j++){
   float size=(float)rng.NextDouble();
   var r=new Vector3(size*.023f+.006f,0,0);
   var top=new Vector3(0,.01f,.05f+.13f*size);
   plume.Quad(-r-top,r-top,r+top,-r+top,size,j%2,(float)rng.NextDouble());
  }
  wake=Weather.Mat("RailMist");
  mist=plume.Build("Axle water spray",cars[0],wake);
  mist.layer=14;
  mist.GetComponent<MeshFilter>().sharedMesh.bounds=new Bounds(new(0,0,-3),new(11,6,15));
 }
 void InductionMotion(float t){
  float power=SmoothStep(0,1,InverseLerp(5,62,RideSpeed));
  mist.SetActive(power>.001f);
  wake.SetFloat("_Flow",power);
  wake.SetFloat("_Clock",t);
 }
}
