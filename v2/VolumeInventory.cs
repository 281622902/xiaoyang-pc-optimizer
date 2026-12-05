using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace DiskKeeper {
partial class Desktop {
 sealed class Origin {
  public bool Measured;public string Group,Source,Why,Kind;public Func<FileInfo,bool> Match;
 }
 sealed class Bucket {
  public Origin Origin;public bool Partial;public long Bytes,Count,FoundBytes,FoundCount;
  public long DisplayBytes{get{return Origin.Measured?FoundBytes:Bytes;}}
  public long DisplayCount{get{return Origin.Measured?FoundCount:Count;}}
  public void AddFinding(long size,string path){FoundBytes+=size;FoundCount++;if(Examples.Count<60)Examples.Add(Core.Bytes(size)+"　"+path);}public List<string> Examples=new List<string>();
 }
 sealed class Inventory {
  public string Scope;public long PageBytes,BinBytes;public long VolumeUsed,Bytes,Count,HardLinks;public int Misses,Skipped;
  public List<string> Blocked=new List<string>();public List<string> Omissions=new List<string>();public Dictionary<string,Bucket> Buckets=new Dictionary<string,Bucket>();public List<Finding> Candidates=new List<Finding>();
  public void Skip(string path,string reason,bool error){if(error){Misses++;if(Blocked.Count<4096)Blocked.Add(path);}else Skipped++;if(Omissions.Count<80)Omissions.Add(reason+"　"+path);}
 }
 Inventory inventory,pendingInventory;string pendingPage,pendingBin;
 // The public entry point always uses Windows' actual known folders. The fixture constructor substitutes only test roots.
 class Locations {
  public string Roaming=Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);public string Win=Environment.GetFolderPath(Environment.SpecialFolder.Windows),Local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),Temp=Path.GetTempPath(),User=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),Apps=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Apps86=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),Common=Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
 }
 Locations locations=new Locations();
 [StructLayout(LayoutKind.Sequential)]struct NativeFile {
  public uint Attr,CreateLow,CreateHigh,AccessLow,AccessHigh,WriteLow,WriteHigh,Volume,LengthHigh,LengthLow,Links,IndexHigh,IndexLow;
 }
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern SafeFileHandle CreateFileW(string path,uint access,uint share,IntPtr security,uint disposition,uint flags,IntPtr template);
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool GetFileInformationByHandle(SafeFileHandle handle,out NativeFile data);
 static Origin Place(string group,string source,string why,string kind=null,Func<FileInfo,bool> match=null){return new Origin{Group=group,Source=source,Why=why,Kind=kind,Match=match,Measured=kind!=null};}
 static string Normal(string path){return Path.GetFullPath(path).TrimEnd('\\');}
 Dictionary<string,Origin> Origins(string root){
  var map=new Dictionary<string,Origin>(StringComparer.OrdinalIgnoreCase);
  Action<string,Origin> add=(p,item)=>{if(!String.IsNullOrWhiteSpace(p))map[Normal(p)]=item;};
  var l=locations;
  add(l.Apps,Place("应用程序","程序安装目录","程序及依赖文件，只读展示。"));add(l.Apps86,Place("应用程序","32 位程序安装目录","程序及依赖文件，只读展示。"));add(l.Common,Place("应用程序","共享应用数据","多个应用可能共用，不能据此判定残留。"));
  add(l.User,Place("个人文件","当前用户文件","个人文件不自动勾选。"));add(Path.Combine(root,"Users"),Place("个人文件","用户配置文件","位置划分；实际创建软件未知。"));
  foreach(var p in new[]{"Desktop","Documents","Downloads","Pictures","Music","Videos"})add(Path.Combine(l.User,p),Place("个人文件",p,"个人资料，只读展示。"));
  add(l.Local,Place("应用程序","用户应用数据","应用数据，仅凭路径不能判定为残留。"));add(l.Win,Place("系统相关","Windows 其他系统文件","系统保护项，仅展示。"));
  foreach(var app in AppsForScan()){string p=app.Location;if(String.IsNullOrWhiteSpace(p)||!Path.IsPathRooted(p)||p.TrimEnd((char)92).Length<=3)continue;try{if(!Core.Under(p,l.Win)&&!map.ContainsKey(Normal(p)))add(p,Place("应用程序",app.Name,"按已登记安装位置归类。只读展示，不作为残留删除。"));}catch(ArgumentException){}}
  add(Path.Combine(l.Win,@"WinSxS\Backup"),Place("备份文件","WinSxS 组件备份目录","属于 Windows 组件存储，已按文件标识去重。未评估独占容量或可回收量。"));add(Path.Combine(l.Win,"Installer"),Place("系统相关","Windows Installer 缓存","应用修复与卸载可能依赖这些文件，保护展示。"));add(Path.Combine(l.Win,"Prefetch"),Place("系统相关","Windows 预读取","Windows 自动管理，不参与清理。"));
  add(Path.Combine(l.Win,"System32"),Place("系统相关","Windows 系统组件","系统组件，仅展示。"));
  add(Path.Combine(l.Win,"WinSxS"),Place("系统相关","WinSxS 组件存储","按文件标识去重，跨位置共享的数据只计一次。此值不是组件存储独占量；可回收容量未知。使用 DISM 分析结果核实。"));
  add(Path.Combine(l.Win,@"SoftwareDistribution\Download"),Place("系统相关","Windows 更新下载缓存","由 Windows Update 管理，未评估可回收容量。"));
  add(Path.Combine(l.Win,@"SoftwareDistribution\DataStore"),Place("系统相关","Windows 更新记录","更新数据库及记录，仅展示。"));
  add(Path.Combine(l.Win,@"System32\catroot2"),Place("系统相关","Windows 加密服务目录","系统维护数据，仅展示。"));
  add(Path.Combine(l.Win,@"System32\config\RegBack"),Place("备份文件","Windows 注册表备份","按实际目录和内容统计，保留备份。"));
  add(Path.Combine(root,"Windows.old"),Place("备份文件","以前的 Windows 安装","回退资料，由 Windows 管理。"));
  add(Path.Combine(root,"FileHistory"),Place("备份文件","文件历史记录","按已知备份目录统计，未授权删除。"));
  add(Path.Combine(l.Common,@"Microsoft\Windows\WER"),Place("系统相关","Windows 错误报告","系统诊断报告，仅展示。"));
  add(Path.Combine(l.Local,@"Microsoft\Windows\WER\ReportArchive"),Place("系统相关","Windows 错误报告归档","历史诊断信息；超过七天的 .wer 可手动选择。","错误报告",f=>f.Extension.Equals(".wer",StringComparison.OrdinalIgnoreCase)));
  add(l.Temp,Place("临时文件","用户 Temp","本项统计用户临时目录中的 .tmp 文件。仅推荐超过七天且通过复核的普通文件。","临时文件",f=>f.Extension.Equals(".tmp",StringComparison.OrdinalIgnoreCase)));
  add(Path.Combine(l.Win,"Temp"),Place("临时文件","Windows Temp","系统临时目录中超过七天的 .tmp；创建软件未知。","系统临时文件",f=>f.Extension.Equals(".tmp",StringComparison.OrdinalIgnoreCase)));
  add(Path.Combine(l.Local,"D3DSCache"),Place("缓存文件","DirectX 着色器","可重建的着色器缓存；首次渲染可能重新编译。","着色器缓存",f=>true));
  foreach(var b in new[]{new[]{@"Google\Chrome\User Data","Google Chrome"},new[]{@"Microsoft\Edge\User Data","Microsoft Edge"}}){
   string profiles=Path.Combine(l.Local,b[0]);add(profiles,Place("应用程序",b[1]+" 用户数据","浏览器配置与个人数据，只读展示。"));
  }
  Action<string,string,string,string> measured=(p,g,n,why)=>{var o=Place(g,n,why);o.Measured=true;add(p,o);};
  foreach(var o in map.Values)if(o.Source=="WinSxS 组件备份目录"||o.Source=="Windows 更新下载缓存"||o.Source=="Windows 更新记录")o.Measured=true;
  measured(Path.Combine(l.Win,@"Installer\$PatchCache$"),"系统相关","Windows Installer 补丁基线","安装程序修复、更新与回滚可能需要，按实际读取的文件计量，只读展示。");
  foreach(var lang in new[]{new[]{"IMEJP","日文"},new[]{"IMEKR","韩文"},new[]{"IMETC","繁体中文"}})
   measured(Path.Combine(l.Win,"IME",lang[0]),"系统相关",lang[1]+"输入法资源","Windows 管理的输入法目录，只读展示。未推断用户是否使用该输入法。");
  measured(Path.Combine(l.Common,"Package Cache"),"应用程序","Package Cache 安装包缓存","安装器维修和卸载可能需要，按目录统计，仅展示。");
  measured(Path.Combine(l.Win,"Logs"),"系统相关","Windows 服务日志","Windows 日志目录，文件可能正在使用，仅展示。");
  measured(Path.Combine(l.Win,@"SoftwareDistribution\DeliveryOptimization"),"缓存文件","传递优化缓存","Windows 更新服务管理，仅展示。");
  measured(Path.Combine(l.Win,@"ServiceProfiles\NetworkService\AppData\Local\Microsoft\Windows\DeliveryOptimization\Cache"),"缓存文件","传递优化缓存","Windows 服务管理，仅展示。");
  add(Path.Combine(l.Win,"assembly"),Place("系统相关",".NET Framework 程序集目录","运行时组件，保护展示。"));
  add(Path.Combine(l.Local,@"Microsoft\Windows\Explorer"),Place("系统相关","Windows 资源管理器数据","其中的缩略图数据库按文件名另行统计。"));
  add(Path.Combine(l.Local,@"Netease\CloudMusic"),Place("应用程序","网易云音乐配置目录","音乐与配置需保留。"));
  measured(Path.Combine(l.Local,@"Netease\CloudMusic\update"),"应用程序","网易云音乐更新文件","按本机更新目录统计，可能正用于软件升级，仅展示占用。");
  measured(Path.Combine(l.Local,@"Microsoft\Windows\WebCache"),"系统相关","Windows WebCache 数据库","可能保存多个组件使用的网络记录和元数据，仅展示占用。");
  foreach(var cfg in new[]{new[]{@"Netease\CloudMusic\Cache","网易云音乐缓存"},new[]{@"Tencent\QQ\Temp","QQ 临时数据"},new[]{@"Baidu\BaiduNetdisk\cache","百度网盘缓存"},new[]{@"Microsoft\Windows\INetCache","Windows Internet 缓存"}})
   measured(Path.Combine(l.Local,cfg[0]),"应用程序",cfg[1],"已知位置的逻辑大小，内容及保留需求未经核实，仅展示。");
  foreach(var pair in new[]{new[]{Path.Combine(l.Local,@"Netease\CloudMusic\Temp"),"网易云音乐临时目录"},new[]{Path.Combine(l.Local,@"Netease\CloudMusic\httpdns_cache"),"网易云音乐域名解析缓存"},new[]{Path.Combine(l.Local,@"Netease\CloudMusic\dumps"),"网易云音乐崩溃转储"},new[]{Path.Combine(l.Roaming,@"Tencent\QQ\webkit_cache"),"QQ 网页组件缓存"},new[]{Path.Combine(l.Roaming,@"Tencent\QQ\STemp"),"QQ STemp 目录"},new[]{Path.Combine(l.Roaming,@"Tencent\QQ\AuTemp"),"QQ AuTemp 目录"},new[]{Path.Combine(l.Local,@"Netease\CloudMusic\Log"),"网易云音乐日志"},new[]{Path.Combine(l.Roaming,@"Tencent\QQ\Temp"),"QQ 临时数据"},new[]{Path.Combine(l.Roaming,@"BaiduNetdisk\Cache"),"百度网盘程序缓存"},new[]{Path.Combine(l.Roaming,@"BaiduNetdisk\GPUCache"),"百度网盘图形缓存"},new[]{Path.Combine(l.Roaming,@"BaiduNetdisk\Code Cache"),"百度网盘编译缓存"}})
   measured(pair[0],"应用程序",pair[1],"按已知程序目录盘点。聊天附件、下载歌曲和同步文件不作为这里的可清理项。");
  foreach(var rel in new[]{@"Cache\Cache_Data",@"Code Cache\js",@"Code Cache\wasm","GPUCache"})
   add(Path.Combine(l.Roaming,@"BaiduNetdisk",rel),Place("缓存文件","百度网盘程序资源缓存","应用界面的可重建缓存；不含网盘下载或同步数据。","百度网盘程序缓存",f=>true));
  measured(Path.Combine(l.Roaming,@"qq_guild\Cache\Cache_Data"),"缓存文件","QQ 频道资源缓存","QQ 频道组件共享，仅展示实际占用。");
  foreach(var app in new[]{new[]{"Google Chrome",@"Google\Chrome\User Data"},new[]{"Microsoft Edge",@"Microsoft\Edge\User Data"}})
   foreach(var dir in new[]{"ShaderCache","GrShaderCache","GraphiteDawnCache","component_crx_cache","extensions_crx_cache"})
    measured(Path.Combine(l.Local,app[1],dir),"缓存文件",app[0]+" "+(dir.EndsWith("_crx_cache")?"组件与扩展下载缓存":"图形缓存"),"按浏览器专用位置统计，仅展示占用。");
  return map;
 }
 bool BrowserCachePath(string dir,string source){
  string app=source=="Google Chrome 用户数据"?@"Google\Chrome\User Data":source=="Microsoft Edge 用户数据"?@"Microsoft\Edge\User Data":null;
  if(app==null)return false;
  string prefix=Path.Combine(locations.Local,app)+Path.DirectorySeparatorChar;
  if(!dir.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))return false;
  string[] parts=dir.Substring(prefix.Length).Split(Path.DirectorySeparatorChar);
  if(parts.Length!=2&&parts.Length!=3)return false;
  string leaf=String.Join("\\",parts.Skip(1));
  if(!new[]{"GPUCache",@"Cache\Cache_Data",@"Code Cache\js",@"Code Cache\wasm",@"Service Worker\CacheStorage",@"Service Worker\ScriptCache","DawnGraphiteCache","DawnWebGPUCache"}.Contains(leaf,StringComparer.OrdinalIgnoreCase))return false;
  int number;string profile=parts[0];
  return profile.Equals("Default",StringComparison.OrdinalIgnoreCase)||profile.Equals("Guest Profile",StringComparison.OrdinalIgnoreCase)||profile.Equals("System Profile",StringComparison.OrdinalIgnoreCase)||(profile.StartsWith("Profile ",StringComparison.OrdinalIgnoreCase)&&Int32.TryParse(profile.Substring(8),out number)&&number>=0)||File.Exists(Path.Combine(prefix,profile,"Preferences"));
 }
 Origin BrowserOrigin(string dir,Origin inherited){
  if(inherited.Source=="网易云音乐配置目录"){
   string prefix=Path.Combine(locations.Local,@"Netease\CloudMusic")+"\\";
   if(dir.StartsWith(prefix,StringComparison.OrdinalIgnoreCase)){
    string[] parts=dir.Substring(prefix.Length).Split('\\');
    if(parts.Length==2&&System.Text.RegularExpressions.Regex.IsMatch(parts[0],@"^webapp[0-9]+x(?:64|86)$",System.Text.RegularExpressions.RegexOptions.IgnoreCase)&&new[]{"Cache","Code Cache","GPUCache"}.Contains(parts[1],StringComparer.OrdinalIgnoreCase)){
     var o=Place("缓存文件","网易云音乐网页组件缓存","网页组件的网络、脚本与图形缓存，仅展示占用。");o.Measured=true;return o;
    }
   }
  }
  if(inherited.Source==".NET Framework 程序集目录"&&dir.Substring(dir.LastIndexOf((char)92)+1).StartsWith("NativeImages_",StringComparison.OrdinalIgnoreCase)){
   var o=Place("缓存文件",".NET 原生程序集映像","运行时创建的映像，直接删除可能影响应用，只读展示。");o.Measured=true;return o;}
  if(inherited.Group=="应用程序"&&BrowserCachePath(dir,inherited.Source)){
   string tail=Path.GetFileName(dir);string detail=null;
   if(tail.Equals("CacheStorage",StringComparison.OrdinalIgnoreCase))detail="站点离线存储";
   else if(tail.Equals("ScriptCache",StringComparison.OrdinalIgnoreCase))detail="站点工作线程脚本";
   else if(tail.StartsWith("Dawn",StringComparison.OrdinalIgnoreCase))detail="图形缓存";
   if(detail!=null){var o=Place("缓存文件",inherited.Source.Replace(" 用户数据","")+" "+detail,"浏览器专用目录，站点可能依赖其中的离线数据。仅展示占用。");o.Measured=true;return o;}
  }
  if(inherited.Group=="应用程序"&&BrowserCachePath(dir,inherited.Source)&&(dir.EndsWith(@"\Code Cache\js",StringComparison.OrdinalIgnoreCase)||dir.EndsWith(@"\Code Cache\wasm",StringComparison.OrdinalIgnoreCase)||dir.EndsWith(@"\GPUCache",StringComparison.OrdinalIgnoreCase))){
   string app=inherited.Source.Replace(" 用户数据","");return Place("缓存文件",app+" 编译缓存","已知浏览器脚本与图形编译缓存，可重建。只推荐超过七天的普通文件。",app+" 编译缓存",f=>true);}
  if(inherited.Group=="应用程序"&&BrowserCachePath(dir,inherited.Source)&&dir.EndsWith(@"\Cache\Cache_Data",StringComparison.OrdinalIgnoreCase)){
   string name=inherited.Source.Replace(" 用户数据","");return Place("缓存文件",name+" 磁盘缓存","已知浏览器资源缓存，可重新下载。",name+" 缓存",f=>true);}
  return inherited;
 }
 Bucket FileBucket(Inventory data,Bucket parent,string dir,string name){
  string source,group,why;
  if(parent.Origin.Source=="用户 Temp"&&!name.EndsWith(".tmp",StringComparison.OrdinalIgnoreCase)){
   source="用户 Temp 其他文件";group="临时文件";why="临时目录中的其他文件，包括安装程序和归档文件。仅展示实际占用。";
  }else if(parent.Origin.Source=="Windows 资源管理器数据"&&name.EndsWith(".db",StringComparison.OrdinalIgnoreCase)){
   source=name.StartsWith("thumbcache_",StringComparison.OrdinalIgnoreCase)?"Windows 缩略图缓存":
    name.StartsWith("iconcache_",StringComparison.OrdinalIgnoreCase)?"Windows 图标缓存":null;
   if(source==null||!String.Equals(dir,Path.Combine(locations.Local,@"Microsoft\Windows\Explorer"),StringComparison.OrdinalIgnoreCase))return parent;
   group="缓存文件";why="资源管理器的本机数据库，仅展示实际占用。";
  }else return parent;
  string key=group+"\n"+source;Bucket result;
  if(!data.Buckets.TryGetValue(key,out result)){var o=Place(group,source,why);o.Measured=true;data.Buckets[key]=result=new Bucket{Origin=o};}
  return result;
 }
 List<Finding> ScanVolumeLegacy(string scope,CancellationToken ct){
  string root=Path.GetFullPath(scope??@"C:\");Core.Safe(root);var data=new Inventory{Scope=root};var drive=new DriveInfo(Path.GetPathRoot(root));data.VolumeUsed=drive.TotalSize-drive.TotalFreeSpace;
  var map=Origins(root);var unknown=Place("其他或未知","未识别来源","创建软件及用途未知，仅展示。");
  var first=map.Where(p=>Core.Under(root,p.Key)).OrderByDescending(p=>p.Key.Length).Select(p=>p.Value).FirstOrDefault()??unknown;
  var stack=new Stack<Tuple<string,Origin>>();stack.Push(Tuple.Create(root,first));var ids=new HashSet<Tuple<uint,ulong>>();var measuredIds=new HashSet<Tuple<uint,ulong>>();long cutoff=DateTime.UtcNow.AddDays(-7).Ticks;
  while(stack.Count>0){ct.ThrowIfCancellationRequested();var item=stack.Pop();string dir=item.Item1;Origin origin;
   if(!map.TryGetValue(dir.TrimEnd((char)92),out origin))origin=BrowserOrigin(dir,item.Item2);progress="盘面分析  "+dir;
   var key=origin.Group+"\n"+origin.Source;Bucket bucket;if(!data.Buckets.TryGetValue(key,out bucket))data.Buckets[key]=bucket=new Bucket{Origin=origin};
   try{foreach(var info in new DirectoryInfo(dir).EnumerateFileSystemInfos()){
    ct.ThrowIfCancellationRequested();try{var a=info.Attributes;string p=info.FullName;
     if((a&(FileAttributes.ReparsePoint|FileAttributes.Offline))!=0){bucket.Partial=true;data.Skip(p,"链接或离线占位，未统计",false);continue;}
     if((a&FileAttributes.Directory)!=0){if(info.Name.Equals("$Recycle.Bin",StringComparison.OrdinalIgnoreCase)&&dir.TrimEnd((char)92).Length==2){data.Skip(p,"回收站单列",false);continue;}stack.Push(Tuple.Create(p,origin));continue;}
     if(dir.TrimEnd((char)92).Length==2&&info.Name.Equals("pagefile.sys",StringComparison.OrdinalIgnoreCase)){data.Skip(p,"分页文件单列",false);continue;}
     NativeFile n;using(var h=CreateFileW(p,0,7,IntPtr.Zero,3,0,IntPtr.Zero)){if(h.IsInvalid||!GetFileInformationByHandle(h,out n)){bucket.Partial=true;data.Skip(p,"无法核实文件标识",true);continue;}}
     var file=(FileInfo)info;long size=((long)n.LengthHigh<<32)|n.LengthLow;
     var identity=Tuple.Create(n.Volume,((ulong)n.IndexHigh<<32)|n.IndexLow);
     var fileBucket=FileBucket(data,bucket,dir,info.Name);if(fileBucket.Origin.Measured&&(n.Links<=1||measuredIds.Add(identity)))fileBucket.AddFinding(size,p);
     if(n.Links>1&&!ids.Add(identity)){data.HardLinks++;continue;}
     fileBucket.Count++;fileBucket.Bytes+=size;data.Count++;data.Bytes+=size;
     if(!fileBucket.Origin.Measured&&fileBucket.Examples.Count<60)fileBucket.Examples.Add(Core.Bytes(size)+"　"+p);
     if(origin.Match==null||n.Links!=1||file.LastWriteTimeUtc.Ticks>=cutoff||!origin.Match(file)||(a&(FileAttributes.System|FileAttributes.ReadOnly|FileAttributes.Encrypted))!=0)continue;
     var entry=new Entry{Path=p,Size=size,Stamp=file.LastWriteTimeUtc.Ticks};var f=FileRow(entry,origin.Kind,origin.Why);f.Plan.ExpectedIdentity=f.Identity=n.Volume+"-"+n.IndexHigh+"-"+n.IndexLow+"-"+n.CreateHigh+"-"+n.CreateLow;f.OriginKey=key;f.Recommended=origin.Kind!="错误报告";f.Marked=f.Recommended;if(f.Recommended)f.Detail="推荐："+f.Detail;data.Candidates.Add(f);
    }catch(IOException ex){bucket.Partial=true;data.Skip(dir,ex.Message,true);}catch(ArgumentException ex){bucket.Partial=true;data.Skip(dir,ex.Message,true);}catch(NotSupportedException ex){bucket.Partial=true;data.Skip(dir,ex.Message,true);}catch(UnauthorizedAccessException){bucket.Partial=true;data.Skip(dir,"无权访问",true);}
   }}catch(IOException ex){bucket.Partial=true;data.Skip(dir,ex.Message,true);}catch(ArgumentException ex){bucket.Partial=true;data.Skip(dir,ex.Message,true);}catch(NotSupportedException ex){bucket.Partial=true;data.Skip(dir,ex.Message,true);}catch(UnauthorizedAccessException){bucket.Partial=true;data.Skip(dir,"目录无权访问",true);}
  }
  unreadable+=data.Misses;ct.ThrowIfCancellationRequested();pendingInventory=data;return data.Candidates;
 }
}
}



