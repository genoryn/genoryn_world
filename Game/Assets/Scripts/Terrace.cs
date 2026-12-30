using UnityEngine;
using static UnityEngine.Mathf;
using static Workshop;
using static Fittings;

public sealed partial class District {
 static bool TerraceClear(Vector3 p){
  // The backs of the seats and the tables share a service ledge. Keep a
  // straight, unobstructed path from every standing position to the centre.
  if(p.x<19.93f&&Abs(p.z+15)>7.75f)return false;
  return true;
 }
 void Balcony(Transform dock){
  var water=new Workshop();
  var b=new Workshop();var glass=new Workshop();var floor=new Workshop();
  b.Box(16.78f,4.059f,-15,17.45f,.65f,21.1f,.21f,4);
  b.Box(16.78f,3.54f,-15,17.08f,.39f,20.75f,.16f,1);
  b.Box(16.78f,3.73f,-15,17.21f,.039f,20.9f,.23f,9,1.21f);
  b.Box(7.91f,4.27f,-15,1.15f,.25f,3.35f,.27f,4);
  floor.Quad(new(8.06f,Deck,-25.54f),new(8.06f,Deck,-4.46f),new(25.49f,Deck,-4.46f),new(25.49f,Deck,-25.54f),.26f);
  floor.Build("Sky terrace • polished black basalt",dock,pavement);
  void Rail(Vector3 a,Vector3 c){
   b.Beam(a+up*.074f,c+up*.074f,.118f,.148f,.17f,4);
   b.Beam(a+up*.123f,c+up*.123f,.132f,.016f,.23f,8,.78f);
   b.Beam(a+up*.984f,c+up*.984f,.045f,.034f,.18f,4);
   b.Beam(a+up*.967f,c+up*.967f,.039f,.007f,.11f,8,.28f);
   int count=CeilToInt(Vector3.Distance(a,c)/2.81f);
   for(int j=0;j<count;j++){
    Vector3 p=Vector3.Lerp(a,c,j/(float)count),q=Vector3.Lerp(a,c,(j+1f)/count);
    b.Beam(p,p+up*.972f,.027f,.027f,.22f,4);
    b.Beam(p+up*.16f,p+up*.3f,.031f,.031f,.16f,9,1.1f);
    glass.Quad(p,p+up*.98f,q+up*.98f,q,.11f);
   }
  }
  Rail(new(25.31f,Deck,-25.36f),new(25.31f,Deck,-4.64f));
  for(int side=-1;side<=1;side+=2){
   float Z(float v)=>-15+side*v;
   Rail(new(8.34f,Deck,Z(10.36f)),new(25.31f,Deck,Z(10.36f)));
   Rail(new(8.34f,Deck,Z(1.7f)),new(8.34f,Deck,Z(10.36f)));
   b.Disk(new(16,-122,Z(6)),2.04f,1.49f,125.5f,.24f,4);
   b.Disk(new(16,-4,Z(6)),1.53f,4.18f,7.43f,.21f,4);
   // Swept canopy with recessed luminaires, blade ribs and a curved leading edge.
   Vector3 Edge(float u,float v){
    float bend=Pow(Abs(u),4);
    return new(14.23f+5.99f*u,8.29f+.17f*Cos(u*1.57f)-.34f*v,Z(5.22f+.87f*bend+v*(5.15f-.87f*bend)));
   }
   for(int i=0;i<48;i++){
    float u=i/24f-1,v=(i+1)/24f-1;
    var a=Edge(u,0);var c=Edge(v,0);var d=Edge(v,1);var f=Edge(u,1);
    // Runoff is confined to the canopy lip. The metal channel and slots
    // share the curve with the falling sheets and their ground impacts.
    var front=new Vector3(0,0,-side*.062f);
    var pa=new Vector3(a.x,Deck+.003f,a.z)+front;
    var pc=new Vector3(c.x,Deck+.003f,c.z)+front;
    water.Quad(a+front,c+front,pc,pa,.1f);
    b.Beam(pa,pc,.104f,.004f,.04f,7);
    b.Beam(pa+front,pc+front,.013f,.009f,.27f,24);
    b.Beam(pa-front,pc-front,.013f,.009f,.24f,24);
    for(int k=0;k<3;k++){
     var g=Vector3.Lerp(pa,pc,(k+.5f)/3f)+up*.003f;
     b.Beam(g+front*.84f,g-front*.84f,.018f,.007f,.32f,4);
    }
    if(i%6==0){
     var clamp=a+front-up*.035f;
     b.Box(clamp.x,clamp.y,clamp.z,.095f,.081f,.12f,.38f,30);
     b.Disk(clamp-up*.055f,.037f,.034f,.055f,.24f,24,0,12);
    }
    b.Quad(a,c,d,f,.12f,4);b.Quad(a+up*.26f,c+up*.26f,d+up*.26f,f+up*.26f,.22f,4);
    b.Beam(a+up*.13f,c+up*.13f,.148f,.265f,.27f,4);
    b.Beam(f+up*.13f,d+up*.13f,.148f,.264f,.28f,4);
    b.Beam(a,c,.087f,.038f,.31f,8,1.53f);
    b.Beam(Edge(u,.083f)-up*.066f,Edge(v,.083f)-up*.066f,.03f,.032f,.22f,9,.85f);
    b.Beam(a,f,.071f,.123f,.19f,4);
    if(i%8==0)b.Beam(Edge(u,.15f)-up*.069f,Edge(u,.68f)-up*.069f,.041f,.019f,.29f,8,1.14f);
   }
   foreach(float u in new[]{-1f,1f})b.Beam(Edge(u,0)+up*.128f,Edge(u,1)+up*.128f,.08f,.26f,.24f,4);
   b.Box(14.11f,4.65f,Z(9.38f),10.9f,.5f,.56f,.24f,4);
   b.Box(14.11f,4.88f,Z(9.08f),10.9f,.024f,.035f,.28f,8,.9f);
   for(int j=0;j<64;j++){
    float x=8.95f+j*.164f;
    float h=.54f+1.32f*Pow(Abs(Cos((x-9.28f)*PI/4.8f)),5);
    b.Box(x,4.91f+h*.5f,Z(9.49f),.053f,h,.18f,.17f,4);
    if(j%3==0)b.Box(x,4.91f+h*.5f,Z(9.388f),.018f,h*.91f,.029f,.13f,9,.41f);
   }
   for(int j=0;j<3;j++){
    float x=9.4f+4.8f*j;
    b.Box(x,6.36f,Z(9.77f),.28f,3.92f,.37f,.24f,4);
    b.Box(x,6.94f,Z(9.58f),.041f,2.09f,.045f,.27f,8,.89f);
    b.Beam(new(x,6.23f,Z(9.77f)),new(x,8.31f,Z(6.54f)),.18f,.16f,.16f,4);
   }
   for(int j=0;j<2;j++){
    var h=new Vector3(11.8f+4.8f*j,Deck,Z(8.31f));
    // Two interlocking ribs and a lens collar keep the lamps readable at night.
    for(int f=0;f<3;f++)b.Ring(h+up*(.764f+f*.095f),.078f,.006f,.007f,.42f,30,0,28);
    for(int f=0;f<8;f++){
     float a=f*PI*.25f;
     var p=h+new Vector3(Cos(a)*.077f,.753f,Sin(a)*.077f);
     b.Beam(p,p+up*.211f,.005f,.006f,.44f,30);
    }
    Coffee(b,h+new Vector3(-.236f,.656f,-side*.16f),-1);
    Coffee(b,h+new Vector3(.248f,.656f,-side*.107f),1);
    Flask(b,h+new Vector3(.135f,.656f,side*.22f));
    b.Disk(h,.36f,.32f,.08f,.26f,4);b.Disk(h,.108f,.071f,.58f,.15f,4);
    b.Disk(h+up*.58f,.51f,.54f,.055f,.13f,4);b.Disk(h+up*.635f,.54f,.52f,.021f,.26f,2);
    b.Ring(h+up*.619f,.537f,.011f,.011f,.19f,8,.72f,64);
    b.Disk(h+up*.654f,.101f,.074f,.095f,.22f,4);
    b.Disk(h+up*.749f,.076f,.076f,.22f,.27f,34,.85f);
    b.Disk(h+up*.97f,.085f,.078f,.026f,.24f,4);
    b.Beam(h+up*2.84f,h+up*3.78f,.026f,.026f,.21f,4);
    for(int k=0;k<3;k++){
     var p=h+up*(2.68f+k*.117f);
     b.Ring(p,.32f+k*.092f,.063f,.084f,.21f,4,0,56);
     b.Ring(p-up*.041f,.32f+k*.092f,.043f,.013f,.25f,8,1.48f,56);
    }
   }
   for(int j=0;j<4;j++){
    int id=(side<0?146:150)+j;
    Put("Dublin",dock,Chair(id),1.1f,Facing(id)-90,"Pearl");
   }
   for(int l=0;l<2;l++){
    float off=5.33f+.116f*l;
    var p=new Vector3(8.12f,Deck+.004f,Z(off));var q=new Vector3(18.81f,p.y,p.z);
    int mat=l==0?8:9;float lum=l==0?.68f:.62f;
    b.Beam(p,q,.024f,.006f,.24f,mat,lum);
    for(int i=1;i<=32;i++){
     float a=PI*i/64;
     var end=new Vector3(18.81f+(1.64f-.116f*l)*Sin(a),p.y,Z(off+(1.64f-.116f*l)*(1-Cos(a))));
     b.Beam(q,end,.024f,.006f,.24f,mat,lum);q=end;
    }
    b.Beam(q,new(q.x,q.y,Z(10.29f)),.024f,.006f,.2f,mat,lum);
   }
   for(int j=0;j<9;j++)b.Box(8.65f+j*.915f,Deck+.005f,Z(1.28f),.71f,.006f,.016f,.11f,9,.51f);
  }
  var centre=new Vector3(19.76f,Deck+.006f,-15);
  b.Ring(centre,3.62f,.026f,.006f,.15f,8,.63f,160);
  b.Ring(centre,3.51f,.012f,.005f,.26f,9,.51f,160);
  for(int j=0;j<96;j++){
   float a=j*PI/48;var r=new Vector3(Cos(a),0,Sin(a));
   b.Beam(centre+r*3.37f,centre+r*(j%8==0?3.12f:3.32f),.02f,.007f,.23f,8,j%8==0?.87f:.32f);
  }
  water.Build("Highline • canopy runoff",dock,Weather.Mat("Runoff")).layer=10;
  glass.Build("Frameless safety glass",dock,Weather.Mat("Balustrade"));
  b.Build("Meridian • observation terrace",dock);
 }
}
