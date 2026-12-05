using System;
using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace DiskKeeper {
partial class Desktop {
 // FILE_ID_BOTH_DIR_INFO fields, including the 8-byte aligned FileId.
 const int NameOffset=104;
 [DllImport("kernel32.dll",SetLastError=true)]
 static extern bool GetFileInformationByHandleEx(SafeFileHandle handle,int type,[Out] byte[] buffer,uint size);
 static string NativePath(string p){return p.StartsWith(@"\\")?@"\\?\UNC\"+p.Substring(2):@"\\?\"+p;}
 List<Finding> ScanVolume(string scope,CancellationToken ct){
  string root=Path.GetFullPath(scope??@"C:\");Core.Safe(root);
  var drive=new DriveInfo(Path.GetPathRoot(root));
  if(!drive.DriveFormat.Equals("NTFS",StringComparison.OrdinalIgnoreCase))return ScanVolumeLegacy(scope,ct);
  var data=new Inventory{Scope=root,VolumeUsed=drive.TotalSize-drive.TotalFreeSpace};
  var map=Origins(root);Origin first=Place("其他或未知","未识别来源","创建软件及用途未知，仅展示。");int best=0;
  foreach(var pair in map)if(pair.Key.Length>best&&Core.Under(root,pair.Key)){best=pair.Key.Length;first=pair.Value;}
  var stack=new Stack<Tuple<string,Origin>>();stack.Push(Tuple.Create(root,first));
  var ids=new HashSet<ulong>();var measuredIds=new HashSet<ulong>();var buffer=new byte[64*1024];long cutoff=DateTime.UtcNow.AddDays(-7).ToFileTimeUtc();
  int dirs=0;var tick=System.Diagnostics.Stopwatch.StartNew();
  while(stack.Count>0){
   ct.ThrowIfCancellationRequested();var item=stack.Pop();string dir=item.Item1;Origin origin;
   if(!map.TryGetValue(dir.TrimEnd('\\'),out origin))origin=BrowserOrigin(dir,item.Item2);
   string key=origin.Group+"\n"+origin.Source;Bucket bucket;
   if(!data.Buckets.TryGetValue(key,out bucket))data.Buckets[key]=bucket=new Bucket{Origin=origin};
   dirs++;if(dirs==1||tick.ElapsedMilliseconds>=160){
    scanCount="已读 "+dirs.ToString("N0")+" 个目录 / "+data.Count.ToString("N0")+" 个文件 · 候选 "+data.Candidates.Count+" 项";
    UpdateLiveVolume(data,origin.Group);progress="正在盘点 "+origin.Group+" · "+origin.Source;tick.Restart();
   }
   using(var h=CreateFileW(NativePath(dir),1,7,IntPtr.Zero,3,0x02200000,IntPtr.Zero)){
    NativeFile dirInfo;
    if(h.IsInvalid||!GetFileInformationByHandle(h,out dirInfo)){bucket.Partial=true;data.Skip(dir,"目录不可读",true);continue;}
    if(((FileAttributes)dirInfo.Attr&(FileAttributes.Offline|FileAttributes.ReparsePoint))!=0){data.Skip(dir,"链接或离线目录",false);continue;}
    while(true){
     ct.ThrowIfCancellationRequested();
     if(!GetFileInformationByHandleEx(h,10,buffer,(uint)buffer.Length)){
      int err=Marshal.GetLastWin32Error();if(err!=18){bucket.Partial=true;data.Skip(dir,new Win32Exception(err).Message,true);}break;
     }
     for(int offset=0;;){
      ct.ThrowIfCancellationRequested();int next=BitConverter.ToInt32(buffer,offset),len=BitConverter.ToInt32(buffer,offset+60);
      if(len<0||len%2!=0||len>buffer.Length-offset-NameOffset)throw new IOException("目录记录长度无效");
      string name=System.Text.Encoding.Unicode.GetString(buffer,offset+NameOffset,len);
      if(name!="."&&name!=".."){
       string p=dir.EndsWith("\\")?dir+name:dir+"\\"+name;
       var attr=(FileAttributes)BitConverter.ToUInt32(buffer,offset+56);
       if((attr&(FileAttributes.ReparsePoint|FileAttributes.Offline))!=0)data.Skip(p,"链接或离线占位，未统计",false);
       else if((attr&FileAttributes.Directory)!=0){
        if(dir.TrimEnd('\\').Length==2&&name.Equals("$Recycle.Bin",StringComparison.OrdinalIgnoreCase))data.Skip(p,"回收站单列",false);
        else stack.Push(Tuple.Create(p,origin));
       }else if(dir.TrimEnd('\\').Length==2&&name.Equals("pagefile.sys",StringComparison.OrdinalIgnoreCase))data.Skip(p,"分页文件单列",false);
       else{
        ulong id=BitConverter.ToUInt64(buffer,offset+96);long size=BitConverter.ToInt64(buffer,offset+40);
        var measuredBucket=FileBucket(data,bucket,dir,name);
        if(id!=0&&measuredBucket.Origin.Measured&&measuredIds.Add(id))measuredBucket.AddFinding(size,p);
        if(id==0){bucket.Partial=true;data.Skip(p,"无法核实文件标识",true);}
        else if(!ids.Add(id))data.HardLinks++;
        else{
         data.Count++;data.Bytes+=size;measuredBucket.Count++;measuredBucket.Bytes+=size;
         if(!measuredBucket.Origin.Measured&&measuredBucket.Examples.Count<60)measuredBucket.Examples.Add(Core.Bytes(size)+"　"+p);
         if(origin.Match!=null&&BitConverter.ToInt64(buffer,offset+24)<cutoff&&(attr&(FileAttributes.System|FileAttributes.ReadOnly|FileAttributes.Encrypted))==0){
          try{
           var file=new FileInfo(p);if(origin.Match(file)){
            NativeFile n;using(var fh=CreateFileW(NativePath(p),0,7,IntPtr.Zero,3,0x00200000,IntPtr.Zero)){
             if(fh.IsInvalid||!GetFileInformationByHandle(fh,out n))data.Skip(p,"候选标识无法复核",true);
             else if(n.Links==1&&n.Volume==dirInfo.Volume&&(((ulong)n.IndexHigh<<32)|n.IndexLow)==id&&(((long)n.WriteHigh<<32)|n.WriteLow)==BitConverter.ToInt64(buffer,offset+24)&&(((long)n.LengthHigh<<32)|n.LengthLow)==size&&((FileAttributes)n.Attr&(FileAttributes.System|FileAttributes.ReadOnly|FileAttributes.Encrypted|FileAttributes.ReparsePoint|FileAttributes.Offline|FileAttributes.Directory))==0){
              var entry=new Entry{Path=p,Size=size,Stamp=DateTime.FromFileTimeUtc(BitConverter.ToInt64(buffer,offset+24)).Ticks};
              var f=FileRow(entry,origin.Kind,origin.Why);f.Plan.ExpectedIdentity=f.Identity=n.Volume+"-"+n.IndexHigh+"-"+n.IndexLow+"-"+n.CreateHigh+"-"+n.CreateLow;
              f.OriginKey=key;f.Marked=f.Recommended=origin.Kind!="错误报告";if(f.Recommended)f.Detail="推荐："+f.Detail;data.Candidates.Add(f);
             }
            }
           }
          }catch(IOException ex){data.Skip(p,ex.Message,true);}catch(UnauthorizedAccessException){data.Skip(p,"访问受限",true);}catch(ArgumentException){data.Skip(p,"候选路径不可用",true);}
         }
        }
       }
      }
      if(next==0)break;if(next<NameOffset||next>buffer.Length-offset-NameOffset)throw new IOException("目录记录偏移无效");offset+=next;
     }
    }
   }
  }
  ct.ThrowIfCancellationRequested();unreadable+=data.Misses;pendingInventory=data;return data.Candidates;
 }
}
}
