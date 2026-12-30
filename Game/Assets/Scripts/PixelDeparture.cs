using UnityEngine;
using static UnityEngine.Mathf;

// Bake once, before the rig is released. No particle colliders or per-cube objects.
public sealed class PixelDeparture:MonoBehaviour{
 static Material shared;
 static int frame,budget,alive;
 Mesh voxels;
 static readonly System.Collections.Generic.List<Vector3> points=new();
 static readonly Mesh scratch=new Mesh{name="Last posture"};
 public static void Burst(Transform body,Vector3 viewer){
  if(!body||alive>=12||(body.position-viewer).sqrMagnitude>850)return;
  if(frame!=Time.frameCount){budget=4;frame=Time.frameCount;}
  if(budget--<=0)return;
  foreach(var skin in body.GetComponentsInChildren<SkinnedMeshRenderer>()){
   if(!skin.enabled||!skin.sharedMesh)continue;
   skin.BakeMesh(scratch);scratch.GetVertices(points);
   if(points.Count==0)return;
   var rng=new System.Random(body.GetEntityId().GetHashCode());
   float Next()=>(float)rng.NextDouble();
   var mesh=new Workshop();
   int count=(viewer-body.position).sqrMagnitude<85?352:160;
   for(int i=0;i<count;i++){
    Vector3 p=skin.transform.TransformPoint(points[rng.Next(points.Count)])-body.position;
    float w=Lerp(.014f,.047f,Next());
    mesh.Box(p.x,p.y,p.z,w,w,w,Next(),0,Time.time);
   }
   if(!shared)shared=Weather.Mat("Farewell");
   var batch=mesh.Build("Departing signal",null,shared);
   batch.transform.position=body.position;
   var fx=batch.AddComponent<PixelDeparture>();
   fx.voxels=batch.GetComponent<MeshFilter>().sharedMesh;
   alive++;Destroy(batch,1.55f);return;
  }
 }
 void OnDestroy(){alive--;if(voxels)Destroy(voxels);}
}
