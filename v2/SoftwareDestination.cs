using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32.SafeHandles;

namespace DiskKeeper {
partial class Desktop {
 const string PortableKind="已验证单文件便携副本";
 sealed class SoftwareTransfer {public Finding Row;public string Actual,Reason,Folder;public bool Ready;}
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool GetVolumePathName(string file,StringBuilder path,uint length);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool GetVolumeNameForVolumeMountPoint(string path,StringBuilder name,uint length);
 [DllImport("kernel32.dll",EntryPoint="CreateFileW",CharSet=CharSet.Unicode,SetLastError=true)]static extern SafeFileHandle OpenMoveDirectory(string path,uint rights,uint share,IntPtr security,uint disposition,uint flags,IntPtr template);
 static string VolumeId(string path){var mount=new StringBuilder(1024);var id=new StringBuilder(128);if(!GetVolumePathName(path,mount,(uint)mount.Capacity)||!GetVolumeNameForVolumeMountPoint(mount.ToString(),id,(uint)id.Capacity))throw new IOException("无法核实目标所在的本机卷");return id.ToString();}
 void SetSoftwareFolder(string dir){if(!Directory.Exists(dir))throw new IOException("目标目录不存在或当前无法读取");softwareFolder=Path.GetFullPath(dir);softwareTarget.Text="搬家到："+softwareFolder;tips.SetToolTip(softwareTarget,softwareFolder);}
 void PickPortable(){using(var dlg=new OpenFileDialog{Title="选择小杨电脑优化同版单文件便携副本",Filter="便携程序|*.exe"}){if(dlg.ShowDialog(this)==DialogResult.OK)AddPortable(dlg.FileName);}}
 static void VerifyPortable(string path,CancellationToken ct){
  string own=Assembly.GetExecutingAssembly().Location;if(!File.Exists(path)||String.Equals(Path.GetFullPath(path),own,StringComparison.OrdinalIgnoreCase)||Protected(path))throw new IOException("请选择独立个人目录中的本版便携副本");
  Core.Safe(path);FileStreams.PlainData(path);
  foreach(var app in Installed.Read()){var loc=app.Location;if(String.IsNullOrWhiteSpace(loc)||!Path.IsPathRooted(loc)||!Directory.Exists(loc))continue;if(Path.GetFullPath(loc).Length>3&&Core.Under(path,loc))throw new IOException("源位于已登记的安装目录，不能作为独立便携副本");}
  using(var a=File.OpenRead(own))using(var b=File.OpenRead(path))if(!Core.Equal(a,b,ct))throw new IOException("仅支持与当前版本逐字节一致的单文件便携副本");
 }
 void AddPortable(string path){VerifyPortable(path,CancellationToken.None);var info=new FileInfo(path);var v=pages[4];if(v.Rows.Any(x=>String.Equals(x.Path,info.FullName,StringComparison.OrdinalIgnoreCase)))return;
  v.Rows.Add(new Finding{Name=info.Name,Category=PortableKind,Path=info.FullName,Size=info.Length,File=new Entry{Path=info.FullName,Size=info.Length,Stamp=info.LastWriteTimeUtc.Ticks},Detail="用户指定的单文件便携副本。可以直接选择目标文件夹。"});Render(v);RefreshSoftwareSummary();}
 void RefreshSoftwareSummary(){HomeResult result;if(snapshots.TryGetValue(4,out result)&&finished.ContainsKey(4)){result.Rows=pages[4].Rows;result.Text=CardText(4,result.Rows);notes[4].Text=result.Text;UpdateBadges();}}
 const string storeQuery="Get-AppxVolume | Where-Object {!$_.IsOffline} | ForEach-Object {$_.PackageStorePath}";
 static SoftwareTransfer ResolveSoftware(Finding row,string dir,string[] stores){
  var result=new SoftwareTransfer{Row=row,Folder=dir};
  try{
   if(row.Category!=PortableKind&&row.Category!="Windows 应用包")throw new IOException(row.Category=="厂商入口"?"使用厂商存储管理。实际目录由厂商选择。":"未核实直接迁移能力。请备份配置后核对重装方式。");
   if(String.IsNullOrEmpty(dir)||!Directory.Exists(dir))throw new IOException("请先在页底选择现有可访问目录，再打开预览");
   Core.Safe(dir);if(row.Category==PortableKind){
    VerifyPortable(row.Path,CancellationToken.None);if(Protected(dir))throw new IOException("请选择个人可写目录");
    result.Actual=Path.Combine(dir,Path.GetFileName(row.Path));
    if(File.Exists(result.Actual)||Directory.Exists(result.Actual))throw new IOException("目标同名或已在原位置，不覆盖");
    if(new DriveInfo(Path.GetPathRoot(dir)).AvailableFreeSpace<row.Size)throw new IOException("目标空间不足");
    using(var access=OpenMoveDirectory(dir,2,7,IntPtr.Zero,3,0x02000000,IntPtr.Zero))if(access.IsInvalid)throw new IOException("目标目录没有新建文件权限");
    result.Reason=VolumeId(row.Path)==VolumeId(dir)?"同卷改位置，不释放该卷空间":"复制并校验后移除源副本";
   }else{
    var volume=VolumeId(dir);if(volume==VolumeId(row.Path))throw new IOException("与当前安装位置同卷。Windows 应用包只能跨应用卷移动");
    foreach(var store in stores){if(VolumeId(store)==volume){result.Actual=store;break;}}
    if(result.Actual==null)throw new IOException("所选位置所在卷未登记为在线 Windows 应用卷");
    result.Reason="系统存储根："+result.Actual+"。具体包目录由 Windows 分配，执行后回读。";
   }result.Ready=true;
  }catch(Exception ex){result.Reason=ex.Message;}return result;
 }
 void PreviewSoftware(List<Finding> rows){
  if(rows.Count==0)return;string dest=softwareFolder;
  Run(ct=>{string[] stores={};string error=null;if(dest!=null&&rows.Any(f=>f.Category=="Windows 应用包"))try{stores=Lines(WinPS(storeQuery,ct:ct));}catch(OperationCanceledException){throw;}catch(Exception ex){error=ex.Message;}
   var plan=rows.Select(f=>ResolveSoftware(f,dest,stores)).ToList();if(error!=null)foreach(var r in plan.Where(x=>x.Row.Category=="Windows 应用包")){r.Ready=false;r.Reason="读取在线应用卷失败："+error;}
   UI(()=>{var allowed=plan.Where(x=>x.Ready).ToList();var panel=ReviewPanel(4,plan.Select(x=>x.Row.Name+"　"+(x.Ready?"可执行":"跳过")+"\r\n来源："+x.Row.Path+"\r\n所选文件夹："+(dest??"尚未选择")+"\r\n实际目的地："+(x.Actual??"无")+"\r\n"+x.Reason),"本次 "+plan.Count+" 款 · 可执行 "+allowed.Count+" 款",()=>{if(allowed.Count==0||!Confirm("确认只迁移预览中可执行的 "+allowed.Count+" 款？"))return false;ExecuteSoftware(allowed);return true;});
    foreach(var button in panel.Controls.Find("ExecuteReview",true))button.Enabled=allowed.Count>0;
   });},true);
 }
 void ExecuteSoftware(List<SoftwareTransfer> transfers){
  Run(ct=>{foreach(var prior in transfers){ct.ThrowIfCancellationRequested();var row=prior.Row;
    try{var check=ResolveSoftware(row,prior.Folder,row.Category==PortableKind?new string[0]:Lines(WinPS(storeQuery,ct:ct)));
     if(!check.Ready||!String.Equals(check.Actual,prior.Actual,StringComparison.OrdinalIgnoreCase))throw new IOException("目标条件已变化："+check.Reason);
     string actual=check.Actual;if(row.Category==PortableKind){var transfer=new Plan{Source=row.Path,Other=actual,Size=row.Size,Stamp=row.File.Stamp,Kind="归档"};var journal=WriteMoveJournal(new[]{transfer});Record("便携迁移任务 "+journal);Core.Execute(transfer,ct,Record);File.AppendAllText(journal+".log","完成 "+row.Path+Environment.NewLine);}
     else{
      string cmd="$p=Get-AppxPackage | Where-Object {$_.PackageFullName -eq $env:DISKKEEPER_PACKAGE -and !$_.NonRemovable -and !$_.IsFramework -and !$_.IsResourcePackage -and !$_.IsDevelopmentMode};$v=Get-AppxVolume | Where-Object {!$_.IsOffline -and $_.PackageStorePath -eq $env:DISKKEEPER_STORE};if(!$p -or !$v){throw '包或目标卷不可用'};Move-AppxPackage -Package $p.PackageFullName -Volume $v -ErrorAction Stop;(Get-AppxPackage | Where-Object {$_.PackageFullName -eq $p.PackageFullName}).InstallLocation";
      actual=WinPS(cmd,row.Name,check.Actual);if(!Path.IsPathRooted(actual)||!Core.Under(actual,check.Actual))throw new IOException("系统返回位置待核实，请重新盘点");
     }
     string line=row.Name+" 已核实位置："+actual+"；启动与项目可读性待验证。";UI(()=>{row.Path=actual;if(row.File!=null)row.File.Path=actual;row.Marked=false;row.Detail=line;Render(pages[4]);RefreshSoftwareSummary();pages[4].Detail.Text=line;});Record(line);SaveHistory(line);
    }catch(OperationCanceledException){throw;}catch(Exception ex){string why=row.Name+" · "+ex.Message;Record(why);UI(()=>pages[4].Detail.Text=why);}
   }});
 }
}
}