public static class TestPTT {
 public static void Test(){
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
