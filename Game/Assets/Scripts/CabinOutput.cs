using System;
using System.Runtime.InteropServices;
using System.Threading;
using UnityEngine;

// Redirect just this player's final mix. The default path leaves Unity audio untouched.
// The mixer callback never opens devices, locks, allocates or waits for the driver.
public sealed class CabinOutput:MonoBehaviour {
 volatile Stream route;
 string endpoint="";
 public bool Failed=>route!=null&&route.failed;
 public bool Opening=>route!=null&&!route.ready&&!route.failed;
#if GNR_SOUND_REVIEW
 public int Packets=>route?.submitted??0;
 [NonSerialized] public volatile bool detectedSignal;
#endif
 public void Select(string key){
  endpoint=key??"";
  var next=endpoint==""?null:new Stream(endpoint,AudioSettings.outputSampleRate);
  var prev=route;route=next;prev?.Stop();
 }
 void ResetRoute(bool changed){if(endpoint!="")Select(endpoint);}
 void OnEnable(){AudioSettings.OnAudioConfigurationChanged+=ResetRoute;}
 void OnDisable(){AudioSettings.OnAudioConfigurationChanged-=ResetRoute;Select("");}
 void OnAudioFilterRead(float[] data,int channels){
  var active=route;
#if GNR_SOUND_REVIEW
  // Detect the mixed signal before silencing the review player on every output.
  if(active!=null)foreach(float sample in data)if(Math.Abs(sample)>.001f){detectedSignal=true;break;}
  Array.Clear(data,0,data.Length);
#endif
  if(active==null)return;
  active.Push(data,channels);
  Array.Clear(data,0,data.Length);
 }
 [StructLayout(LayoutKind.Sequential,Pack=2)]struct Format {
  public ushort tag,channels;public uint rate,perSecond;public ushort align,bits,extra;
 }
 [StructLayout(LayoutKind.Sequential)]struct Header {
  public IntPtr data;public uint length,recorded;public UIntPtr user;
  public uint flags,loops;public IntPtr next;public UIntPtr reserved;
 }
 [DllImport("winmm.dll")]static extern uint waveOutOpen(out IntPtr device,uint index,ref Format fmt,UIntPtr callback,UIntPtr instance,uint flags);
 [DllImport("winmm.dll")]static extern uint waveOutPrepareHeader(IntPtr device,IntPtr hdr,uint size);
 [DllImport("winmm.dll")]static extern uint waveOutUnprepareHeader(IntPtr device,IntPtr hdr,uint size);
 [DllImport("winmm.dll")]static extern uint waveOutWrite(IntPtr device,IntPtr hdr,uint size);
 [DllImport("winmm.dll")]static extern uint waveOutReset(IntPtr device);
 [DllImport("winmm.dll")]static extern uint waveOutClose(IntPtr device);
 sealed class Stream {
  const int Max=8192;
  readonly short[][] samples={new short[Max],new short[Max],new short[Max],new short[Max]};
  readonly int[] counts=new int[4];
  volatile int head,tail;
  volatile bool done;
  public volatile bool ready,failed;
  public volatile int submitted;
  readonly string key;readonly int rate;
  public Stream(string key,int rate){
   this.key=key;this.rate=rate;
   new Thread(Play){IsBackground=true,Name="Meridian output"}.Start();
  }
  public void Stop(){done=true;}
  static short S16(float v)=>(short)(v>=1?32767:v<=-1?-32767:v*32767f);
  public void Push(float[] src,int channels){
   if(!ready||done||failed||channels<1)return;
   int slot=head;
   if((slot+1)%4==tail)return;
   var dst=samples[slot];int at=0;
   if(src.Length/channels>Max/2){failed=true;return;}
   for(int i=0;i+channels<=src.Length;i+=channels){
    float left=src[i],right=channels>1?src[i+1]:left;
    if(channels>2){
     float centre=channels>=5?.707f*src[i+2]:0;
     left+=centre;right+=centre;
     for(int j=channels>=5?channels%2==0?4:3:2;j+1<channels;j+=2){left+=.55f*src[i+j];right+=.55f*src[i+j+1];}
    }
    dst[at++]=S16(left);dst[at++]=S16(right);
   }
   counts[slot]=at;head=(slot+1)%4;
  }
  static void Check(uint result){if(result!=0)throw new InvalidOperationException("Cannot open audio output");}
  void Play(){
   var buffers=new IntPtr[4];var used=new bool[4];
   IntPtr dev=IntPtr.Zero;var size=Marshal.SizeOf<Header>();int prepared=0;
   try{
    var fmt=new Format{tag=1,channels=2,rate=(uint)rate,perSecond=(uint)rate*4,align=4,bits=16};
    Check(waveOutOpen(out dev,SoundDevices.Resolve(false,key),ref fmt,UIntPtr.Zero,UIntPtr.Zero,0));
    for(int i=0;i<4;i++){
     var ptr=buffers[i]=Marshal.AllocHGlobal(size+2*Max);
     Marshal.StructureToPtr(new Header{data=ptr+size,length=Max*2},ptr,false);
     Check(waveOutPrepareHeader(dev,ptr,(uint)size));prepared++;
    }
    int j=0;ready=true;
    while(!done&&!failed){
     int slot=tail;
     if(slot==head){Thread.Sleep(2);continue;}
     var ptr=buffers[j];int wait=Environment.TickCount;
     while(used[j]&&!done&&(Marshal.PtrToStructure<Header>(ptr).flags&1)==0){
      if(unchecked(Environment.TickCount-wait)>1100)throw new TimeoutException();
      Thread.Sleep(2);
     }
     if(done)break;
     int count=counts[slot];Marshal.Copy(samples[slot],0,ptr+size,count);
     Marshal.WriteInt32(ptr,IntPtr.Size,count*2);
     Check(waveOutWrite(dev,ptr,(uint)size));submitted++;used[j]=true;j=(j+1)%4;
     tail=(slot+1)%4;
    }
   }catch(Exception){failed=true;}
   finally{
    ready=false;
    if(dev!=IntPtr.Zero)waveOutReset(dev);
    for(int i=0;i<4;i++)if(buffers[i]!=IntPtr.Zero){
     if(i<prepared&&waveOutUnprepareHeader(dev,buffers[i],(uint)size)!=0)continue;
     Marshal.FreeHGlobal(buffers[i]);
    }
    if(dev!=IntPtr.Zero)waveOutClose(dev);
   }
  }
 }
}
