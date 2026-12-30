using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Genoryn {
 IEnumerator OrbitReview(){
  Application.runInBackground=true;
  int failures=0;
  void Test(bool ok,string id){if(!ok){failures++;Debug.LogError("Orbit failed "+id);}}
  void Phase(float u){city.phase=u;city.SetRideLoad(occupied,chair,blend);city.Animate();}
  for(int pre=0;pre<8;pre++){Phase(178);yield return null;}
  if(Env("RUNFILM")=="1"){
   chair=200;yaw=pitch=0;Time.captureFramerate=30;
   var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
   var buffer=RenderTexture.GetTemporary(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB,1);
   for(int i=-6;i<1800;i++){
    Phase(193+Max(0,i)/30f);RideView();
    yield return new WaitForEndOfFrame();
    if(i<0)continue;
    var old=RenderTexture.active;eye.targetTexture=buffer;eye.Render();RenderTexture.active=buffer;
    frame.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
    eye.targetTexture=null;RenderTexture.active=old;
    System.IO.File.WriteAllBytes(System.IO.Path.Combine(reviewDir,i.ToString("0000")+".jpg"),frame.EncodeToJPG(96));
   }
   RenderTexture.ReleaseTemporary(buffer);Destroy(frame);Application.Quit();yield break;
  }
  for(int i=1;i<=199;i++)if(District.RowSeat(i)){
   var exit=District.Landing(i);var p=exit;
   Test(city.Walk(ref p,exit),"landing "+i);
   float z=District.Chair(i).z;
   for(int k=50;k>=0;k--){float next=District.SeatPath(i,exit,k*.02f).z;Test(next>=z-.0001f,"stand "+i);z=next;}
  }
  for(int i=200;i<=209;i++){
   var ramp=District.RampExit(i);
   Test(city.Walk(ref ramp,ramp)&&(city.PassengerPoint(i)-District.Chair(i)-Vector3.up*District.LiftOf(i)).magnitude<.13f,"dock "+i);
  }
  yield return View("Platform",new(9.2f,6.08f,-15),new(18.3f,6.06f,-15),62);
  yield return View("Sled",new(16.13f,6.28f,-8.2f),new(18.11f,5.31f,-13.5f),53);
  yield return View("OuterSky",new(-6.07f,6.03f,0),new(-23,9.1f,0),60);
  yield return View("Nose",new(16.03f,5.47f,-8.28f),new(18.38f,5.16f,-12.59f),41);
  yield return View("Tail",new(21.7f,6.44f,-21.4f),new(18.3f,5.19f,-16.25f),53);
  for(int n=200;n<=209;n++){
   chair=n;pitch=yaw=0;blend=1;seatFocus=n;
   Phase(177);RideView();
   var c=eye.transform;
   Test(c.position.y>District.Deck+1.34f+District.LiftOf(n),"eye above yoke "+n);
   yield return View("Board"+n,c.position,c.position+c.forward,eye.fieldOfView);
  }
  yield return View("Shells",new(16.59f,6.34f,-11.07f),new(18.14f,5.04f,-13.86f),48);
  for(int n=200;n<210;n++)occupied.Add(n);
  for(int i=0;i<64;i++){Phase(177);yield return null;}
  Test(city.CushionDrop(203)>.015f&&city.CushionDrop(203)<.055f,"cushion load");
  var riders=new Rider[9];
  for(int i=0;i<riders.Length;i++){
   var r=riders[i]=new Rider(false,i+2);
   r.transform.SetPositionAndRotation(city.PassengerPoint(200+i),city.CarAttitude(200+i));
  }
  for(int j=0;j<45;j++){for(int i=0;i<9;i++)riders[i].Animate(0,200+i,0,0,1);yield return null;}
  chair=209;RideView();
  yield return View("FullTrain",eye.transform.position,eye.transform.position+eye.transform.forward,eye.fieldOfView);
  yield return View("Loaded",new(16.03f,5.67f,-8.28f),new(18.38f,5.33f,-12.59f),44);
  Phase(202.1f);
  for(int i=0;i<9;i++)riders[i].transform.SetPositionAndRotation(city.PassengerPoint(200+i),city.CarAttitude(200+i));
  RideView();
  yield return View("FullDescent",eye.transform.position,eye.transform.position+eye.transform.forward,eye.fieldOfView);
  foreach(var r in riders){r.Dispose();Destroy(r.transform.gameObject);}
  occupied.Clear();Phase(178);RideView();
  float best=0;chair=200;yaw=pitch=0;
  for(int k=0;k<1200;k++){
   float t=k*.05f;var v=District.RunPoint(t+.05f,out _)-District.RunPoint(t,out _);best=Max(best,v.magnitude*20);
   Test(v.magnitude<5,"curve speed "+t);
  }
  foreach(float t in new[]{5.2f,7.8f,9.1f,10.08f,12.52f,17.6f,20.1f,23.32f,25.21f,26.7f,29.36f,31.9f,34.8f,37.1f,39.5f,42.28f,44.57f,46.9f,49.4f,51.6f,56.7f}){
   Phase(193+t);RideView();
   var cam=eye.transform;
   yield return View("Run"+RoundToInt(t*100),cam.position,cam.position+cam.forward,eye.fieldOfView);
  }
  Test(chain&&chain.clip&&Abs(chain.clip.length-60)<.1f&&slipstream&&slipstream.clip,"ride clips");
  Phase(253);chair=0;blend=0;RideView();
  Test(!chain.isPlaying&&!slipstream.isPlaying,"brake");
  yield return View("SkyCouncil",new(0,6.13f,-36.64f),new(0,5.6f,-41.73f),68);
  foreach(int secs in new[]{34,145}){
   city.SyncFilm(secs);
   for(int f=0;f<480;f++){
    city.UpdateFilm(new Vector3(0,4.4f,34),false);yield return null;
    if(f>30&&city.PlayingFilm)break;
   }
   Test(city.PlayingFilm,"video "+secs);
   yield return View("Cinema"+secs,new(.03f,6.09f,31.85f),new(0,6.34f,38.71f),54);
  }
  city.DisposeFilm();
  var host=new Rider(true);
  host.transform.SetPositionAndRotation(new Vector3(0,0,9),Quaternion.Euler(0,180,0));
  for(int j=0;j<20;j++){host.Animate(0,0,0);yield return null;}
  yield return View("Pendant",new(.32f,1.36f,7.73f),new(0,1.23f,9),34);
  PixelDeparture.Burst(host.transform,eye.transform.position);
  host.Dispose();Destroy(host.transform.gameObject);
  yield return View("Departure",new(0,1.22f,6.5f),new(0,1.18f,9),53);
  storm.ServerWelcome();
  Test(storm.ServerArrival,"server greeting");
  Debug.Log("Orbit complete, peak "+best*3.6f+" km/h, failures "+failures);
  Application.Quit(failures);
 }
}
