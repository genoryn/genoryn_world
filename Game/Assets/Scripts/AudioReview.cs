#if GNR_SOUND_REVIEW
using UnityEngine;
using System.Collections;
using System.Threading;
using System.IO;
public partial class Genoryn {
 IEnumerator CheckSoundDeck(){
  string path=Env("PROOF");
  void Check(bool b,string s){if(!b)Debug.LogError("FAIL "+s);else Debug.Log("PASS "+s);}
  IEnumerator Snap(string name){
   yield return new WaitForEndOfFrame();
   Texture2D pic=ScreenCapture.CaptureScreenshotAsTexture();
   File.WriteAllBytes(Path.Combine(path,name+".png"),pic.EncodeToPNG());Destroy(pic);
  }
  AudioListener.volume=0;Debug.Log("Display "+Screen.width+" x "+Screen.height);
  float deadline=Time.realtimeSinceStartup+5;
  while(self==0&&Time.realtimeSinceStartup<deadline)yield return null;
  Check(self!=0,"connected");
  if(self==0){Application.Quit(1);yield break;}
  yield return new WaitForSecondsRealtime(.2f);
  menu=true;soundOpen=true;
  Debug.Log("Devices mic "+(microphones.Length-1)+" output "+(outputs.Length-1));
  yield return Snap("devices");
  if(outputs.Length>1){
   output.Select(outputs[1].key);
   deadline=Time.realtimeSinceStartup+3;
   while(output.Opening&&Time.realtimeSinceStartup<deadline)yield return null;
   AudioListener.volume=1;
   BeginPreview(false);
   yield return new WaitForSecondsRealtime(.55f);
   Check(audition.isPlaying&&output.detectedSignal,"stereo output test and non-silent mix");
   CancelPreview();AudioListener.volume=0;
   Debug.Log("Output packets "+output.Packets);
   Check(output.Packets>0&&!output.Failed,"final mixer sends PCM to selected device");
   output.Select("");
  }
  probe.Dispose();
  probe=new TalkInput((held,emit)=>{
   byte[] sound=new byte[640];for(int i=1;i<640;i+=2)sound[i]=17;
   while(held()){emit(sound);Thread.Sleep(20);}
  });
  micAvailable=true;SetGain(150,false);
  BeginPreview(true);
  yield return new WaitForSecondsRealtime(.71f);
  Debug.Log("Meter "+level+" captured "+captured+" note "+soundNote);
  Check(testing&&Mathf.Abs(level-17f*256f*1.5f/32768f)<.0001f&&captured>0&&input.Pressed==false,"private meter");
  yield return Snap("mic");
  deadline=Time.realtimeSinceStartup+5;
  while(testing&&Time.realtimeSinceStartup<deadline)yield return null;
  Debug.Log("Replay "+soundNote+" samples "+captured+" test "+testing+" clip "+(auditionClip!=null)+" mic "+probe.Pressed+" input "+input.Pressed+" playing "+audition.isPlaying);
  Check(audition.isPlaying&&!probe.Pressed&&!input.Pressed&&auditionClip.samples==48000,"private replay");
  yield return new WaitForSecondsRealtime(.25f);
  Check(auditionClip&&audition.timeSamples>0,"preview clock advancing");
  CloseSound();menu=false;
  Check(!audition.isPlaying&&testSamples==null&&!probe.Pressed,"stop preview on close");
  int n=0;
  foreach(var key in new[]{KeyCode.Return,KeyCode.KeypadEnter}){
   OpenChat();yield return null;yield return null;
   draft=n==0?"გამარჯობა, Genoryn!":"Hello, Meridian!";
   yield return null;
   if(n==0)yield return Snap("writing");
   string expected=draft;
   ChatEvent(new Event{type=EventType.KeyDown,keyCode=key});
   Check(submitChat,"IMGUI queued "+key);RequestChat();
   deadline=Time.realtimeSinceStartup+2;
   while(chat.Count==n&&Time.realtimeSinceStartup<deadline)yield return null;
   yield return new WaitForSecondsRealtime(.12f);
   n++; Debug.Log("Chat count "+chat.Count+" notice "+chatNotice+" writing "+writing+" queued "+submitChat);
   Check(chat.Count==n&&chat[n-1].line==expected&&!writing&&pendingLine==null,"chat echo "+key);
  }
  OpenChat();draft="Retry sample";RequestChat();
  deadline=Time.realtimeSinceStartup+2;
  while(retryLine==""&&Time.realtimeSinceStartup<deadline)yield return null;
  OpenChat();
  Check(writing&&draft=="Retry sample"&&pendingLine==null&&chat.Count==2,"rejected chat preserves draft");
  CloseChat();chatNotice="";
  yield return Snap("chat");
  Check(OnAir,"server seat authorized");
  yield return Snap("host");
  Debug.Log("SOUND REVIEW COMPLETE");Application.Quit();
 }
}
#endif
