using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Collections.Concurrent;

// Windows push-to-talk. Only the worker touches the selected input device.
// Every press is a separate generation so a slow driver cannot reopen a released mic.
internal sealed class TalkInput:IDisposable {
 const int Bytes=640; // 20 ms of mono 16 kHz PCM
 readonly ConcurrentQueue<(int token,string frame)> frames=new();
 readonly AutoResetEvent wake=new(false);
 readonly Action<Func<bool>,Action<byte[]>> capture;
 volatile bool done;
 int generation,started,failed;
 int gainPercent=100;
 public void SetGain(int percent)=>Volatile.Write(ref gainPercent,Math.Max(25,Math.Min(200,percent)));
 static string Encode(byte[] data,int percent,byte[] dest){
  if(percent==100)return Convert.ToBase64String(data);
  for(int i=0;i<data.Length;i+=2){
   int sample=(short)(data[i]|data[i+1]<<8);
   int adjusted=Math.Max(short.MinValue,Math.Min(short.MaxValue,sample*percent/100));
   dest[i]=(byte)(adjusted&255);dest[i+1]=(byte)((adjusted>>8)&255);
  }
  return Convert.ToBase64String(dest);
 }
 public bool Pressed=>(Volatile.Read(ref generation)&1)!=0;
 public bool Ready=>Pressed&&Volatile.Read(ref started)==Volatile.Read(ref generation);
 public bool Failed=>Pressed&&Volatile.Read(ref failed)==Volatile.Read(ref generation);
 public TalkInput(Action<Func<bool>,Action<byte[]>> source=null){
  capture=source??Capture;
  new Thread(Run){IsBackground=true,Name="PTT input"}.Start();
 }
 public void Press(){
  if(done||Pressed)return;
  Interlocked.Increment(ref generation);wake.Set();
 }
 public void Release(){
  if(!Pressed)return;
  Interlocked.Increment(ref generation);
  while(frames.TryDequeue(out _)){}
  wake.Set();
 }
 public bool Read(out string frame){
  while(frames.TryDequeue(out var item))if(item.token==Volatile.Read(ref generation)){frame=item.frame;return true;}
  frame=null;return false;
 }
 public void Dispose(){
  if(done)return;
  Release();done=true;try{wake.Set();}catch(ObjectDisposedException){}
 }
 void Run(){
  byte[] scaled=new byte[Bytes];
  for(;;){
   wake.WaitOne();
   if(done){wake.Dispose();return;}
   int key=Volatile.Read(ref generation);
   if((key&1)==0)continue;
   bool Held()=>!done&&Volatile.Read(ref generation)==key;
   try{
    capture(Held,data=>{
     if(!Held()||data.Length!=Bytes)return;
     Volatile.Write(ref started,key);
     while(frames.Count>=6)frames.TryDequeue(out _);
     frames.Enqueue((key,Encode(data,Volatile.Read(ref gainPercent),scaled)));
    });
   }catch(Exception){if(Held())Volatile.Write(ref failed,key);}
  }
 }
 [StructLayout(LayoutKind.Sequential,Pack=2)]
 struct Format{
  public ushort tag,channels;public uint rate,perSecond;public ushort align,bits,extra;
 }
 [StructLayout(LayoutKind.Sequential)]
 struct Header{
  public IntPtr data;public uint length,recorded;public UIntPtr user;
  public uint flags,loops;public IntPtr next;public UIntPtr reserved;
 }
 [DllImport("winmm.dll")]static extern uint waveInOpen(out IntPtr input,uint device,ref Format format,UIntPtr callback,UIntPtr instance,uint flags);
 [DllImport("winmm.dll")]static extern uint waveInPrepareHeader(IntPtr input,IntPtr buffer,uint size);
 [DllImport("winmm.dll")]static extern uint waveInUnprepareHeader(IntPtr input,IntPtr buffer,uint size);
 [DllImport("winmm.dll")]static extern uint waveInAddBuffer(IntPtr input,IntPtr buffer,uint size);
 [DllImport("winmm.dll")]static extern uint waveInStart(IntPtr input);
 [DllImport("winmm.dll")]static extern uint waveInReset(IntPtr input);
 [DllImport("winmm.dll")]static extern uint waveInClose(IntPtr input);
 static void Check(uint code){if(code!=0)throw new InvalidOperationException("Audio input error "+code);}
 volatile string endpoint="";
 public void Select(string key){Release();endpoint=key??"";}
 void Capture(Func<bool> held,Action<byte[]> emit){
  if(!held())return;
  var fmt=new Format{tag=1,channels=1,rate=16000,perSecond=32000,align=2,bits=16};
  var packets=new IntPtr[6];
  uint size=(uint)Marshal.SizeOf<Header>();
  int prepared=0;
  Check(waveInOpen(out var device,SoundDevices.Resolve(true,endpoint),ref fmt,UIntPtr.Zero,UIntPtr.Zero,0));
  try{
   for(int i=0;i<packets.Length;i++){
    if(!held())return;
    var ptr=packets[i]=Marshal.AllocHGlobal((int)size+Bytes);
    Marshal.StructureToPtr(new Header{data=ptr+(int)size,length=Bytes},ptr,false);
    Check(waveInPrepareHeader(device,ptr,size));prepared++;
    Check(waveInAddBuffer(device,ptr,size));
   }
   if(!held())return;
   Check(waveInStart(device));
   int current=0;var scratch=new byte[Bytes];
   int last=Environment.TickCount;
   while(held()){
    var ptr=packets[current];var header=Marshal.PtrToStructure<Header>(ptr);
    if((header.flags&1)==0){
     if(unchecked(Environment.TickCount-last)>2400)throw new TimeoutException();
     Thread.Sleep(3);continue;
    }
    last=Environment.TickCount;
    if(header.recorded==Bytes&&held()){
     Marshal.Copy(header.data,scratch,0,Bytes);emit(scratch);
    }
    if(!held())break;
    Check(waveInAddBuffer(device,ptr,size));current=(current+1)%packets.Length;
   }
   Array.Clear(scratch,0,scratch.Length);
  }finally{
   waveInReset(device);
   for(int i=0;i<packets.Length;i++){
    if(packets[i]==IntPtr.Zero)continue;
    if(i<prepared&&waveInUnprepareHeader(device,packets[i],size)!=0)continue;
    Marshal.FreeHGlobal(packets[i]);
   }
   waveInClose(device);
  }
 }
}
