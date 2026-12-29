using UnityEngine;
using System.Collections;
using System.IO;
public partial class Genoryn{
 IEnumerator WindowReview(){
  Directory.CreateDirectory(reviewDir);
  storm.flashAt=Time.time+600;storm.reviewRain=1.26f;storm.muted=true;
  void At(float phase){city.phase=phase;city.Animate();storm.servicePhase=phase;storm.train=city.velocity;}
  At(211);
  for(int k=0;k<19;k++)yield return null;
  yield return View("01-Arc",new(-1.37f,6.01f,41.63f),new(6.24f,5.81f,47.86f),75);
  yield return View("02-Lounge",new(.01f,6.01f,40.46f),new(0,5.87f,47),81);
  yield return View("03-Forward",new(-.18f,5.78f,42.06f),new(3.36f,5.42f,44.75f),63);
  yield return View("04-Ceramic",new(4.75f,5.79f,47.39f),new(2.82f,5.25f,44.63f),52);
  yield return View("05-Side",new(1.14f,6.01f,41.34f),new(6,5.58f,42.74f),66);
  yield return View("06-Armchairs",new(6.91f,5.61f,44.42f),new(5.31f,5.22f,41.98f),52);
  yield return View("07-Canopy",new(-1.5f,5.85f,42.02f),new(5,7.85f,47),80);
  yield return View("08-Lower",new(-.13f,1.57f,46.51f),new(5.65f,1.11f,50.8f),79);
  yield return View("09-Downstairs",new(-.1f,1.55f,45.7f),new(.1f,1.42f,52),72);
  yield return View("10-Rain",new(1.08f,5.88f,42.78f),new(7.31f,5.55f,46.51f),69);
  for(int j=0;j<6;j++){
   int n=new[]{127,145,165,163,167,171}[j];
   Vector3 p=District.Chair(n)+Vector3.up*1.33f;
   Vector3 f=Quaternion.Euler(0,District.Facing(n),0)*Vector3.forward;
   yield return View((11+j)+"-Seated",p,p+f,74);
  }
  At(537);
  yield return View("17-Wrap",new(-29,11,67),new(0,4,45),49);
  yield return View("18-Roof",new(-.06f,5.77f,42.3f),new(4.51f,11,47),89);
  yield return View("19-Rainfall",new(20.7f,6.04f,-13.66f),new(325,62,52),72);
  yield return View("20-Horizon",new(-1.85f,5.86f,42.56f),new(8,6,46),71);
  At(73);
  yield return View("21-Deck",new(.05f,5.82f,42.2f),new(5,5.51f,46.7f),68);
  yield return View("22-Left",new(-6.85f,5.68f,44.3f),new(-5.2f,5.21f,41.85f),48);
  At(409);
  yield return View("23-Gallery",new(-.36f,6.03f,40.5f),new(5.8f,5.75f,45.91f),76);
  yield return View("24-Lights",new(-.04f,1.46f,46.9f),new(4,1.22f,50),74);
  At(211);
  yield return View("25-WindowPair",new(2.42f,5.56f,42.39f),new(5.9f,5.44f,41.16f),51);
  yield return View("26-Inlay",new(1.82f,5.61f,42.75f),new(2.05f,5.34f,45.22f),53);
  yield return View("27-Midnight",new(-2.76f,5.68f,41.45f),new(4.52f,5.78f,45.81f),71);
  yield return View("28-Window",new(6.74f,5.41f,43.84f),new(5.18f,5.22f,41.69f),61);
  yield return View("29-Nightfall",new(2.16f,5.61f,40.49f),new(7.42f,5.6f,45.95f),75);
  var traveller=new Rider(false);
  var chairId=145;
  traveller.transform.SetPositionAndRotation(District.Chair(chairId),Quaternion.Euler(0,District.Facing(chairId),0));
  for(int j=0;j<20;j++){traveller.Animate(0,chairId,0);yield return null;}
  yield return View("30-Traveller",new(3.02f,5.72f,40.54f),new(6.41f,5.43f,43.12f),65);
  yield return View("31-Sitting",new(6.69f,5.84f,44.73f),new(5.25f,5.12f,42.44f),59);
  traveller.Dispose();
  Application.Quit();
 }
 IEnumerator Outlook(){
  Directory.CreateDirectory(reviewDir);
  storm.flashAt=Time.time+600;storm.reviewRain=.75f;storm.muted=true;
  void At(float phase){city.phase=phase;city.Animate();storm.servicePhase=city.phase;storm.train=city.velocity;}
  At(61);
  Debug.Log("Panorama clearance "+city.Clearance());
  for(int i=0;i<18;i++)yield return null;
  yield return View("01-Beak",new(25.2f,9.5f,73),new(0,3.5f,49),46);
  yield return View("02-Rear",new(-30,7.9f,-70),new(0,3.25f,-48),43);
  yield return View("03-Panorama",new(0,6.05f,41.9f),new(0,6.9f,52),76);
  yield return View("04-UnderGlass",new(1.12f,6.04f,37.46f),new(-1.25f,9.27f,47),77);
  At(151);
  yield return View("05-AftView",new(-1.1f,6.04f,-44),new(1,6.8f,-54),75);
  yield return View("06-Lower",new(.06f,1.64f,49.74f),new(-1,2.8f,56),76);
  yield return View("07-Profile",new(30,3.55f,55.61f),new(0,3.2f,49.5f),39);
  At(213);
  yield return View("08-Above",new(-17.78f,20.13f,-67.67f),new(0,4.5f,-42),54);
  yield return View("09-Glass",new(.07f,6.06f,46.82f),new(-6.5f,6.45f,51),81);
  At(540);
  yield return View("10-Network",new(23.6f,6.08f,-15),new(340,22,0),54);
  yield return View("11-Wires",new(78,24,-36),new(231,21,-55),52);
  yield return View("12-Overlook",new(-19,8,75),new(1,4,46),44);
  for(int k=0;k<8;k++){
   At(new float[]{.1f,35,73,108,211,296,409,480}[k]);
   float s=k%2==0?1:-1;
   Vector3 from=new(1.35f,6.04f,s*47.41f);
   Vector3 aim=city.outside.TransformPoint(Vector3.up*52);
   aim=Vector3.Lerp((aim-from).normalized,Vector3.forward*s,.278f);
   yield return View((13+k).ToString()+"-Vista",from,from+aim,75);
  }
  At(471);storm.stormFrame=true;
  yield return View("21-Lightning",new(1.68f,6.08f,-38),new(9,9.77f,-47),84);
  yield return View("22-Horizon",new(25,11,73),new(0,3.31f,47.82f),45);
  storm.stormFrame=false;At(540);
  yield return View("23-Dome",new(-24,13,69),new(0,3.92f,47),52);
  yield return View("24-Overhead",new(-28,16,-69),new(0,3.6f,-43.4f),48);
  yield return View("25-Scale",new(1.41f,1.6f,-20.85f),new(0,1.37f,-16),57);
  At(211);
  yield return View("26-Window",new(2.74f,6.07f,45.4f),new(17,5.7f,51),84);
  yield return View("27-Bridge",new(-2.28f,6.07f,43.7f),new(14,6,49),83);
  At(540);
  yield return View("28-Carriage",new(-1.38f,6.04f,42.76f),new(12.11f,7.07f,50.53f),87);
  yield return View("29-Canopy",new(-1.2f,6.04f,-42.3f),new(11,10.5f,-47),89);
  yield return View("30-Web",new(131,29,-96),new(402,18,5),57);
  yield return View("31-Tail",new(-21,10,-73),new(0,4,-46),44);
  Application.Quit();
 }
}
