using UnityEngine;
using System.IO;
using System.Collections;

// Isolated render test, no room connection and no accounts. Exactly 100
// animated models. The camera observes from the aisle.
public partial class Genoryn {
 IEnumerator LoadTrial(){
  Directory.CreateDirectory(reviewDir);
  eye.transform.position=new(.35f,1.78f,9.68f);
  eye.transform.LookAt(new Vector3(0,1.32f,30.5f));
  eye.fieldOfView=63;
  storm.sheltered=true;
  var people=new Person[100];
  for(int i=0;i<people.Length;i++){
   int seat=i==0?101:i;
   Vector3 p=District.Chair(seat);
   people[i]=new Person{id=i+1,hall=seat,keeper=i==0,x=p.x,y=p.y,z=p.z,yaw=District.Facing(seat)};
  }
  // Allow shader warmup before taking timings.
  for(int j=0;j<30;j++)yield return null;
  var start=Time.realtimeSinceStartupAsDouble;
  Crowd(people);
  Debug.Log( "Assembly trial • attach audio and presence for "+guests.Count+" visitors "+(Time.realtimeSinceStartupAsDouble-start).ToString("0.000")+" s");
  var times=new double[240];
  for(int i=0;i<300;i++){
   city.phase=410+Time.time;city.Animate();storm.train=city.velocity;
   if(i%6==0)Crowd(people);
   if(i==92)storm.Welcome();
   foreach(var g in guests.Values)g.Tick(eye.transform.position);
   yield return new WaitForEndOfFrame();
   double now=Time.realtimeSinceStartupAsDouble;
   if(i==59){
    int ready=0;
    foreach(var g in guests.Values)if(g.Ready)ready++;
    Debug.Log("Assembly trial • active models "+ready);
    if(ready!=100)Debug.LogError("Incomplete assembly");
   }
   if(i>=60)times[i-60]=(now-start)*1000;
   start=now;
  }
  System.Array.Sort(times);
  Debug.Log("Assembly trial • frame ms median "+times[120].ToString("0.00")+" p95 "+times[227].ToString("0.00")+" at "+Screen.width+"x"+Screen.height+" on "+SystemInfo.graphicsDeviceName);
  storm.Welcome(1.74f);
  yield return View("59-AssemblyTest",eye.transform.position,new(0,1.51f,30.5f),68);
  // Mirror the first crowd snapshot after a server-authorized assembly call.
  for(int i=1;i<people.Length;i++){
   var person=people[i];person.hall=0;person.z+=.61f;
  }
  Crowd(people);
  float elapsed=0,maximum=0;
  while(elapsed<1.35f){
   foreach(var guest in guests.Values){
    var prior=guest.body.position;
    guest.Tick(eye.transform.position);
    maximum=Mathf.Max(maximum,Vector3.Distance(prior,guest.body.position));
   }
   yield return null;elapsed+=Time.deltaTime;
  }
  int standing=0;
  foreach(var guest in guests.Values){
   if(!guest.keeper&&guest.hall==0&&Vector3.Distance(guest.body.position,guest.dest)<.015f)standing++;
  }
  if(standing!=99||guests[1].hall!=101||maximum>.4f)Debug.LogError("FAIL all rise");
  Debug.Log("ASSEMBLY standing "+standing+" / 99, largest step "+maximum);
  yield return View("60-Standing",new(.35f,1.78f,9.68f),new(0,1.51f,30.5f),68);
  yield return View("61-AllRise",new(.78f,1.83f,28.89f),new(0,1.42f,14),73);
  foreach(var g in guests.Values)g.Destroy();guests.Clear();Application.Quit();
 }
}
