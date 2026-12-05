using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
namespace DiskKeeper {
class GraphicsMemory {
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct Description {
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string Name;
  public uint Vendor,Device,Subsystem,Revision;public UIntPtr Dedicated,System,Shared;public uint Low,High,Flags;
 }
 [DllImport("dxgi.dll")]static extern int CreateDXGIFactory1(ref Guid iid,out IntPtr factory);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int Next(IntPtr self,uint index,out IntPtr adapter);
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int Describe(IntPtr self,out Description desc);
 static Delegate Method(IntPtr obj,int slot,Type type){return Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(obj),slot*IntPtr.Size),type);}
 readonly List<Description> adapters=new List<Description>();
 public GraphicsMemory(){IntPtr factory;var id=new Guid("770aae78-f26f-4dba-a829-253c83d1b387");if(CreateDXGIFactory1(ref id,out factory)<0)return;
  try{var next=(Next)Method(factory,12,typeof(Next));for(uint i=0;i<64;i++){IntPtr a;if(next(factory,i,out a)<0)break;try{Description d;if(((Describe)Method(a,10,typeof(Describe)))(a,out d)>=0&&(d.Flags&2)==0)adapters.Add(d);}finally{Marshal.Release(a);}}}finally{Marshal.Release(factory);}
 }
 static string Usage(InstanceDataCollectionCollection counters,string field,string id,ulong total){
  if(total==0)return "无独立容量";long used=0;bool found=false;if(counters!=null&&counters.Contains(field)){
   foreach(InstanceData sample in counters[field].Values)if(sample.InstanceName.StartsWith(id+"_phys_",StringComparison.OrdinalIgnoreCase)){used+=sample.RawValue;found=true;}}
  return (found?Core.Bytes(used):"不可用")+" / "+Core.Bytes((long)total)+(found?"  "+(100d*used/total).ToString("0.0")+"%":"");
 }
 public string[] Names{get{return adapters.Select(d=>d.Name).ToArray();}}
 public sealed class Reading {public string Load="不可用",Heat="不可用",Dedicated="不可用",Shared="不可用";}
 [StructLayout(LayoutKind.Sequential)]struct OpenAdapter{public uint Low,High,Handle;}
 [StructLayout(LayoutKind.Sequential)]struct Query{public uint Handle,Kind;public IntPtr Data;public uint Size;}
 [StructLayout(LayoutKind.Sequential)]struct AdapterPerf{public uint Index;public ulong Frequency,Maximum,Overclock,MemoryBandwidth,PcieBandwidth;public uint Fan,Power,Temperature;public byte PowerState;}
 [DllImport("gdi32.dll")]static extern int D3DKMTOpenAdapterFromLuid(ref OpenAdapter adapter);
 [DllImport("gdi32.dll")]static extern int D3DKMTQueryAdapterInfo(ref Query query);
 [DllImport("gdi32.dll")]static extern int D3DKMTCloseAdapter(ref uint handle);
 static string Temperature(Description d){
  var adapter=new OpenAdapter{Low=d.Low,High=d.High};try{if(D3DKMTOpenAdapterFromLuid(ref adapter)!=0)return "不可用";
   try{int size=Marshal.SizeOf(typeof(AdapterPerf));IntPtr data=Marshal.AllocHGlobal(size);
    try{Marshal.StructureToPtr(new AdapterPerf(),data,false);var q=new Query{Handle=adapter.Handle,Kind=62,Size=(uint)size,Data=data};
     if(D3DKMTQueryAdapterInfo(ref q)!=0)return "不可用";uint temp=((AdapterPerf)Marshal.PtrToStructure(data,typeof(AdapterPerf))).Temperature;
     return temp>0&&temp<1500?(temp/10d).ToString("0.#")+" °C":"不可用";
    }finally{Marshal.FreeHGlobal(data);}
   }finally{D3DKMTCloseAdapter(ref adapter.Handle);}
  }catch(EntryPointNotFoundException){return "不可用";}
 }
 static InstanceDataCollectionCollection Counters(string name){
  try{return new PerformanceCounterCategory(name).ReadCategory();}catch(InvalidOperationException){}catch(UnauthorizedAccessException){}catch(System.ComponentModel.Win32Exception){}return null;
 }
 Dictionary<string,CounterSample> previous=new Dictionary<string,CounterSample>(StringComparer.OrdinalIgnoreCase);
 public Reading Sample(int index){
  var result=new Reading();if(index<0||index>=adapters.Count)return result;var d=adapters[index];
  string id="luid_0x"+d.High.ToString("x8")+"_0x"+d.Low.ToString("x8");
  var memory=Counters("GPU Adapter Memory");result.Dedicated=Usage(memory,"Dedicated Usage",id,d.Dedicated.ToUInt64());result.Shared=Usage(memory,"Shared Usage",id,d.Shared.ToUInt64());result.Heat=Temperature(d);
  var engines=Counters("GPU Engine");var now=new Dictionary<string,CounterSample>(StringComparer.OrdinalIgnoreCase);var totals=new Dictionary<string,double>(StringComparer.OrdinalIgnoreCase);
  if(engines!=null&&engines.Contains("Utilization Percentage"))foreach(InstanceData e in engines["Utilization Percentage"].Values){
   int pos=e.InstanceName.IndexOf(id+"_phys_",StringComparison.OrdinalIgnoreCase);if(pos<0)continue;
   string key=e.InstanceName.Substring(pos);CounterSample old;now[e.InstanceName]=e.Sample;
   if(!previous.TryGetValue(e.InstanceName,out old)||old.TimeStamp100nSec>=e.Sample.TimeStamp100nSec)continue;
   double value=CounterSample.Calculate(old,e.Sample),sum;totals.TryGetValue(key,out sum);totals[key]=sum+value;
  }
  result.Load=totals.Count>0?Math.Min(100,totals.Values.Max()).ToString("0.#")+"%":now.Count>0?"采样中":"不可用";previous=now;return result;
 }
}
}