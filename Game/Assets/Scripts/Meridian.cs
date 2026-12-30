using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Workshop;
using static Fittings;

public sealed partial class District {
 public const float Deck=4.4f;
 public const int InsideSeats=145,Seats=209;
 static float[] windows={-39,-34,37,42,-38,-30,-22,-8,10,18,26,34,41};
 public static Vector3 Chair(int n){
  if(IsRide(n))return RideSeat(n);
  if(IsRound(n))return RoundPosition(n);
  if(IsCinema(n))return CinemaPlace(n);
  if(IsPanorama(n))return OutlookPlace(n).point;
  if(IsMeeting(n)){var (r,j)=Suites.bySeat[n];return r.Place(j);}
  if(IsTerrace(n)){int k=n-146;return new(10.6f+2.4f*(k%4),Deck,-15+(k<4?-8.54f:8.54f));}
  if(n>=128){int i=n-128;return new(i%2==0?-4.72f:4.72f,Deck,windows[4+i/2]+1.97f);}
  if(n==101)return new(0,0,30.5f);
  if(n>101)return new(n%2==0?-5.45f:5.45f,n<110?0:Deck,windows[(n-102)/2]);
  int c=(n-1)%10;
  return new((c<5?-1:1)*(1.35f+c%5*1.12f),0,13+(n-1)/10*1.43f);
 }
 public static float Facing(int n)=>IsCinema(n)||IsRide(n)?0:IsRound(n)?RoundAngle(n)+180:IsPanorama(n)?OutlookPlace(n).yaw:IsMeeting(n)?(Suites.bySeat[n].index%2==0?0:180):IsTerrace(n)?(n<150?25:155):n>=128?(n%2==0?218:142):n<=100?0:n==101?180:n%2==0?-91:91;
 public static readonly Vector3 spawn=new(0,0,-26.8f);
 Transform[] panels=new Transform[2];Vector3[] offsets=new Vector3[2];
 public bool Walk(ref Vector3 p,Vector3 before){
  float x=Abs(p.x),z=p.z;bool top=before.y>Deck-.01f;
  if(p.x< -7.15f||!EndClear(x,Abs(z),top))return false;
  if(p.x>7.12f){
   if(RideDocked){
    if(!top||phase>=254&&before.x<=7.12f||p.x>22.7f||Abs(z+15)>7.19f)return false;
    if(Min(before.x,p.x)<8.81f&&Abs(z+15)>1.28f)return false;
    return Abs(p.x-18.3f)>1.64f||Abs(z+15)>4.19f;
   }
   if(!top||!Docked||phase>=584&&before.x<=7.12f||p.x>24.9f||z< -25||z> -5)return false;
   if(Min(before.x,p.x)<8.81f&&Abs(z+15)>1.28f)return false;
   return TerraceClear(p);
  }
  if(before.x>7.12f&&Abs(z+15)>1.28f)return false;
  if(x>6.87f&&Abs(z)<=32.93f&&Abs(Repeat(z,5)-2.5f)<.42f)return false;
  if(z> -4.8f&&z<4.8f){
   if(x<1.76f){
    if(Abs(before.x)>1.76f)return false;
    p.y=(z+4.8f)/9.6f*Deck;
   }else if(x<2.51f||Abs(before.x)<1.76f)return false;
  }else if(Abs(before.x)<1.76f&&Abs(before.z)<4.8f)p.y=z<0?0:Deck;
  if(p.y>4.38f&&z>=-5.08f&&z<=-4.8f&&x<2.36f)return false;
  if(p.y<.05f&&z<=5.13f&&z>=4.8f&&x<2.36f)return false;
  if(p.y<1){
   if(Abs(z-RoundZ)<3.72f){
    if((p-RoundCentre).sqrMagnitude<2.31f*2.31f)return false;
    foreach(Vector3 seat in roundPlaces)if((p-seat).sqrMagnitude<.82f*.82f)return false;
   }
   if((p-console).sqrMagnitude<4.86f*4.86f)return false;
   if(x>5.59f&&Abs(z+16)<3.53f)return false;
   if((z>29.25f&&z<30.65f&&x<1.43f)||(z>30.25f&&z<33.08f&&x<2.58f))return false;
   if(x>5.24f&&Abs(z-30.5f)<1.35f)return false;
  }
  if(!MeetingClear(p,before))return false;
  if(p.y>4.37f){
   if(Abs(z-RoundZ)<3.72f){
    if(x*x+(z-RoundZ)*(z-RoundZ)<2.31f*2.31f)return false;
    for(int i=182;i<=191;i++)if((p-Chair(i)).sqrMagnitude<.82f*.82f)return false;
   }
   if(x<3.17f&&Abs(z-38.95f)<.55f)return false;
   if(z>33&&z<37)for(int i=192;i<=199;i++)if((p-Chair(i)).sqrMagnitude<.74f*.74f)return false;
  }
  if(p.y>4&&x>5.34f&&Abs(z)<4.67f)return false;
  if(p.y>4.37f&&x>3.84f)foreach(float z0 in boothWalls)if(Abs(z-z0)<.48f)return false;
  if(z>39&&x>.8f){
   for(int i=0;i<8;i++){
    var seat=Chair(ObservationSeat(p.y>2,i));
    if((p-seat).sqrMagnitude<.765625f)return false;
   }
  }
  if(p.y<1&&z>12&&z<27||x>3.95f){
   for(int n=p.y>2?110:1;n<=Seats;n++){
    if(IsRide(n)||IsRound(n)||IsCinema(n)||IsTerrace(n)||IsPanorama(n))continue;
    var q=Chair(n);if((p-q).sqrMagnitude<(n<=100?.258f:.52f))return false;
    if(n>=102&&n<128&&!IsMeeting(n)&&(p-q-new Vector3(0,0,1.06f)).sqrMagnitude<.392f)return false;
   }
  }
  return true;
 }
 void Doors(){
  float f=SmoothStep(0,1,InverseLerp(510.3f,512,phase))*SmoothStep(0,1,InverseLerp(599,596,phase));
  f=Max(f,SmoothStep(0,1,InverseLerp(160.3f,162,phase))*SmoothStep(0,1,InverseLerp(269,266,phase)));
  for(int k=0;k<2;k++)if(panels[k])panels[k].localPosition=offsets[k]+Vector3.forward*(k==0?1:-1)*1.56f*f;
 }
 void Interior(){
  var t=Node("Meridian • two decks").transform;
  Lounges(t);Boardrooms(t);ObservationChairs(t);AcousticTrim(t);
  TrainBody(t);var b=new Workshop();var glass=new Workshop();
  var portal=Put("Gate",t,new(7.61f,Deck,-15),3.96f,0,"GateA",.42f,4.94f);
  int door=0;
  foreach(var r in portal.GetComponentsInChildren<Renderer>()){
   if(!r.enabled||!r.name.StartsWith("Door_"))continue;
   var leaf=r.transform;leaf.SetParent(t,true);int j=r.bounds.center.z> -15?0:1;
   offsets[j]=leaf.localPosition;panels[j]=leaf;door++;
  }
  Debug.Log("Dock doors "+door);
  b.Box(0,-.38f,0,15.58f,.74f,92,.13f,1);
  b.Box(0,8.81f,0,15.58f,.8f,65,.21f,4);
  foreach(int d in new[]{0,1}){
   float y=d*Deck;
   if(d==0)b.Box(0,-.12f,0,15.42f,.24f,91.9f,.42f,21);
   for(int s=-1;s<=1;s+=2){
    if(d==1){
     b.Box(s*4.92f,y-.21f,0,5.64f,.42f,91.98f,.41f,21);
     b.Box(0,y-.21f,s*25.39f,4.21f,.42f,41.18f,.41f,21);
    }
    float x=s*7.66f;
    for(int j=-9;j<=9;j++){
     float z=j*5f;
     if(d==1&&s==1&&j==-3)continue;
     float length=Abs(j)==9?3.49f:5;
     if(Abs(j)==9)z=Sign(z)*44.25f;
     b.Box(x,y+.24f,z,.28f,.48f,length,.24f,4);
     b.Box(x,y+3.76f,z,.28f,.48f,length,.12f,1);
     b.Box(x-s*.18f,y+.46f,z,.24f,.064f,length,.21f,4);
     b.Box(x-s*.187f,y+.39f,z,.055f,.027f,length,.25f,15,.48f);
     glass.Box(x,y+2,z,.007f,3.24f,length,.018f);
     // Glazing gaskets, condensate gutter and brushed connectors.
     b.Box(x-s*.067f,y+.51f,z,.085f,.043f,length,.054f,2);
     b.Box(x-s*.076f,y+3.504f,z,.093f,.062f,length,.136f,4);
     for(int k=-1;k<=1;k+=2){
      float latch=z+k*(length*.5f-.26f);
      b.Box(x-s*.18f,y+.473f,latch,.273f,.068f,.132f,.332f,4);
      b.Box(x-s*.317f,y+.476f,latch,.011f,.024f,.079f,.085f,7);
     }
    }
    for(int i=-9;i<9;i++){
     float z=i*5+2.5f;
     if(Abs(z)>33)continue;
     Put("Pillar",t,new(x-s*.096f,y,z),4,0,"ducts_pillars",.44f,.37f);
     b.Box(x-s*.34f,y+2,z,.1f,3.94f,.145f,.22f,4);
     b.Beam(new(x-s*.25f,y+2.98f,z),new(x-s*1.16f,y+3.89f,z),.29f,.22f,.28f,4);
     b.Beam(new(x-s*.44f,y+3.09f,z),new(x-s*1.12f,y+3.77f,z),.04f,.032f,.3f,15,.73f);
     if(i%2==0)Put("Lamp",t,new(x-s*.38f,y+1.91f,z),.57f,s>0?180:0,"wall_light");
    }
    float channel=d==0?91.84f:65;
    b.Box(s*6.53f,y+3.84f,0,1.12f,.31f,channel,.25f,20);
    b.Box(s*6.02f,y+3.713f,0,.055f,.03f,channel,.19f,15,.75f);
    for(int i=0;i<7;i++)b.Box(s*(6.14f+.116f*i),y+3.66f,0,.047f,.15f,channel,.14f,4);
    b.Box(s*6.78f,y+.012f,0,.04f,.012f,91.8f,.24f,15,.42f);
    for(int i=-9;i<=9;i++){
     float z=i*5;
     if(d==0&&Abs(z)<7)continue;
     // Split the light channel AND its housing at the open stairwell.
     float start=Max(Abs(z)-2.22f,5.04f),end=Abs(z)+2.22f;
     if(end>start&&!(d==0&&Abs(z-RoundZ)<7)){
      float centre=Sign(z)*(start+end)*.5f;
      b.Box(s*1.11f,y+.007f,centre,.024f,.012f,end-start,.15f,9,.3f);
      if(start==5.04f)b.Box(s*1.11f,y+.009f,Sign(z)*5.014f,.067f,.017f,.064f,.24f,4);
     }
     if(d==1&&Abs(i)>=7||Abs(i)==9)continue;
     if(d==0&&Abs(z-RoundZ)<5.2f)continue;
     b.Box(s*1.14f,y+3.91f,z,.243f,.135f,4.83f,.1f,4);
     b.Box(s*1.14f,y+3.837f,z,.055f,.016f,4.38f,.24f,8,.65f);
    }
    for(int j=-9;j<=9;j++){
     float z=j*5;
     if(d==1&&Abs(j)>=7||Abs(j)==9)continue;
     if(d==0&&z>=10&&z<=30){
      // Lensed downlights and a small recessed baffle over each bank of seats.
      var centre=new Vector3(s*3.64f,3.84f,z);
      b.Disk(centre,.48f,.44f,.089f,.246f,4,0,36);
      b.Disk(centre-up*.019f,.41f,.39f,.021f,.14f,7,0,36);
      b.Ring(centre-up*.027f,.361f,.014f,.012f,.13f,15,.65f,36);
      b.Disk(centre-up*.044f,.207f,.224f,.024f,.22f,8,2.52f,32);
     }
     if((j%2)==0)Pendant(t,new(s*5.28f,y+3.05f,z));
     Put("Beam",t,new(s*4.05f,y+3.72f,z),.28f,0,"structure_props",5.22f,.17f);
     b.Box(s*4.02f,y+3.954f,z,3.96f,.07f,4.75f,.285f,20);
     b.Box(s*4.06f,y+3.674f,z,2.05f,.033f,.064f,.25f,15,.61f);
    }
   }
  }
  for(int j=0;j<24;j++){
   float z=-4.6f+j*.4f,h=(j+1)*Deck/24f;
   b.Box(0,h-.1f,z,4.16f,.2f,.4f,.32f,20);
   b.Box(0,h-.039f,z-.202f,3.99f,.013f,.014f,.19f,15,.52f);
   // Flush anti-slip grooves and a machined edge. The light stays on the riser.
   b.Box(0,h-.008f,z-.18f,4.03f,.019f,.039f,.46f,4);
   for(int rib=0;rib<4;rib++)b.Box(0,h+.0017f,z-.115f+rib*.027f,3.86f,.0038f,.012f,.14f,2);
   for(int s=-1;s<=1;s+=2){
    b.Box(s*1.84f,h-.084f,z-.203f,.15f,.056f,.011f,.215f,4);
    b.Box(s*1.84f,h-.084f,z-.21f,.058f,.012f,.006f,.211f,9,.45f);
   }
  }
  for(int s=-1;s<=1;s+=2){
   float x=s*2.09f;
   b.Beam(new(x,0,-4.8f),new(x,4.4f,4.8f),.19f,.4f,.25f,4);
   for(int i=0;i<13;i++){
    float f=i/12f;
    b.Box(x,.554f+4.4f*f,-4.8f+9.6f*f,.062f,1.08f,.067f,.27f,4);
    b.Box(x,4.91f,-4.8f+9.6f*f,.063f,1.11f,.06f,.23f,4);
   }
   b.Beam(new(x,1.05f,-4.8f),new(x,5.45f,4.8f),.114f,.095f,.3f,4);
   b.Beam(new(x,1,-4.8f),new(x,5.4f,4.8f),.06f,.023f,.21f,9,.44f);
   b.Box(x,5.46f,0,.1f,.087f,9.76f,.32f,4);
   b.Box(x,5.402f,0,.041f,.021f,9.76f,.25f,15,.56f);
   ServerGallery(t,b,s);
   for(int j=-1;j<=1;j++){
    Put("Crate",t,new(s*6.48f,Deck,j*1.43f),1.33f,0,"CrateA");
    Put("Pipes",t,new(s*6.74f,5.84f,j*1.44f),2.47f,-s*90,"structure_props");
   }
   b.Box(s*6.45f,.16f,30.5f,1.47f,.32f,1.79f,.34f,4);
   for(int i=0;i<9;i++){
    float h=1.5f+1.71f*Sin((i+1)*PI/10);
    b.Box(s*(5.69f+i*.191f),.32f+h/2,30.5f,.134f,h,.54f,.24f,4);
    b.Box(s*(5.69f+i*.191f),.32f+h/2,30.225f,.01f,h,.016f,.28f,15,.7f);
   }
  }
  b.Box(0,4.91f,-4.78f,4.24f,1.05f,.09f,.16f,4);
  b.Box(0,5.45f,-4.78f,4.32f,.085f,.155f,.11f,9,.58f);
  Sign("02    /    SKY LOUNGE",new(0,4.934f,-4.852f),.28f,0,t);
  Sign("01    /    ASSEMBLY",new(0,2.39f,4.95f),.23f,180,t);
  b.Box(0,2,4.81f,4.14f,4,.06f,.23f,20);
  foreach(float z in new[]{-21.36f,9.13f,32.75f}){
   b.Box(0,3.465f,z,5.42f,.71f,.14f,.12f,4);
   string name=z<0?"GENORYN     /     NETWORK":z<20?"ASSEMBLY     /     01":"ZARAZI    SOKANI";
   Sign(name,new(0,3.46f,z-.085f),.275f,0,t);
   Sign(z<0?"AFT OBSERVATORY":z<20?"UPPER DECK     /     02":"ASSEMBLY",new(0,3.46f,z+.085f),.25f,180,t);
  }
  for(int n=1;n<=InsideSeats;n++){
   if(n==101||IsMeeting(n)||IsPanorama(n))continue;
   var p=Chair(n);Put("Dublin",t,p,n>101?1.04f:.93f,Facing(n)-90,(n>101||n%5==1)?"Pearl":"Black");
   b.Disk(p+up*.01f,.413f,.41f,.013f,.017f,7,0,18);
   if(n<=100&&(n-1)%5==0){
    var hub=p+new Vector3(-Sign(p.x)*.307f,.062f,-.223f);
    b.Box(hub.x,hub.y,hub.z,.086f,.124f,.273f,.19f,4);
    b.Box(hub.x-Sign(hub.x)*.044f,.073f,hub.z,.012f,.018f,.184f,.215f,15,.85f);
   }
   if(n>101&&n<128){
    var h=p+new Vector3(0,0,1.06f);
    b.Disk(h,.35f,.28f,.084f,.16f,4);b.Disk(h,.11f,.074f,.64f,.17f,4);
    b.Disk(h+up*.64f,.43f,.43f,.06f,.29f,20);
    b.Ring(h+up*.654f,.434f,.013f,.012f,.3f,15,.67f,36);
    if(n%3==0)Laptop(t,h+up*.705f,180);
    else if(n%3==1)Put("Radio",t,h+up*.71f,.236f,180,"Techware");
    else {b.Disk(h+up*.71f,.103f,.14f,.22f,.21f,15,.7f);b.Disk(h+up*.93f,.14f,.15f,.025f,.25f,4);}
   }
  }
  var host=Chair(101); b.Disk(host,1.27f,1.13f,.145f,.26f,4);b.Ring(host+up*.066f,1.235f,.056f,.025f,.27f,9,.84f);
  FitMicrophone(b,host);
  Put("Throne",t,host+up*.149f,1.91f,90,"Hide");
  for(int k=0;k<4;k++)b.Ring(host+up*.016f,1.47f+.161f*k,.027f,.02f,.31f,15,.34f);
  for(int j=0;j<8;j++){
   float r=4.47f-.076f*j;
   b.Disk(console+up*(.1f*j),r,r,.092f,.26f,4,0,96);
   if(j%2==0)b.Ring(console+up*(.1f*j+.088f),r,.017f,.012f,.31f,9,.37f);
  }
  b.Disk(console+up*.8f,4.55f,4.55f,.083f,.32f,2,0,96);
  for(int j=1;j<=9;j++)b.Ring(console+up*.892f,.45f*j,.01f,.008f,.17f,4,.094f);
  b.Ring(console+up*.892f,4.545f,.034f,.022f,.14f,9,.85f);
  for(int i=0;i<4;i++)b.Ring(console+up*(3.78f-.1f*i),3.19f-.11f*i,.067f,.039f,.28f,i==1?9:15,.57f);
  b.Box(0,3.044f,-18.85f,6.76f,.47f,.082f,.22f,4);
  panel=Sign("",new(0,3.04f,-18.909f),.198f,0,t);
  b.Box(7.24f,7.85f,-15,.13f,.52f,4.25f,.24f,4);
  sign=Sign("SKY TERRACE",new(7.151f,7.85f,-15),.217f,90,t);
  b.Build("Meridian • shell",t);
  foreach(var r in t.GetComponentsInChildren<Renderer>())if(r.gameObject.layer!=10)r.gameObject.layer=11;
  glass.Build("Laminated glazing",t,Weather.Mat("Pane")).layer=10;
 }
}
