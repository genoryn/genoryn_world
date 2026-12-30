using UnityEngine;
using static Workshop;
using static UnityEngine.Mathf;
public sealed partial class District{
 static readonly float[] boothWalls={-40.5f,-33,-25,-19,-10,7,15,23,31};
 void Lounges(Transform root){
  var w=new Workshop();
  foreach(float z in boothWalls){
   foreach(int s in new[]{-1,1}){
    w.Box(s*5.86f,4.65f,z,3.12f,.48f,.24f,.28f,20);
    w.Box(s*5.86f,4.917f,z,3.13f,.057f,.28f,.14f,4);
    w.Box(s*5.86f,4.88f,z,3.1f,.025f,.29f,.23f,15,.61f);
    for(int i=0;i<20;i++){
     float x=s*(4.36f+i*.153f);
     float ht=1.54f+1.24f*Cos(i*.153f);
     w.Box(x,4.94f+ht/2,z,.072f,ht,.136f,.39f,20);
     w.Box(x,4.948f+ht,z,.089f,.016f,.16f,.32f,4);
     if(i%4==0)w.Box(x,4.98f+ht/2,z,.011f,ht-.09f,.141f,.27f,15,.49f);
    }
    w.Box(s*4.32f,6.37f,z,.145f,3.92f,.27f,.25f,4);
    w.Box(s*4.23f,6.32f,z,.02f,2.28f,.034f,.25f,15,.88f);
   }
  }
  for(int i=4;i<windows.Length-1;i++){
   if(i==5||i==8||i==10)continue; // Custom suite lighting
   float z=windows[i]+1.08f;
   foreach(int s in new[]{-1,1}){
    var p=new Vector3(s*5.53f,4.415f,z);
    w.Disk(p,1.56f,1.56f,.018f,.22f,22,0,64);
    w.Ring(p+up*.02f,1.481f,.019f,.012f,.15f,4,.064f);
    Vector3 light=p+up*2.59f;
    w.Disk(light,.38f,.201f,.41f,.15f,4);
    w.Disk(light-up*.015f,.363f,.363f,.017f,.21f,15,1.36f);
    w.Ring(light+up*.033f,.372f,.018f,.022f,.14f,15,.82f,40);
    w.Disk(light+up*.41f,.016f,.016f,1.01f,.24f,4,0,8);
   }
  }
  // Brass proscenium framing the host. Keep sight lines through both aisles.
  for(int i=0;i<=60;i++){
   float a=PI*i/60;
   var p=new Vector3(2.17f*Cos(a),.026f,30.64f+1.985f*Sin(a));
   float h=.41f+2.34f*Pow(Abs(Cos(a)),.67f);
   w.Box(p.x,h*.5f,p.z,.053f,h,.053f,.34f,4);
   w.Box(p.x,h+.02f,p.z,.054f,.048f,.057f,.27f,i%3==0?9:15,.94f);
  }
  for(int k=0;k<3;k++)w.Ring(new(0,3.714f-k*.102f,30.51f),2.31f-.12f*k,.051f,.041f,.19f,k==1?9:15,.69f);
  for(int s=-1;s<=1;s+=2){
   for(int j=0;j<10;j++){
    var p=new Vector3(s*.817f,.02f,13+1.43f*j);
    w.Box(p.x,p.y,p.z,.11f,.036f,.59f,.13f,4);
    w.Box(p.x,p.y+.022f,p.z,.03f,.011f,.35f,.14f,15,.62f);
   }
  }
  w.Build("Reading rooms and speaker gallery",root);
 }
 readonly System.Collections.Generic.List<TextMesh> signs=new();
 void TrainBody(Transform root){
  var w=new Workshop();
  for(int side=-1;side<=1;side+=2){
   float x=side*7.85f;
   foreach(float h in new[]{-.18f,4.19f}){
    w.Box(x,h,0,.46f,.82f,91.95f,.26f,4);
    w.Box(x+side*.241f,h,0,.018f,.16f,91.5f,.14f,1);
    w.Box(x+side*.256f,h,0,.013f,.052f,91.21f,.25f,9,.94f);
    w.Box(x+side*.23f,h-.322f,0,.081f,.05f,91.71f,.22f,8,.45f);
   }
   w.Box(x,8.69f,0,.46f,.82f,65,.26f,4);
   w.Box(x+side*.241f,8.69f,0,.018f,.16f,65,.14f,1);
   w.Box(x+side*.256f,8.69f,0,.013f,.052f,65,.25f,9,.94f);
   w.Box(x+side*.23f,8.368f,0,.081f,.05f,65,.22f,8,.45f);
   for(int j=-9;j<9;j++){
    float z=j*5+2.5f;
    if(Abs(z)<=33){
    w.Box(x,4.19f,z,.27f,8.55f,.42f,.23f,4);
    for(int d=0;d<2;d++){
     float y=d*Deck;
     w.Beam(new(x,y+.31f,z+.22f),new(x,y+1.07f,z),.21f,.32f,.19f,4);
     w.Beam(new(x,y+3.04f,z),new(x,y+3.67f,z-.75f),.19f,.33f,.2f,4);
    }
    w.Box(x,0,z,.54f,.93f,1.04f,.16f,1);
    }
    w.Box(x*.7f,-.78f,z,.86f,1.32f,4.79f,.19f,4);
    w.Box(x*.774f,-.93f,z,.42f,.12f,4.24f,.25f,9,.39f);
    if(Abs(z)>=32.5f)continue;
    w.Box(x*.51f,9.34f,z,5.35f,.31f,4.88f,.19f,4);
    for(int v=-3;v<=3;v++)w.Box(x*.51f,9.53f,z+v*.51f,4.94f,.09f,.22f,.1f,1);
   }
   for(int j=-4;j<=4;j++){
    float z=j*10;
    w.Box(side*5.6f,-1.27f,z,1.85f,.57f,6.7f,.22f,4);
    for(int k=-1;k<=1;k++){
     w.Box(side*6.52f,-1.23f,z+k*1.92f,.19f,.87f,1.77f,.21f,4);
     w.Box(side*6.626f,-1.26f,z+k*1.92f,.04f,.083f,1.49f,.18f,9,.97f);
    }
    if(j%2==0&&Abs(z)<39){
     w.Box(side*8.136f,4.2f,z,.055f,.58f,5.29f,.076f,1);
     Sign("G E N O R Y N       /       0 1",new(side*8.178f,4.2f,z),.234f,-90*side,root);
    }
   }
   ObservationEnd(root,w,side);
   for(int d=0;d<2;d++){
    float y=Deck*d;
    for(int i=-4;i<=4;i++){
     if(Abs(i)==4||d==1&&side>0&&i==-2)continue;
     float z=i*10;
     w.Disk(new(5.28f*side,y+3.04f,z),.239f,.147f,.168f,.24f,15,.76f,32);
     w.Ring(new(5.28f*side,y+3.023f,z),.242f,.015f,.025f,.21f,4);
    }
   }
  }
  w.Build("Body, fairings and observation bars",root);
 }
 void FlowTrack(){
  // The package supplies the mesh. Use the current built-in renderer for its luminous bands.
  var shapes=Resources.Load<GameObject>("Licensed/Shapes");
  var mesh=shapes.transform.Find("Shape Example.001");
  if(!mesh)return;
  foreach(float a in new[]{.86f,3.85f}){
   var group=Node("FlowPath",rails).transform;
   var inst=UnityEngine.Object.Instantiate(mesh,group,false);
   var r=inst.GetComponent<MeshRenderer>();
   var m=r.sharedMaterials;for(int i=0;i<m.Length;i++)m[i]=Fittings.Fabric(i==0?"Iron":"Bands",0);r.sharedMaterials=m;
   inst.localPosition-=group.InverseTransformPoint(r.bounds.center);
   group.localScale=new(.32f,.19f,.22f);
   float s=a*Lap/Tau;
   group.localRotation=Heading(s);
   // A rigid 125 m coach can overhang the line on a crest. Mount the illuminated
   // frames beside the piers, clear even when the car pitches or banks.
   var anchor=TrackPoint(s);
   var radial=new Vector3(anchor.x,0,anchor.z).normalized;
   group.localPosition=radial*284+up*(anchor.y-18);
  }
 }
}
