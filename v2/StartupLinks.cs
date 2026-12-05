using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
namespace DiskKeeper {
partial class Desktop {
 static string DisabledLinks{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"小杨电脑优化","暂停的启动快捷方式");}}
 static string StartupFolder{get{return Environment.GetFolderPath(Environment.SpecialFolder.Startup);}}
 static bool HasShellOverride(string filename){
  foreach(var hive in new[]{Microsoft.Win32.Registry.CurrentUser,Microsoft.Win32.Registry.LocalMachine})using(var key=hive.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\StartupFolder"))if(key!=null&&key.GetValue(filename)!=null)return true;return false;
 }
 IEnumerable<Finding> StartupLinks(){
  string shared=Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup);
  foreach(string folder in new[]{StartupFolder,shared,DisabledLinks}){
   if(!Directory.Exists(folder))continue;string[] entries;
   try{Core.Safe(folder);entries=Directory.GetFiles(folder);}catch(UnauthorizedAccessException){unreadable++;continue;}catch(IOException){unreadable++;continue;}
   foreach(string path in entries){
    string ext=Path.GetExtension(path).ToLowerInvariant();bool link=ext==".lnk";
    if(!link&&!new[]{".exe",".bat",".cmd",".url",".vbs"}.Contains(ext))continue;
    var row=new Finding{Name=Path.GetFileNameWithoutExtension(path),Path=path,Category=folder==DisabledLinks?"已暂停快捷方式":link?"启动快捷方式":"启动目录文件",IconPath=link?ShortcutProgram(path):LocalProgramPath(path)};
    if(folder==DisabledLinks){if(!link)continue;row.StartupState="已禁用 · 已移出启动目录";row.Detail="恢复前检查启动目录和同名批准记录。";row.Value=false;}
    else{ReadLoginState(row,new LoginControl{Hive=folder==shared?Microsoft.Win32.RegistryHive.LocalMachine:Microsoft.Win32.RegistryHive.CurrentUser,Group="StartupFolder",View=NativeView,Name=Path.GetFileName(path),Shortcut=path});if(!link&&row.Value is bool){row.Value=null;row.Detail+=" 此类型只能在系统中管理。";}}
    yield return row;
   }
  }
 }
 static string ShortcutProgram(string path){
  dynamic shell=null,link=null;
  try{shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));link=shell.CreateShortcut(path);return LocalProgramPath((string)link.TargetPath);}
  catch(System.Runtime.InteropServices.COMException){return null;}finally{ReleaseCom((object)link);ReleaseCom((object)shell);}
 }
 void ToggleStartup(bool enable){
  ToggleStartupRow(Selected(10),enable);}
 void ToggleStartupRow(Finding f,bool enable){if(f==null)return;var task=f.Value as TaskSwitch;
  var login=f.Value as LoginControl;var state=SwitchState(f);if(!state.HasValue)return;bool on=state.Value;if(on==enable)return;
  if(!Confirm((enable?"启用":"禁用")+"所选启动项？\n"+f.Name+(task!=null?"\n启用后可按原任务条件执行。":"")))return;
  if(login!=null)SetLoginApproval(login,enable);else if(task!=null)SetUserTask(task,enable);else{
   string origin=on?StartupFolder:DisabledLinks,folder=on?DisabledLinks:StartupFolder;
   if(!String.Equals(Path.GetDirectoryName(f.Path),origin,StringComparison.OrdinalIgnoreCase)||!Path.GetExtension(f.Path).Equals(".lnk",StringComparison.OrdinalIgnoreCase)||HasShellOverride(Path.GetFileName(f.Path)))throw new IOException("快捷方式来源或 Windows 批准状态已变化，请重新扫描。");
   Core.Safe(f.Path);Directory.CreateDirectory(folder);Core.Safe(folder);string dest=Path.Combine(folder,Path.GetFileName(f.Path));File.Move(f.Path,dest);
   if(!File.Exists(dest)||File.Exists(f.Path))throw new IOException("未确认变更后的快捷方式位置，请刷新核对。");
  }
  Record("已核验"+(enable?"启用 ":"禁用 ")+f.Name);ScanMany(new[]{10});
 }
 void Details(int page){var f=Selected(page);if(f==null){progress="请先选中一项";return;}var text=f.Name+"\r\n"+f.Path+"\r\n\r\n"+f.Detail;
  if(page!=2&&File.Exists(f.Path)&&new[]{".txt",".md",".log",".csv"}.Contains(Path.GetExtension(f.Path).ToLowerInvariant()))using(var reader=File.OpenText(f.Path)){char[] preview=new char[800];int read=reader.Read(preview,0,preview.Length);text+="\r\n\r\n"+new string(preview,0,read);}
  using(var w=new Form{Text="项目详情",Width=700,Height=390,StartPosition=FormStartPosition.CenterParent}){w.Controls.Add(new TextBox{Dock=DockStyle.Fill,Text=text,ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Both});w.ShowDialog(this);}}
}
}
