using UnityEngine;
using System.Collections;
using System.IO;
public partial class Genoryn {
 IEnumerator Portraits(){
  Directory.CreateDirectory(reviewDir);
  city.phase=540;city.Animate();storm.sheltered=true;storm.reviewRain=.8f;storm.flashAt=Time.time+360;
  var host=new Rider(true);var guest=new Rider(false,2);
  host.transform.position=new(.57f,0,-24);guest.transform.position=new(-.58f,0,-24);
  host.transform.rotation=Quaternion.Euler(0,199,0);guest.transform.rotation=Quaternion.Euler(0,158,0);
  eye.transform.position=new(0,1.6f,-25.61f);
  for(int i=0;i<28;i++){host.Animate(0,0,0);guest.Animate(0,0,0);yield return null;}
  yield return View("01-Zarazi",new(.09f,1.589f,-25.77f),new(.57f,1.541f,-24),34);
  yield return View("02-Passenger",new(-.41f,1.57f,-25.42f),new(-.58f,1.427f,-24),37);
  yield return View("03-Meridian",new(0,1.358f,-27.21f),new(0,1.014f,-24),40);
  yield return View("04-Encounter",new(-.55f,1.597f,-26.01f),new(-.03f,1.425f,-24),34);
  host.transform.position=District.Chair(101);host.transform.rotation=Quaternion.Euler(0,180,0);
  guest.transform.position=District.Chair(1);guest.transform.rotation=Quaternion.identity;
  for(int i=0;i<40;i++){host.Animate(0,101,0);guest.Animate(0,1,0);yield return null;}
  District.MicLight(true,true);
  yield return View("05-Host",new(1.16f,1.59f,27.13f),new(0,1.53f,30.5f),37);
  storm.Welcome(1.28f);
  yield return View("06-Address",new(-.68f,1.85f,28.41f),new(0,1.683f,30.5f),36);
  host.Sight(true);
  yield return View("06a-Microphone",new(0,1.79f,30.5f),new(0,1.22f,26.1f),65);
  host.Sight(false);
  District.MicLight(false,false);
  host.transform.position=new(21.53f,4.4f,-14.6f);host.transform.rotation=Quaternion.Euler(0,-94,0);
  guest.transform.position=new(22.22f,4.4f,-15.83f);guest.transform.rotation=Quaternion.Euler(0,-68,0);
  storm.sheltered=false;
  for(int i=0;i<32;i++){host.Animate(0,0,0);guest.Animate(0,0,0);yield return null;}
  yield return View("07-Terrace",new(18.97f,5.99f,-15.24f),new(21.51f,5.76f,-15),37);
  host.Dispose();guest.Dispose();Application.Quit();
 }
}
