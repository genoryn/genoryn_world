using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

// Use endpoint identities rather than a transient device number across reconnects.
internal static class SoundDevices {
 public readonly struct Item {
  public readonly uint index;
  public readonly string name,key;
  public Item(uint i,string n,string k){index=i;name=n;key=k;}
 }
 [DllImport("winmm.dll")]static extern uint waveInGetNumDevs();
 [DllImport("winmm.dll")]static extern uint waveOutGetNumDevs();
 [DllImport("winmm.dll")]static extern uint waveInGetDevCapsW(UIntPtr index,IntPtr caps,uint bytes);
 [DllImport("winmm.dll")]static extern uint waveOutGetDevCapsW(UIntPtr index,IntPtr caps,uint bytes);
 [DllImport("winmm.dll")]static extern uint waveInMessage(IntPtr dev,uint msg,IntPtr first,IntPtr second);
 [DllImport("winmm.dll")]static extern uint waveOutMessage(IntPtr dev,uint msg,IntPtr first,IntPtr second);
 public static Item[] List(bool mic){
  var items=new List<Item>{new Item(uint.MaxValue,"Windows default","")};
  var mem=Marshal.AllocHGlobal(4096);
  try{
   int n=(int)Math.Min(256u,mic?waveInGetNumDevs():waveOutGetNumDevs());
   for(int i=0;i<n;i++){
    var id=new UIntPtr((uint)i);
    if((mic?waveInGetDevCapsW(id,mem,80):waveOutGetDevCapsW(id,mem,84))!=0)continue;
    string name=Marshal.PtrToStringUni(mem+8,32).TrimEnd('\0').Trim();
    if(name.Length==0)continue;
    uint Msg(uint code,int bytes)=>mic?waveInMessage((IntPtr)i,code,mem,(IntPtr)bytes):waveOutMessage((IntPtr)i,code,mem,(IntPtr)bytes);
    string key="";
    if(Msg(0x80D,0)==0){
     int length=Marshal.ReadInt32(mem);
     if(length>=4&&length<=4096&&Msg(0x80C,length)==0)
      key=Marshal.PtrToStringUni(mem,length/2).TrimEnd('\0');
    }
    if(key=="")key="name:"+name;
    int copy=1;
    foreach(var item in items)if(item.name==name||item.name.StartsWith(name+"  #",StringComparison.Ordinal))copy++;
    if(copy>1){name+="  #"+copy;if(key.StartsWith("name:"))key+="#"+copy;}
    items.Add(new Item((uint)i,name,key));
   }
  }catch(DllNotFoundException){}finally{Marshal.FreeHGlobal(mem);}
  return items.ToArray();
 }
 public static uint Resolve(bool mic,string key){
  if(string.IsNullOrEmpty(key))return uint.MaxValue;
  foreach(var item in List(mic))if(item.key==key)return item.index;
  throw new InvalidOperationException("Selected audio device disconnected");
 }
}
