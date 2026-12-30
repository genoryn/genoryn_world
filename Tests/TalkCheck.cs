public static class TestPTT {
 public static void Test(){
  using(var mic=new TalkInput((held,emit)=>{
   byte[] pcm=new byte[640];
   pcm[1]=100;pcm[3]=156;pcm[5]=20;
   emit(pcm); emit(pcm);
   while(held())Thread.Sleep(1);
  })){
   mic.SetGain(200);mic.Press();
   for(int i=0;i<2;i++){
    string b64=null;
    if(!SpinWait.SpinUntil(()=>mic.Read(out b64),1000))throw new Exception("gain input");
    byte[] buf=Convert.FromBase64String(b64);
    if(BitConverter.ToInt16(buf,0)!=32767||BitConverter.ToInt16(buf,2)!=-32768||buf[5]!=40)throw new Exception("gain or clipping");
   }
   Console.WriteLine("PASS input gain, saturation and unchanged source");
  }
  var opening=new ManualResetEventSlim();var finish=new ManualResetEventSlim();int count=0;
  using(var talk=new TalkInput((held,emit)=>{
   int call=Interlocked.Increment(ref count);
   if(call==1){opening.Set();finish.Wait(1200);}
   if(call==3)throw new Exception("device missing");
   byte[] data=new byte[640];data[0]=(byte)call;
   emit(data);
   while(held())Thread.Sleep(2);
  })){
   var watch=System.Diagnostics.Stopwatch.StartNew();
   talk.Press();
   if(!opening.Wait(1000))throw new Exception("worker failed");
   long time=watch.ElapsedMilliseconds;
   if(time>150)throw new Exception("blocking open");
   talk.Release();talk.Press();Thread.Sleep(240);
   if(talk.Ready)throw new Exception("open stalled");
   finish.Set();
   if(!SpinWait.SpinUntil(()=>talk.Ready,1000))throw new Exception("re-press failed");
   Thread.Sleep(20);
   if(!talk.Read(out var frame)||Convert.FromBase64String(frame)[0]!=2)throw new Exception("stale mic data");
   talk.Release();
   if(talk.Read(out _)||talk.Ready)throw new Exception("data after release");
   talk.Press();
   if(!SpinWait.SpinUntil(()=>talk.Failed,1000))throw new Exception("missing device");
   talk.Release();talk.Press();
   if(!SpinWait.SpinUntil(()=>talk.Ready,1000))throw new Exception("driver recovery");
   for(int i=0;i<500;i++){talk.Release();talk.Press();}
   talk.Release();
   Console.WriteLine("PASS PTT • press returned in "+time+" ms with 240 ms device delay, cancellation, retry and 500 toggles");
  }
 }
}
