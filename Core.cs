using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using System.Security.Cryptography;
using System.Threading;

namespace DiskKeeper {
class Entry {
 public string Path, Note; public long Size, Stamp; public bool Folder, Temp;
 public List<Entry> Children;
}
class Plan {
 public string Kind, Source, Other, ExpectedIdentity; public long Size, Stamp;
 public override string ToString(){return Kind+"  "+Core.Bytes(Size)+"  "+Source+"   →   "+Other;}
}
static class Core {
 public static string Bytes(long n){return n>=1073741824?(n/1073741824d).ToString("0.00")+" GB":n>=1048576?(n/1048576d).ToString("0.0")+" MB":n>=1024?(n/1024d).ToString("0.0")+" KB":n+" B";}
 public static bool Under(string p,string root){return (Path.GetFullPath(p).TrimEnd('\\')+"\\").StartsWith(Path.GetFullPath(root).TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase);}
 public static void Safe(string p){for(string x=Path.GetFullPath(p);x!=null;x=Path.GetDirectoryName(x)){if((File.GetAttributes(x)&FileAttributes.ReparsePoint)!=0)throw new IOException("跳过链接 "+x);}}
 public static Entry Scan(string path,CancellationToken ct,Action<string> progress,string exclude=null){
  ct.ThrowIfCancellationRequested();var e=new Entry{Path=path};
  try{
   var a=File.GetAttributes(path);e.Folder=(a&FileAttributes.Directory)!=0;
   if((a&FileAttributes.ReparsePoint)!=0){e.Note="链接，已跳过";return e;}
   if(e.Folder){e.Children=new List<Entry>();progress(path);
    foreach(var f in Directory.EnumerateFileSystemEntries(path)){if(exclude!=null&&Under(f,exclude))continue;
     var sub=Scan(f,ct,progress,exclude);e.Children.Add(sub);e.Size+=sub.Size;}
    e.Children.Sort((x,y)=>y.Size.CompareTo(x.Size));
   }else{var i=new FileInfo(path);e.Size=i.Length;e.Stamp=i.LastWriteTimeUtc.Ticks;e.Temp=Temporary(path,e.Stamp);}
  }catch(UnauthorizedAccessException){e.Note="无权访问";}catch(IOException ex){e.Note=ex.Message;}catch(System.Security.SecurityException){e.Note="访问受限";}
  return e;
 }
 public static bool Temporary(string p,long stamp){return Under(p,Path.GetTempPath())&&Path.GetExtension(p).Equals(".tmp",StringComparison.OrdinalIgnoreCase)&&stamp<DateTime.UtcNow.AddDays(-7).Ticks;}
 public static IEnumerable<Entry> Files(Entry root){if(!root.Folder&&root.Note==null)yield return root;
  if(root.Children!=null)foreach(var c in root.Children)foreach(var e in Files(c))yield return e;}
 [ThreadStatic]static byte[] hashBlock,compareBlock,otherBlock;
 public static string Hash(Stream s,CancellationToken ct){s.Position=0;using(var h=new SHA256Cng()){byte[] b=hashBlock??(hashBlock=new byte[131072]);int n;while((n=s.Read(b,0,b.Length))>0){ct.ThrowIfCancellationRequested();h.TransformBlock(b,0,n,b,0);}h.TransformFinalBlock(b,0,0);return Convert.ToBase64String(h.Hash);}}
 [DllImport("msvcrt.dll",CallingConvention=CallingConvention.Cdecl)]static extern int memcmp(byte[] a,byte[] b,UIntPtr count);
 public static bool Equal(Stream a,Stream b,CancellationToken ct){if(a.Length!=b.Length)return false;a.Position=b.Position=0;byte[] x=compareBlock??(compareBlock=new byte[131072]),y=otherBlock??(otherBlock=new byte[131072]);int n;while((n=a.Read(x,0,x.Length))>0){ct.ThrowIfCancellationRequested();int k=0;while(k<n){int z=b.Read(y,k,n-k);if(z==0)return false;k+=z;}if(memcmp(x,y,(UIntPtr)(uint)n)!=0)return false;}return true;}
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
 static extern uint GetFinalPathNameByHandleW(SafeFileHandle file,System.Text.StringBuilder path,uint capacity,uint flags);
 [ThreadStatic]static System.Text.StringBuilder finalPath;
 static FileStream OpenForComparison(string path){
  var stream=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read);
  try{
   var buf=finalPath??(finalPath=new System.Text.StringBuilder(512));
   uint size=GetFinalPathNameByHandleW(stream.SafeFileHandle,buf,(uint)buf.Capacity,0);
   if(size>=buf.Capacity){buf.EnsureCapacity((int)size+1);size=GetFinalPathNameByHandleW(stream.SafeFileHandle,buf,(uint)buf.Capacity,0);}
   if(size==0||size>=buf.Capacity)throw new IOException("无法核实实际打开的文件");
   string expected=Path.GetFullPath(path);expected=expected.StartsWith(@"\\")?@"\\?\UNC\"+expected.Substring(2):@"\\?\"+expected;
   if(!String.Equals(buf.ToString(),expected,StringComparison.OrdinalIgnoreCase))throw new IOException("路径经链接重定向，已跳过");
   return stream;
  }catch{stream.Dispose();throw;}
 }
 static string SampleKey(Stream stream,CancellationToken ct){
  const int part=4096;var block=new byte[part*3];
  for(int i=0;i<3;i++){
   ct.ThrowIfCancellationRequested();stream.Position=(stream.Length-part)*i/2;
   int filled=0;while(filled<part){int n=stream.Read(block,i*part+filled,part-filled);if(n==0)throw new EndOfStreamException();filled+=n;}
  }
  using(var sha=new SHA256Cng())return Convert.ToBase64String(sha.ComputeHash(block));
 }
 public static List<Plan> Duplicates(IEnumerable<Entry> files,string prefer,CancellationToken ct,Action<string> log,Action<int> progress=null){int checkedFiles=0;
  var groups=files.Select(f=>{ct.ThrowIfCancellationRequested();return f;}).GroupBy(f=>f.Path,StringComparer.OrdinalIgnoreCase).Select(g=>g.First()).GroupBy(f=>f.Size).Where(g=>g.Count()>1).ToList();
  var grouped=new List<Plan>[groups.Count];
  var options=new System.Threading.Tasks.ParallelOptions{CancellationToken=ct,MaxDegreeOfParallelism=3};
  System.Threading.Tasks.Parallel.For(0,groups.Count,options,index=>{
   var group=groups[index];var result=grouped[index]=new List<Plan>();
   var bySample=new Dictionary<string,List<Entry>>();
   foreach(var f in group){
    ct.ThrowIfCancellationRequested();int visited=Interlocked.Increment(ref checkedFiles);if(progress!=null&&visited%128==0)progress(visited);
    string key="";try{if(f.Size>131072){using(var file=OpenForComparison(f.Path)){if(file.Length!=f.Size)continue;key=SampleKey(file,ct);}}}
    catch(IOException ex){log(ex.Message);continue;}catch(UnauthorizedAccessException ex){log(ex.Message);continue;}
    List<Entry> same;if(!bySample.TryGetValue(key,out same))bySample[key]=same=new List<Entry>();same.Add(f);
   }
   foreach(var possible in bySample.Values){if(possible.Count<2)continue;
   var byHash=new Dictionary<string,List<string>>();foreach(var f in possible.OrderByDescending(x=>prefer!=null&&Under(x.Path,prefer))){
    ct.ThrowIfCancellationRequested();try{using(var s=OpenForComparison(f.Path)){string key=Hash(s,ct);List<string> reps;if(!byHash.TryGetValue(key,out reps))byHash[key]=reps=new List<string>();string retained=null;
     foreach(var r in reps){using(var other=OpenForComparison(r)){if(Equal(s,other,ct)){retained=r;break;}}}
     if(retained==null)reps.Add(f.Path);else result.Add(new Plan{Kind="副本",Source=f.Path,Other=retained,Size=f.Size,Stamp=f.Stamp});}
    }catch(IOException ex){log(ex.Message);}catch(UnauthorizedAccessException ex){log(ex.Message);}
   }
  }});return grouped.SelectMany(part=>part).ToList();
 }
 public static List<Plan> Archive(IEnumerable<Entry> files,string dest,bool byDate){
  var used=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var plans=new List<Plan>();foreach(var f in files){
   string ext=Path.GetExtension(f.Path).TrimStart('.');string bucket=byDate?new DateTime(f.Stamp,DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM"):ext.Length==0?"无扩展名":"类型_"+ext;
   string dir=Path.Combine(dest,bucket),p=Path.Combine(dir,Path.GetFileName(f.Path));int n=1;
   while(File.Exists(p)||Directory.Exists(p)||!used.Add(p))p=Path.Combine(dir,Path.GetFileNameWithoutExtension(f.Path)+" ("+(n++)+")"+Path.GetExtension(f.Path));
   plans.Add(new Plan{Kind="归档",Source=f.Path,Other=p,Size=f.Size,Stamp=f.Stamp});}return plans;
 }
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern SafeFileHandle CreateFile(string p,uint access,uint share,IntPtr sa,uint mode,uint flags,IntPtr template);
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool SetFileInformationByHandle(SafeFileHandle h,int info,ref byte data,uint size);
 [StructLayout(LayoutKind.Sequential)]struct FileMeta{public uint Attr,CreateLow,CreateHigh,AccessLow,AccessHigh,WriteLow,WriteHigh,Volume,LengthHigh,LengthLow,Links,IndexHigh,IndexLow;}
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool GetFileInformationByHandle(SafeFileHandle handle,out FileMeta meta);
 static void VerifyCleanIdentity(SafeFileHandle handle,string expected){
  FileMeta f;if(!GetFileInformationByHandle(handle,out f)||f.Links!=1||((FileAttributes)f.Attr&(FileAttributes.ReparsePoint|FileAttributes.System|FileAttributes.ReadOnly|FileAttributes.Offline|FileAttributes.Encrypted))!=0||
   expected!=f.Volume+"-"+f.IndexHigh+"-"+f.IndexLow+"-"+f.CreateHigh+"-"+f.CreateLow)throw new IOException("文件标识、链接或保护状态已变化");
 }
 [DllImport("kernel32.dll",SetLastError=true)]
 static extern bool DeviceIoControl(SafeFileHandle handle,uint code,ref ushort format,int inputSize,IntPtr output,int outputSize,out uint returned,IntPtr overlapped);
 static void SetCompression(Plan plan,CancellationToken ct){
  bool compress=plan.Kind=="压缩";
  if(Under(plan.Source,Environment.GetFolderPath(Environment.SpecialFolder.Windows)))throw new IOException("受保护的 Windows 目录");
  using(var file=CreateFile(plan.Source,0xc0000000,1,IntPtr.Zero,3,0x00200000,IntPtr.Zero)){
   if(file.IsInvalid)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
   FileMeta info;
   if(!GetFileInformationByHandle(file,out info))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
   FileAttributes attrs=(FileAttributes)info.Attr;
   if(info.Links!=1||(attrs&(FileAttributes.Directory|FileAttributes.System|FileAttributes.ReadOnly|FileAttributes.SparseFile|FileAttributes.Offline|FileAttributes.ReparsePoint|FileAttributes.Encrypted))!=0)throw new IOException("仅支持未受保护、无其他硬链接的普通文件");
   if((((long)info.LengthHigh<<32)|info.LengthLow)!=plan.Size||DateTime.FromFileTimeUtc(((long)info.WriteHigh<<32)|info.WriteLow).Ticks!=plan.Stamp)throw new IOException("预览后文件已变化");
   if(((attrs&FileAttributes.Compressed)!=0)==compress)throw new IOException("压缩状态已变化");
   FileStreams.PlainData(plan.Source);ct.ThrowIfCancellationRequested();
   ushort format=(ushort)(compress?1:0);uint returned;
   if(!DeviceIoControl(file,0x9c040,ref format,2,IntPtr.Zero,0,out returned,IntPtr.Zero))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
   if(!GetFileInformationByHandle(file,out info)||(((FileAttributes)info.Attr&FileAttributes.Compressed)!=0)!=compress)throw new IOException("无法核实处理后的 NTFS 压缩状态");
  }
 }
 public static void Execute(Plan p,CancellationToken ct,Action<string> log,bool resume=false,bool permanentChat=false){
  ct.ThrowIfCancellationRequested();Safe(p.Source);var i=new FileInfo(p.Source);if(i.Length!=p.Size||i.LastWriteTimeUtc.Ticks!=p.Stamp)throw new IOException("源文件已变化");
  if(permanentChat){if(p.Kind!="聊天附件"||String.IsNullOrEmpty(p.ExpectedIdentity))throw new IOException("缺少可核实的聊天附件身份");using(var h=CreateFile(p.Source,0x80010000,1,IntPtr.Zero,3,0x00200000,IntPtr.Zero)){if(h.IsInvalid)throw new IOException("文件正被占用或无法删除");VerifyCleanIdentity(h,p.ExpectedIdentity);FileMeta state;if(!GetFileInformationByHandle(h,out state)||(((long)state.LengthHigh<<32)|state.LengthLow)!=p.Size||DateTime.FromFileTimeUtc(((long)state.WriteHigh<<32)|state.WriteLow).Ticks!=p.Stamp)throw new IOException("附件已变化");ct.ThrowIfCancellationRequested();byte del=1;if(!SetFileInformationByHandle(h,4,ref del,1))throw new IOException("永久删除失败");}return;}
  if(p.Kind=="压缩"||p.Kind=="解除压缩"){SetCompression(p,ct);return;}
  if(p.Kind!="归档"){
   using(var kept=p.Kind=="副本"?File.OpenRead(p.Other):null){
    if(kept!=null){Safe(p.Other);FileStreams.PlainData(p.Other);FileStreams.PlainData(p.Source);}else if(p.Kind=="临时文件"&&!Temporary(p.Source,p.Stamp))throw new IOException("清理规则已变化");
    using(var s=File.Open(p.Source,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete)){if(kept!=null&&!Equal(s,kept,ct))throw new IOException("保留项内容已变化");
     if(p.ExpectedIdentity!=null)VerifyCleanIdentity(s.SafeFileHandle,p.ExpectedIdentity);
     if(File.GetLastWriteTimeUtc(p.Source).Ticks!=p.Stamp||s.Length!=p.Size)throw new IOException("源已变化");
     Recycle.Send(p.Source);}
   }return;
  }
  using(var h=CreateFile(p.Source,0x80010000,1,IntPtr.Zero,3,0,IntPtr.Zero)){
   if(h.IsInvalid)throw new IOException("源正被占用或缺少权限");using(var s=new FileStream(h,FileAccess.Read)){
    FileStreams.PlainData(p.Source);if(s.Length!=p.Size||File.GetLastWriteTimeUtc(p.Source).Ticks!=p.Stamp)throw new IOException("源已变化");
    string dir=Path.GetDirectoryName(p.Other);for(string d=dir;d!=null;d=Path.GetDirectoryName(d))if(Directory.Exists(d))Safe(d);
    Directory.CreateDirectory(dir);Safe(dir);if(!resume||!File.Exists(p.Other)){
     if(new DriveInfo(Path.GetPathRoot(dir)).AvailableFreeSpace<p.Size)throw new IOException("目标空间不足");
     string tmp=Path.Combine(dir,".小杨电脑优化-"+Guid.NewGuid().ToString("N")+".partial");
     bool created=false;try{using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){created=true;byte[] buf=new byte[131072];int n;while((n=s.Read(buf,0,buf.Length))>0){ct.ThrowIfCancellationRequested();output.Write(buf,0,n);}output.Flush(true);}
     using(var v=File.OpenRead(tmp))if(!Equal(s,v,ct))throw new IOException("复制校验失败");File.SetLastWriteTimeUtc(tmp,new DateTime(p.Stamp,DateTimeKind.Utc));File.Move(tmp,p.Other);created=false;log("目标已写入 "+p.Other);}finally{if(created&&File.Exists(tmp))File.Delete(tmp);}
    }
    Safe(p.Other);using(var target=File.OpenRead(p.Other)){if(!Equal(s,target,ct))throw new IOException("目标校验失败，源已保留");ct.ThrowIfCancellationRequested();byte del=1;if(!SetFileInformationByHandle(h,4,ref del,1))throw new IOException("无法移除源文件");}
   }
  }
 }
}
}
