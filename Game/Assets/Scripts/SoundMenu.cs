using System;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Genoryn {
 bool soundOpen,micAvailable=true;
 SoundDevices.Item[] microphones,outputs;
 string inKey="",outKey="",soundNote="";
 int inSlot,outSlot,micGain;
 TalkInput probe;
 CabinOutput output;
 AudioSource audition;
 AudioClip auditionClip;
 float[] testSamples;
 int captured;
 float level,listenStarted,lastPeak;
 bool testing;
 Font deviceFont;
 GUIStyle deviceStyle;
 void StartSound(){
  input=new TalkInput();probe=new TalkInput();
  output=eye.GetComponentInChildren<AudioListener>().gameObject.AddComponent<CabinOutput>();
  audition=gameObject.AddComponent<AudioSource>();
  audition.playOnAwake=false;audition.spatialBlend=0;audition.priority=1;audition.volume=.78f;
  inKey=PlayerPrefs.GetString("VoiceCaptureEndpoint","");
  outKey=PlayerPrefs.GetString("PlayerOutputEndpoint","");
  SetGain(PlayerPrefs.GetInt("MicGainPercent",100),false);
  RefreshSound();
 }
 void SetGain(int value,bool persist=true){
  micGain=Clamp(value,25,200);
  input.SetGain(micGain);probe.SetGain(micGain);
  if(persist){PlayerPrefs.SetInt("MicGainPercent",micGain);PlayerPrefs.Save();}
 }
 void RefreshSound(){
  CancelPreview();PauseMic();
  microphones=SoundDevices.List(true);outputs=SoundDevices.List(false);
  inSlot=Array.FindIndex(microphones,v=>v.key==inKey);
  outSlot=Array.FindIndex(outputs,v=>v.key==outKey);
  micAvailable=inSlot>=0&&microphones.Length>1;
  input.Select(inKey);probe.Select(inKey);
  output.Select(outKey);
  deviceFail=0;soundNote="";
 }
 void Choose(bool mic,int delta){
  CancelPreview();PauseMic();soundNote="";
  if(mic){
   inSlot=inSlot<0?0:(inSlot+delta+microphones.Length)%microphones.Length;
   inKey=microphones[inSlot].key;micAvailable=microphones.Length>1;
   input.Select(inKey);probe.Select(inKey);deviceFail=0;
   PlayerPrefs.SetString("VoiceCaptureEndpoint",inKey);
  }else{
   outSlot=outSlot<0?0:(outSlot+delta+outputs.Length)%outputs.Length;
   outKey=outputs[outSlot].key;
   output.Select(outKey);
   PlayerPrefs.SetString("PlayerOutputEndpoint",outKey);
  }
  PlayerPrefs.Save();
 }
 void StopSound(){CancelPreview();probe?.Dispose();if(output)output.Select("");}
 void CloseSound(){soundOpen=false;CancelPreview();}
 void CancelPreview([System.Runtime.CompilerServices.CallerMemberName] string reason=""){
#if GNR_SOUND_REVIEW
  if(testing||auditionClip)Debug.Log("Stop preview via "+reason);
#endif
  testing=false;probe?.Release();
  if(audition)audition.Stop();
  if(auditionClip){audition.clip=null;Destroy(auditionClip);auditionClip=null;}
  if(testSamples!=null){Array.Clear(testSamples,0,testSamples.Length);testSamples=null;}
  level=0;captured=0;
 }
 void PlayCheck(float[] samples,int rate,int channels,string name){
  auditionClip=AudioClip.Create(name,samples.Length/channels,channels,rate,false);
  auditionClip.SetData(samples,0);audition.clip=auditionClip;audition.Play();
 }
 void BeginPreview(bool mic){
  CancelPreview();PauseMic();soundNote="";
  if(output.Opening){soundNote="Wait for the output, then test again.";return;}
  if(output.Failed||outSlot<0||outputs.Length==1){soundNote="Select a connected output first.";return;}
  if(mic){
   if(!micAvailable){soundNote="Select a connected microphone first.";return;}
   testing=true;listenStarted=Time.unscaledTime;
   testSamples=new float[48000];probe.Press();
  }else{
   const int rate=24000;
   var samples=new float[rate*2];
   for(int i=0;i<rate;i++){
    float t=i/(float)rate;
    int right=t>=.5f?1:0;
    samples[2*i+right]=.19f*Sin(t*2*PI*(right==1?740:554))*Pow(Sin(2*PI*t),2);
   }
   soundNote="Output test   /   Left, then right";PlayCheck(samples,rate,2,"Stereo check");
  }
 }
 void SoundUpdate(){
  if(!soundOpen)return;
  if(!menu||removal!=null){CloseSound();return;}
#if !GNR_SOUND_REVIEW
  if(!Application.isFocused&&(testing||auditionClip)){CancelPreview();return;}
#endif
  if(output.Failed&&(testing||auditionClip)){CancelPreview();return;}
  if(auditionClip&&!audition.isPlaying){CancelPreview();soundNote="Test complete. Nothing was sent.";return;}
  if(!testing)return;
  if(probe.Failed||Time.unscaledTime-listenStarted>6){
   CancelPreview();soundNote="No input. Check the device and Windows mic access.";return;
  }
  if(Time.unscaledTime-lastPeak>.075f)level*=Exp(-9*Time.unscaledDeltaTime);
  while(probe.Read(out string frame)){
   var pcm=Convert.FromBase64String(frame);
   for(int j=0;j<pcm.Length;j+=2){
    float value=(short)(pcm[j]|(pcm[j+1]<<8))/32768f;
    testSamples[captured++]=value;
    if(Abs(value)>=level){level=Abs(value);lastPeak=Time.unscaledTime;}
   }
   if(captured>=testSamples.Length){
    testing=false;probe.Release();
    float peak=0;foreach(float f in testSamples)peak=Max(peak,Abs(f));
    if(peak<.0001f){CancelPreview();soundNote="No signal. Check the mic mute switch.";return;}
    PlayCheck(testSamples,16000,1,"Local microphone check");
    Array.Clear(testSamples,0,testSamples.Length);testSamples=null;
    soundNote="Playing your recording locally";break;
   }
  }
 }
 void SoundPanel(){
  const float x=749;
  Words("Audio devices",x,114,365,28,true);
  if(DeckButton(new(x+366,115,123,35),"Refresh"))RefreshSound();
  Words("Your settings apply only to Genoryn World.",x,157,490,15,true,mutedText);
  if(deviceStyle==null){
   deviceFont=Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI","Arial","Sylfaen"},17);
   deviceStyle=new GUIStyle(GUI.skin.label){font=deviceFont,fontSize=17,alignment=TextAnchor.MiddleCenter,clipping=TextClipping.Clip,richText=false};
   deviceStyle.normal.textColor=signal;
  }
  void Selector(float y,string label,bool mic){
   var devices=mic?microphones:outputs;
   int selected=mic?inSlot:outSlot;
   string value=selected<0?"Disconnected — choose a device":devices.Length==1?"No device found":devices[selected].name;
   Words(label,x,y,350,13,false,mutedText);
   Words(selected<0?"":(selected+1)+" / "+devices.Length,x+407,y,82,13,false,mutedText,true);
   GUI.Label(new Rect(x+50,y+30,389,41),value,deviceStyle);
   if(devices.Length>1||selected<0){
    if(DeckButton(new(x,y+30,46,41),"<"))Choose(mic,-1);
    if(DeckButton(new(x+443,y+30,46,41),">"))Choose(mic,1);
   }
  }
  Selector(197,"MICROPHONE",true);
  Selector(284,"HEADPHONES  /  SPEAKERS",false);
  Words("MIC GAIN",x,373,160,13,false,mutedText);
  Words(micGain+"%",x+165,368,88,19,true,signal);
  if(micGain>25&&DeckButton(new(x+276,365,47,33),"-"))SetGain(micGain-25);
  if(DeckButton(new(x+331,365,103,33),"Reset"))SetGain(100);
  if(micGain<200&&DeckButton(new(x+442,365,47,33),"+"))SetGain(micGain+25);
  Plate(new(x,410,489,1),stroke);
  Words("Record 3 seconds, then listen back. Only you hear it.",x,425,490,15,true,mutedText);
  string status=output.Failed?"Output unavailable. Select another device or refresh.":output.Opening?"Opening output…":testing?(probe.Ready?"Speak now    /    "+(captured/16000f).ToString("0.0")+" s":"Opening microphone…"):soundNote;
  if(status=="")status="Hold F in the world to speak.";
  Words(status,x,464,489,16,true,testing?activeMint:signal);
  for(int j=0;j<39;j++){
   float v=testing?Clamp01((20*Log10(Max(.0001f,level))+55)/55):0;
   Plate(new(x+j*12.6f,502,10,15),j<39*v?(j>=36?new Color(1,.57f,.42f):activeMint):stroke);
  }
  if(testing)Plate(new(x,521,489*captured/48000f,2),signal);
  if(testing||auditionClip){
   if(DeckButton(new(x,540,489,43),"Stop test")){CancelPreview();soundNote="Test stopped.";}
  }else{
   if(DeckButton(new(x,540,237,43),"Test microphone",true))BeginPreview(true);
   if(DeckButton(new(x+252,540,237,43),"Test output"))BeginPreview(false);
  }
  if(DeckButton(new(x,598,489,37),"Back to voice & passengers")){CloseSound();agendaOpen=false;}
 }
}
