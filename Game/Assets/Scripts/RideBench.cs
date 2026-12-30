using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
public partial class Genoryn {
 // Offline only. Repeat the same sequence of new block tips while the camera is moving.
 IEnumerator RideBench(){
  if(Env("PERF")=="3"){yield return MotionStudy();yield break;}
  if(Env("PERF")=="2"){
   for(int i=0;i<45;i++)yield return null;
   self=1;
   for(int k=0;k<2;k++){
    keeper=k!=0;yaw=keeper?90:-90;pitch=17;
    player=new Vector3(keeper?5.33f:-5.33f,0,MirrorZ);
    yield return new WaitForSecondsRealtime(.86f);
    yield return Proof(keeper?"Zarazi.png":"Passenger.png");
   }
   player=District.spawn;yaw=0;pitch=2;keeper=false;
   var now=System.DateTimeOffset.Now;
   string At(int mins)=>now.AddMinutes(mins).ToUnixTimeSeconds().ToString();
   ReceiveAgenda(new Envelope("agenda"){names=new[]{
    At(18),"Assembly Hall","Genoryn • Network briefing","ALL PASSENGERS",
    At(119),"Marketing","Community launch and partner introductions","INVITATION",
    At(540),"Engineering","Roadmap review and developer roundtable","PUBLIC",
    At(2400),"Studio 01","Community design review","INVITATION"}});
   menu=agendaOpen=true;deckOpened=Time.unscaledTime;
   yield return new WaitForSecondsRealtime(.4f);yield return Proof("Schedule.png");
   menu=true;displayOpen=true;yield return null;yield return Proof("Graphics.png");displayOpen=false;
   menu=true;agendaPage=1;yield return null;yield return Proof("Schedule2.png");
   menu=true;agenda=System.Array.Empty<string>();yield return null;yield return Proof("Empty.png");
   self=0;Application.Quit();yield break;
  }
  var raw=Resources.Load<TextAsset>("Archive").text;
  for(int i=0;i<80;i++)yield return null;
  var timings=new System.Collections.Generic.List<float>();
  int cycle=0;double start=Time.realtimeSinceStartupAsDouble,prev=start;
  while(Time.realtimeSinceStartupAsDouble-start<12){
   var t=Time.realtimeSinceStartupAsDouble;
   timings.Add((float)((t-prev)*1000));prev=t;
   if(t-start>cycle*2+.35&&cycle<6){
    var state=JsonUtility.FromJson<Snapshot>(raw);
    state.live=true;state.height+=cycle;state.hash=cycle.ToString();
    for(int j=0;j<state.towers.Length;j++)state.towers[j].shares+=cycle;
    city.QueueWorld(state);cycle++;
    Debug.Log("Perf apply "+cycle+" ms "+((Time.realtimeSinceStartupAsDouble-t)*1000).ToString("F2"));
   }
   yield return null;
  }
  if(city.current.hash!="5")Debug.LogError("FAIL final geometry did not arrive");
  timings.Sort();int n=timings.Count;
  Debug.Log($"Perf frames {n} median {timings[n/2]:F2} p99 {timings[(int)(n*.99)]:F2} max {timings[n-1]:F2} over40 {timings.FindAll(x=>x>40).Count}");
  Application.Quit();
 }
}
