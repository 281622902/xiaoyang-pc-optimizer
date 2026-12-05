using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Collections.Generic;
namespace DiskKeeper {
partial class Desktop {
 sealed class CompressionGroup {
  public string Root,Name; public HashSet<string> Roots; public long Count,Bytes;
 }
 static bool AllowedForCompression(FileAttributes a){
  const FileAttributes excluded=FileAttributes.Encrypted|FileAttributes.Compressed|FileAttributes.ReparsePoint|FileAttributes.SparseFile|FileAttributes.Offline|FileAttributes.ReadOnly|FileAttributes.System;
  return (a&excluded)==0;
 }
 IEnumerable<FileInfo> CompressionFiles(CompressionGroup group,CancellationToken ct){
  var stack=new Stack<string>();stack.Push(group.Root);
  while(stack.Count>0){ct.ThrowIfCancellationRequested();string dir=stack.Pop();FileSystemInfo[] entries;
   try{entries=new DirectoryInfo(dir).GetFileSystemInfos();}catch(UnauthorizedAccessException){unreadable++;continue;}catch(IOException){unreadable++;continue;}
   foreach(var info in entries){ct.ThrowIfCancellationRequested();FileAttributes a;try{a=info.Attributes;}catch(IOException){unreadable++;continue;}catch(UnauthorizedAccessException){unreadable++;continue;}
    if((a&(FileAttributes.ReparsePoint|FileAttributes.Offline))!=0)continue;
    if((a&FileAttributes.Directory)!=0){if(!group.Roots.Contains(info.FullName))stack.Push(info.FullName);}
    else if(AllowedForCompression(a)){var f=info as FileInfo;if(f!=null&&f.Length>0)yield return f;}
   }
  }
 }
 List<Finding> CompressionResults(string scope,CancellationToken ct){
  var byPath=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  if(scope!=null){Core.Safe(scope);byPath[Path.GetFullPath(scope).TrimEnd('\\')]=new DirectoryInfo(scope).Name;}
  else foreach(var app in AppsForScan()){ct.ThrowIfCancellationRequested();string loc=app.Location;if(String.IsNullOrWhiteSpace(loc)||!Path.IsPathRooted(loc)||!Directory.Exists(loc))continue;
   string p=Path.GetFullPath(loc).TrimEnd('\\');if(!byPath.ContainsKey(p))byPath.Add(p,app.Name);}
  var roots=new HashSet<string>(byPath.Keys,StringComparer.OrdinalIgnoreCase);var rows=new List<Finding>();
  foreach(var pair in byPath){ct.ThrowIfCancellationRequested();var p=pair.Key;
   if(p.Length<=3||Core.Under(p,Environment.GetFolderPath(Environment.SpecialFolder.Windows)))continue;
   try{Core.Safe(p);if(!String.Equals(new DriveInfo(Path.GetPathRoot(p)).DriveFormat,"NTFS",StringComparison.OrdinalIgnoreCase))continue;
    var group=new CompressionGroup{Root=p,Name=pair.Value,Roots=roots};progress="检查可压缩文件  "+pair.Value;
    foreach(var f in CompressionFiles(group,ct)){group.Count++;group.Bytes+=f.Length;}
    if(group.Count>0)rows.Add(new Finding{Name=pair.Value,Category="NTFS 压缩候选",Path=p,Size=group.Bytes,Value=group,Detail=group.Count+" 个候选文件，逻辑大小 "+Core.Bytes(group.Bytes)+"。展开可查看文件；实际节省量由执行后的物理占用决定。"});
   }catch(IOException){unreadable++;}catch(UnauthorizedAccessException){unreadable++;}
  }return rows;
 }
 readonly Dictionary<string,long> compressedFootprints=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
 void UpdateCompressedGroups(List<Plan> plans,HashSet<string> done,Dictionary<string,long> measured){
  if(done.Count==0)return;HomeResult snapshot;var source=snapshots.TryGetValue(5,out snapshot)?snapshot.Rows:pages[5].Rows;
  var groups=source.Where(f=>f.Value is CompressionGroup).OrderByDescending(f=>f.Path.Length).ToList();
  var totals=new Dictionary<string,long>(StringComparer.OrdinalIgnoreCase);
  foreach(var plan in plans.Where(p=>done.Contains(p.Source))){var row=groups.FirstOrDefault(f=>Core.Under(plan.Source,f.Path));if(row==null)continue;long size;if(measured.TryGetValue(plan.Source,out size)){long previous;totals.TryGetValue(row.Path,out previous);totals[row.Path]=size<0||previous<0?-1:previous+size;}var group=(CompressionGroup)row.Value;group.Count=Math.Max(0,group.Count-1);group.Bytes=Math.Max(0,group.Bytes-plan.Size);row.Size=group.Bytes;row.Detail="剩余 "+group.Count+" 个候选文件 · "+Core.Bytes(group.Bytes);}
  foreach(var entry in totals)compressedFootprints[entry.Key]=entry.Value;
  source.RemoveAll(f=>f.Value is CompressionGroup&&((CompressionGroup)f.Value).Count==0);pages[5].Rows.RemoveAll(f=>f.Value is CompressionGroup&&((CompressionGroup)f.Value).Count==0);
 }
 void ExpandCompressionGroups(List<CompressionGroup> groups){
  Run(ct=>{var rows=new List<Finding>();foreach(var g in groups)foreach(var f in CompressionFiles(g,ct)){
   var e=new Entry{Path=f.FullName,Size=f.Length,Stamp=f.LastWriteTimeUtc.Ticks};rows.Add(FileRow(e,"压缩","改变 NTFS 压缩属性，可由文件属性恢复。"));}
   UI(()=>Results(5,UniqueFiles(rows)));});
 }
}
}

