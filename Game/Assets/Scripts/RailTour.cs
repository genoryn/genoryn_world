using UnityEngine;
using Unity.Collections;
using System.IO;
using System.Collections;
public partial class Genoryn{
 // Isolated capture mode. Never joins a social room or reads the microphone.
 IEnumerator Film(){
  Directory.CreateDirectory(reviewDir);
  const int w=1920,h=1080,fps=30;
  bool lounge=Env("FILM")=="4";
  bool cast=Env("FILM")=="2",panorama=Env("FILM")=="3"||lounge;
  if(panorama)storm.muted=true;
  if(cast)storm.muted=true; // The cast reel records only the actual effects and the private greeting.
  Time.captureFramerate=fps;
  var rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
  var tex=new Texture2D(w,h,TextureFormat.RGB24,false);
  eye.enabled=false;eye.targetTexture=rt;
  var host=new Rider(true);
  var guest=new Rider(false);
  var second=new Rider(false);
  host.transform.SetPositionAndRotation(District.Chair(101),Quaternion.Euler(0,180,0));
  guest.transform.SetPositionAndRotation(District.Chair(91),Quaternion.identity);
  second.transform.SetPositionAndRotation(District.Chair(96),Quaternion.identity);
  using var stream=File.Create(Path.Combine(reviewDir,"track.f32"));
  bool audio=AudioRenderer.Start();
  Debug.Log("Recording audio "+audio+" "+AudioSettings.outputSampleRate+" "+AudioSettings.speakerMode);
  storm.flashAt=Time.time+39.82f;
  Vector3 liftCam=default,liftAim=default;
  if(cast){second.transform.gameObject.SetActive(false);storm.Greet();storm.reviewRain=.85f;}
  if(panorama){
   host.transform.gameObject.SetActive(false);guest.transform.gameObject.SetActive(false);second.transform.gameObject.SetActive(false);
   storm.reviewRain=lounge?1.26f:.86f;
  }
  for(int frame=0;frame<(panorama?450:cast?600:1260);frame++){
   int shot=frame/90;float t=(frame%90)/90f;
   void Look(Vector3 pos,Vector3 aim,float angle){
    eye.transform.position=pos;eye.transform.LookAt(aim);eye.fieldOfView=angle;
   }
   if(lounge){
    float eased=t*t*(3-2*t);
    city.phase=shot==0?535+3*t:shot==1?209+3*t:shot==4?538+3*t:210+3*t;
    storm.sheltered=shot!=0&&shot!=4;
    Vector3 at=District.Chair(145)+Vector3.up*1.33f;
    switch(shot){
     case 0:Look(new(-28+9*t,11.8f-3*t,66+8*t),new(0,4,45),49);break;
     case 1:Look(new(-2.36f+2.18f*t,5.91f,40.81f+1.3f*t),new(4.13f,5.58f,45.77f),70);break;
     case 2:Look(new(6.96f-.35f*t,5.58f+.16f*t,44.62f-.59f*t),new(5.31f,5.24f,41.94f),55);break;
     case 3:Look(at,at+Quaternion.Euler(-16+19*eased,54+39*eased,0)*Vector3.forward,74);break;
     default:Look(new(22.65f+t,6.03f,-15+1.25f*t),new(333,125-101*eased,23),72-6*t);break;
    }
   }else if(panorama){
    float eased=t*t*(3-2*t);
    city.phase=shot<2?536+frame/30f:shot==2?210+3*t:shot==3?407+3*t:533+3*t;
    storm.sheltered=shot==2||shot==3;
    switch(shot){
     case 0:Look(new(-29+10*t,11.21f-3*t,66.14f+8.4f*t),new(0,3.75f,47.5f),47);break;
     case 1:Look(new(-22-5*t,9.57f+7*t,-74+8*t),new(0,3.6f,-44),47);break;
     case 2:Look(new(1.34f+t,6.06f,46.3f+.52f*eased),new(14.25f,5.84f,53.3f-5*eased),79);break;
     case 3:Look(new(-.29f+t,6.08f,-43.7f-t),new(14,9.46f-4.45f*eased,-50.2f),84);break;
     default:Look(new(23.27f+t*1.12f,6.05f,-17.8f+t*4),new(311,28,39-52*t),62-8*t);break;
    }
   }else if(cast){
    // Show a shortened stop by cutting across the dwell, preserving the live timing of both cues.
    float time=frame/(float)fps;
    city.phase=time<11?501.6f+time:Mathf.Repeat(588+time,600);
    storm.sheltered=time<9||time>=12;
    if(time<6){
     host.transform.SetPositionAndRotation(new(.57f,0,-24),Quaternion.Euler(0,199,0));
     guest.transform.SetPositionAndRotation(new(-.58f,0,-24),Quaternion.Euler(0,158,0));
     if(time<3)Look(new(-.32f+.55f*t,1.35f,-27.44f+t*.47f),new(0,1.04f+.10f*t,-24),39);
     else Look(new(-.27f+t*.66f,1.651f,-25.83f+.21f*t),new(.57f,1.544f,-24),33);
    }else if(time<9){
     Look(new(31+4*t,10.5f,67-8*t),new(.4f,3,22-4*t),63);
    }else if(time<12){
     host.transform.SetPositionAndRotation(new(21.53f,4.4f,-14.6f),Quaternion.Euler(0,-94,0));
     guest.transform.SetPositionAndRotation(new(22.22f,4.4f,-15.83f),Quaternion.Euler(0,-68,0));
     Look(new(18.38f+t*.57f,5.9f,-15.52f+.47f*t),new(21.51f,5.66f,-15),40);
    }else if(time<15){
     host.transform.SetPositionAndRotation(District.Chair(101),Quaternion.Euler(0,180,0));
     guest.transform.SetPositionAndRotation(District.Chair(1),Quaternion.identity);
     Look(new(1.09f-.73f*t,1.66f,27.1f+.68f*t),new(0,1.577f,30.5f),38);
    }else if(time<17.5f){
     Look(new(1-.62f*t,6.04f,43.55f),new(0,4.24f,76),67);
    }else{
     t=(time-17.5f)/2.5f;
     storm.sheltered=false;
     Look(new(37,11.2f-t*4,69-17*t),new(.6f,3.7f,21-10*t),55);
    }
    host.Animate(0,time<12?0:101,0);guest.Animate(0,time<12?0:1,0);
   }else{
   storm.sheltered=shot==1||shot==2||shot==3||shot==4||shot==5||shot==6||shot==9;
   if(frame==262)storm.Welcome();
   switch(shot){
    case 0:
     city.phase=368+3*t;
     Look(new(37,11.2f-t*4,69-17*t),new(.6f,3.7f,21-10*t),55);break;
    case 1:
     if(frame==90){
      var snap=JsonUtility.FromJson<Snapshot>(Resources.Load<TextAsset>("Archive").text);
      snap.nodes++;city.Apply(snap);city.arrival=Time.time-3.5f;
     }
     city.phase=346+3*t;
     Look(new(-1.19f+1.7f*t,1.78f,-22.39f+t*1.27f),new(.3f,1.58f,-14),62);break;
    case 2:
     city.phase=74+3*t;Look(new(6.22f+.42f*t,6.06f,5.53f+1.1f*t),new(157,-15,-44+39*t),64);break;
    case 3:
     city.phase=403+3*t;Look(new(.14f,1.63f,9.5f+t*4.1f),new(0,1.43f,30.5f),61);break;
    case 4:
     city.phase=406+3*t;Look(new(.46f+t*1.24f,1.52f,26.29f+.94f*t),new(0,1.49f,30.5f),49);break;
    case 5:
     city.phase=415+3*t;Look(new(-5.24f,1.77f,-20.8f+t*2.54f),new(-6.31f,1.97f,-15.36f),74);break;
    case 6:
     city.phase=26+3*t;Look(new(1-.55f*t,6.04f,43.55f),new(0,4.24f,76),67);break;
    case 7:
     city.phase=503+3*t;Look(new(29,11+t*1.67f,-60+6*t),new(0,4,-21+4*t),61);break;
    case 8:
     city.phase=506+3*t;Look(new(34,11,67-6*t),new(.4f,3,24-4*t),63);break;
    case 9:
     city.phase=509+3*t;Look(new(3.1f+.87f*t,6.01f,-15.3f),new(16,5.89f,-15),68);break;
    case 10:
     city.phase=512+3*t;Look(new(6.41f+7.8f*t,6.03f,-15),new(27,5.75f,-15),71);
     if(frame%12==0)storm.Step(frame/12,t>.29f,false);
     break;
    case 11:
     city.phase=538.5f+3*t;
     float f=(city.phase-540)*Mathf.PI/15;
     Look(new(28+3*t,15.6f,9),new(39+6*Mathf.Sin(f),13.1f+1.35f*Mathf.Sin(f),6+11*Mathf.Cos(f)),42);break;
    case 12:
     city.phase=535+3*t;
     if(frame==1080){city.Animate();liftCam=city.LiftView(out liftAim);}
     Look(liftCam+Vector3.right*(4*t),liftAim-Vector3.up*(2*t),64);break;
    default:
     city.phase=539+3*t;Look(new(22.94f+t*1.82f,6.13f,-14+t*1.1f),new(330,-8,0),59-13*t);break;
   }
   host.Animate(0,101,frame>=261?5:0);guest.Animate(0,91,0);second.Animate(0,96,0);
   }
   city.Animate();storm.train=city.velocity;storm.servicePhase=city.phase;
   yield return new WaitForEndOfFrame();
   if(audio){
    int count=AudioRenderer.GetSampleCountForCaptureFrame();
    if(count>0){
     var samples=new NativeArray<float>(count*2,Allocator.Temp);
     if(AudioRenderer.Render(samples)){
      byte[] bytes=new byte[count*8];System.Buffer.BlockCopy(samples.ToArray(),0,bytes,0,bytes.Length);stream.Write(bytes,0,bytes.Length);
     }
     samples.Dispose();
    }
   }
   var previous=RenderTexture.active;eye.Render();RenderTexture.active=rt;
   tex.ReadPixels(new Rect(0,0,w,h),0,0,false);tex.Apply(false);
   RenderTexture.active=previous;
   File.WriteAllBytes(Path.Combine(reviewDir,frame.ToString("D4")+".jpg"),tex.EncodeToJPG(96));
  }
  if(audio)AudioRenderer.Stop();
  stream.Flush();host.Dispose();guest.Dispose();second.Dispose();
  eye.targetTexture=null;rt.Release();Destroy(tex);Time.captureFramerate=0;
  Debug.Log("Carriage tour complete");
  Application.Quit();
 }
}
