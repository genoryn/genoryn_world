using UnityEngine;
using static UnityEngine.Mathf;
using static Workshop;
using static Fittings;
public sealed partial class District {
 public const int LastTerrace=153;
 public static bool IsTerrace(int n)=>n>InsideSeats&&n<=LastTerrace;
 // Keep the first two IDs of each existing window bay. The other two seats
 // of each four-person table use the next eight addresses after the terrace.
 public sealed class Suite{
  public readonly int side,index,first,extra;
  public readonly float z;
  public readonly string title;
  public bool Four=>extra>0;
  public Suite(string title,int side,int index,int extra=0){
   this.title=title;this.side=side;this.index=index;this.extra=extra;
   first=102+index*2+(side>0?1:0);z=windows[index]+1;
  }
  public int Seat(int j)=>j<2?first+j*18:extra+(j-2);
  public Vector3 Place(int j)=>new(side*(Four?(j<2?4.99f:6.42f):5.68f),Deck,z+(j%2==0?-1:1)*(Four?1.36f:1.17f));
  public Vector3 Table=>new(side*5.705f,Deck,z);
  public bool Within(Vector3 p)=>p.y>4.36f&&p.x*side>=3.85f&&p.x*side<=7.58f&&Abs(p.z-z)<4;
 }
 static class Suites{
  public static readonly Suite[] all={
   new("MARKETING",1,8,154),new("ENGINEERING",-1,8,156),
   new("COMMUNITY",1,10,158),new("OPERATIONS",-1,10,160),
   new("STUDIO  01",1,5),new("STUDIO  02",-1,5)
  };
  public static readonly (Suite room,int index)[] bySeat=Catalog();
  static (Suite,int)[] Catalog(){
   var list=new (Suite,int)[Seats+1];
   foreach(var room in all)for(int j=0;j<(room.Four?4:2);j++)list[room.Seat(j)]=(room,j);
   return list;
  }
 }
 public static Suite Meeting(Vector3 p){
  if(p.y>4.3f)foreach(var room in Suites.all)if(room.Within(p))return room;
  return null;
 }
 public static bool IsMeeting(int n)=>n>=110&&n<=Seats&&Suites.bySeat[n].room!=null;
 public static string SeatLabel(int n)=>IsPanorama(n)?PanoramaLabel(n):IsMeeting(n)?Suites.bySeat[n].room.title:IsTerrace(n)?"Terrace":n>101?"Lounge":n.ToString("000");
 static bool MeetingClear(Vector3 p,Vector3 before){
  if(p.y<4.36f)return true;
  foreach(var r in Suites.all){
   float z=Abs(p.z-r.z);
   if(z>4)continue;
   if(Min(p.x*r.side,before.x*r.side)<4.24f&&Max(p.x*r.side,before.x*r.side)>3.54f&&z>.82f)return false;
   if(r.Four){
    if(Abs(p.x-r.Table.x)<1.24f&&z<.905f)return false;
   }else if((p-r.Table).sqrMagnitude<.7f)return false;
  }
  return true;
 }
 void Boardrooms(Transform root){
  var b=new Workshop();var g=new Workshop();
  foreach(var r in Suites.all){
   int s=r.side;float z=r.z,x=s*3.89f;
   b.Box(x,7.81f,z,.164f,.84f,7.98f,.16f,4);
   b.Box(x-s*.094f,7.735f,z,.042f,.52f,3.93f,.17f,7);
   b.Box(x-s*.13f,7.44f,z,.038f,.023f,3.95f,.21f,9,1.17f);
   Sign(r.title+"    /    0"+(r.Four?4:2),new(x-s*.13f,7.728f,z),.18f,90*s,root);
   for(int j=-1;j<=1;j+=2){
    float mid=z+j*2.54f;
    b.Box(x,4.629f,mid,.14f,.45f,2.91f,.16f,4);
    b.Box(x,4.867f,mid,.153f,.026f,2.91f,.15f,8,.57f);
    b.Box(x,5.93f,z+j*1.098f,.127f,3.06f,.117f,.27f,4);
    b.Box(x-s*.072f,6.08f,z+j*1.098f,.023f,2.58f,.018f,.21f,8,.95f);
    g.Quad(new(x,4.83f,mid-1.41f),new(x,7.44f,mid-1.41f),new(x,7.44f,mid+1.41f),new(x,4.83f,mid+1.41f),.14f);
    g.Quad(new(s*4.05f,4.9f,z+j*4),new(s*4.05f,8.11f,z+j*4),new(s*7.54f,8.11f,z+j*4),new(s*7.54f,4.9f,z+j*4),.1f);
    for(int k=0;k<3;k++)b.Box(x,5.46f+k*.057f,mid,.018f,.017f,2.86f,.19f,8,.11f);
    for(int k=0;k<7;k++)b.Box(x,6.11f,z+j*(3.17f+.124f*k),.094f,2.57f,.035f,.15f,4);
    b.Box(x-s*.126f,6.08f,z+j*3.28f,.092f,.37f,1.28f,.19f,7);
    Sign(j>0?(r.Four?"04   SEATS":"02   SEATS"):"GNR     /     02",new(x-s*.185f,6.08f,z+j*3.28f),.129f,s*90,root);
   }
   var p=r.Table;
   if(r.Four){
    b.Box(p.x,Deck+.345f,z,1.21f,.69f,.44f,.16f,4);
    b.Box(p.x,Deck+.712f,z,1.98f,.086f,1.305f,.37f,4);
    b.Box(p.x,Deck+.758f,z,1.95f,.014f,1.274f,.13f,2);
    for(int j=-1;j<=1;j+=2){
     b.Box(p.x,Deck+.707f,z+.66f*j,1.94f,.013f,.015f,.23f,9,.75f);
     b.Box(p.x+j*.999f,Deck+.707f,z,.019f,.013f,1.31f,.28f,8,.71f);
     b.Box(p.x+.63f*j,Deck+.772f,z,.36f,.019f,.157f,.15f,4);
    }
    Laptop(root,p+up*.77f,180);
   }else{
    b.Disk(p,.34f,.12f,.12f,.21f,4);b.Disk(p+up*.12f,.106f,.081f,.56f,.22f,4);
    b.Disk(p+up*.68f,.54f,.56f,.068f,.16f,4);b.Ring(p+up*.716f,.56f,.016f,.012f,.24f,9,.74f,64);
    Laptop(root,p+up*.751f,180);
   }
   for(int j=0;j<(r.Four?4:2);j++){
    var at=r.Place(j);
    Put("Dublin",root,at,1.075f,Facing(r.Seat(j))-90,j<2?"Pearl":"Black");
    b.Disk(at+up*.009f,.392f,.39f,.012f,.017f,7,0,32);
   }
  }
  b.Build("Department suites",root);g.Build("Acoustic glazing",root,Weather.Mat("Balustrade"));
 }
}
