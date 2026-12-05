using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Microsoft.Win32;
using System.Threading;
using System.Windows.Forms;

namespace DiskKeeper {
partial class Desktop {
 // Only detached, still-running uninstallers are retained. They belong to Windows or
 // the vendor and must never be terminated when the main window closes.
 readonly Dictionary<string,Tuple<int,DateTime>> detachedUninstallers=new Dictionary<string,Tuple<int,DateTime>>(StringComparer.OrdinalIgnoreCase);

 static string UserUninstallExe(Installed app){
  if(String.IsNullOrWhiteSpace(app.UserUninstaller)||String.IsNullOrWhiteSpace(app.Location))return null;
  try{
   string raw=app.UserUninstaller.Trim();
   if(raw.Length>=2&&raw[0]=='"'&&raw[raw.Length-1]=='"')raw=raw.Substring(1,raw.Length-2);
   if(raw.IndexOf('"')>=0||!Path.IsPathRooted(raw)||!File.Exists(raw))return null;
   string exe=Path.GetFullPath(raw),dir=Path.GetDirectoryName(exe);
   string baseDir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs");
   if(!Core.Under(dir,baseDir)||String.Equals(dir,baseDir,StringComparison.OrdinalIgnoreCase)||
      !String.Equals(dir,Path.GetFullPath(app.Location).TrimEnd(Path.DirectorySeparatorChar),StringComparison.OrdinalIgnoreCase))return null;
   string name=Path.GetFileName(exe);
   if(!String.Equals(name,"Uninstall.exe",StringComparison.OrdinalIgnoreCase)&&!String.Equals(name,"unins000.exe",StringComparison.OrdinalIgnoreCase))return null;
   Core.Safe(exe);return exe;
  }catch(IOException){return null;}catch(UnauthorizedAccessException){return null;}catch(ArgumentException){return null;}catch(NotSupportedException){return null;}
 }
 static Installed Registered(Installed expected){
  return Installed.Read().FirstOrDefault(a=>String.Equals(a.Registration,expected.Registration,StringComparison.OrdinalIgnoreCase)&&
   String.Equals(a.Location,expected.Location,StringComparison.OrdinalIgnoreCase)&&a.ProductCode==expected.ProductCode&&a.Name==expected.Name);
 }
 static bool? StillRegistered(Installed app){
  bool unknown=false;
  foreach(var view in new[]{RegistryView.Registry64,RegistryView.Registry32}){
   try{using(var root=RegistryKey.OpenBaseKey(app.Hive,view))using(var key=root.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\"+app.KeyName))if(key!=null)return true;}
   catch(UnauthorizedAccessException){unknown=true;}catch(System.Security.SecurityException){unknown=true;}catch(IOException){unknown=true;}
  }
  return unknown?(bool?)null:false;
 }
 static string UninstallResult(int code,bool? present){
  if(!present.HasValue)return "返回码 "+code+"，卸载登记无法读取，完成状态待核实";
  bool registered=present.Value;
  if(code==1602||code==1223)return registered?"用户取消，登记仍在":"返回取消，登记已移除";
  if(code!=0&&code!=3010&&code!=1641)return "卸载失败（返回码 "+code+"），登记"+(registered?"仍在":"已移除");
  if(registered)return "程序已退出，卸载尚未证实（登记仍在）";
  return code==0?"卸载完成，登记已移除":"登记已移除，系统报告需要重启";
 }
 int dateDirection;
 static DateTime InstallDay(Finding f){DateTime date;return DateTime.TryParseExact(((Installed)f.Value).Date,new[]{"yyyyMMdd","yyyy-MM-dd","yyyy/M/d"},System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out date)?date:DateTime.MinValue;}
 void UninstallRows(List<Finding> batch){
  if(batch.Count==0){progress="请先选择软件";return;}
  var apps=batch.Select(f=>(Installed)f.Value).ToList();
  var exes=apps.Select(UserUninstallExe).ToList();
  if(apps.Select((a,i)=>a.ProductCode==null&&exes[i]==null).Any(v=>v)){
   External("请在 Windows 已安装应用中选择 "+String.Join("、",apps.Select(a=>a.Name)),"ms-settings:appsfeatures");return;
  }
  if(apps.Count>1&&!Confirm("依次启动这 "+apps.Count+" 款软件各自的卸载程序？"))return;
   string outcome="卸载未开始";Run(ct=>{
    var reports=new List<string>();
    for(int i=0;i<apps.Count&&!ct.IsCancellationRequested;i++){
     var app=apps[i];var fresh=Registered(app);string result;
     if(fresh==null||UserUninstallExe(fresh)!=exes[i])result="登记或卸载入口已变化，已跳过";
     else try{result=WaitUninstall(app,exes[i],ct);}catch(System.ComponentModel.Win32Exception e){result=e.NativeErrorCode==1223?"用户取消系统授权":"无法启动卸载程序："+e.Message;}
     catch(IOException e){result="卸载未完成："+e.Message;}catch(UnauthorizedAccessException e){result="权限不足："+e.Message;}
     string line=app.Name+" · "+result;reports.Add(line);Record(line);
     if(ct.IsCancellationRequested||!result.StartsWith("卸载完成",StringComparison.Ordinal))break;
    }
    outcome=reports.Count==0?"已取消卸载队列":String.Join("；",reports);
    if(reports.Count<apps.Count)outcome+=" · 剩余 "+(apps.Count-reports.Count)+" 项未启动";
    var rows=ScanPage(8,CancellationToken.None,new[]{8});
    UI(()=>{var checkedIds=new HashSet<string>(pages[8].Rows.Where(x=>x.Marked).Select(x=>((Installed)x.Value).Registration),StringComparer.OrdinalIgnoreCase);
     foreach(var r in rows)r.Marked=checkedIds.Contains(((Installed)r.Value).Registration);
     Results(8,rows);HomeResult snap;if(snapshots.TryGetValue(8,out snap)){snap.Rows=rows;snap.State="处理后";snap.Text=CardText(8,rows);snap.Note=outcome;notes[8].Text=snap.Text;finished[8]=DateTime.Now;UpdateOverview("卸载清单已回读");}
     pages[8].Detail.Text=outcome;});
   },false,()=>outcome);
 }
 string WaitUninstall(Installed app,string exe,CancellationToken ct){
  Tuple<int,DateTime> prior;if(detachedUninstallers.TryGetValue(app.Registration,out prior)){
   try{using(var running=Process.GetProcessById(prior.Item1))if(!running.HasExited&&running.StartTime==prior.Item2)return "已有卸载程序正在运行，请在其窗口完成或取消";}catch(ArgumentException){}catch(InvalidOperationException){}
   detachedUninstallers.Remove(app.Registration);
  }
  if(ct.IsCancellationRequested)return "已取消，尚未启动";
  var info=exe==null?new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"msiexec.exe"),"/x "+app.ProductCode):new ProcessStartInfo(exe){WorkingDirectory=Path.GetDirectoryName(exe)};
  info.UseShellExecute=true;var proc=Process.Start(info);if(proc==null)throw new IOException("系统未返回进程，完成状态待核实");
  try{
   progress="等待 "+app.Name+" 的卸载窗口。取消任务可停止等待，后续项目不会启动。";
   while(!proc.WaitForExit(150))if(ct.IsCancellationRequested){detachedUninstallers[app.Registration]=Tuple.Create(proc.Id,proc.StartTime);return "已停止等待，外部卸载仍可能继续，请在其窗口完成或取消后重新扫描";}
   var code=proc.ExitCode;bool? present=StillRegistered(app);
   for(int i=0;i<8&&present==true&&code==0&&!ct.WaitHandle.WaitOne(200);i++)present=StillRegistered(app);
   return UninstallResult(code,present);
  }finally{proc.Dispose();}
 }
}
}
