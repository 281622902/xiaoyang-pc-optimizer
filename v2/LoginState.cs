using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security;
using System.Windows.Forms;
using Microsoft.Win32;

namespace DiskKeeper {
partial class Desktop {
 const string ApprovalRoot = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";
 const string PolicyRoot = @"Software\Microsoft\Windows\CurrentVersion\Policies\Explorer";
 static RegistryView NativeView {get{return Environment.Is64BitOperatingSystem?RegistryView.Registry64:RegistryView.Registry32;}}
 sealed class LoginControl {
  public RegistryHive Hive; public RegistryView View; public string Group,Name,Command,Shortcut;
  public byte[] Record; public bool Enabled;
 }
 static bool? SwitchState(Finding f){
  if(f==null)return null;
  var login=f.Value as LoginControl;if(login!=null)return login.Enabled;
  var task=f.Value as TaskSwitch;if(task!=null)return task.Enabled;
  return f.Value is bool?(bool?)f.Value:null;
 }
 static object ReadValue(RegistryHive hive, RegistryView view,string path,string name){
  using(var root=RegistryKey.OpenBaseKey(hive,view))using(var key=root.OpenSubKey(path)){
   return key==null?null:key.GetValue(name,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
  }
 }
 static bool? DecodeApproval(object value){
  if(value==null)return true;
  var bytes=value as byte[];if(bytes==null||bytes.Length!=12)return null;
  switch(BitConverter.ToUInt32(bytes,0)){case 2:case 6:return true;case 3:return false;default:return null;}
 }
 static string ShortHive(RegistryHive hive){return hive==RegistryHive.CurrentUser?"HKCU":"HKLM";}
 static bool LoginPolicyDisabled(RegistryHive hive){
  return Convert.ToInt32(ReadValue(hive,NativeView,PolicyRoot,hive==RegistryHive.CurrentUser?"DisableCurrentUserRun":"DisableLocalMachineRun")??0)!=0;
 }
 static string ParsedProgram(string command){
  if(String.IsNullOrWhiteSpace(command))return null;
  string text=Environment.ExpandEnvironmentVariables(command.Trim()), path;
  if(text.StartsWith("\"")){int end=text.IndexOf('"',1);if(end<2)return null;path=text.Substring(1,end-1);}
  else{int end=text.IndexOf(".exe",StringComparison.OrdinalIgnoreCase);if(end<1)return null;path=text.Substring(0,end+4);}
  if(path.Length<3||path[1]!=':'||path[2]!='\\')return null;
  try{return new DriveInfo(path.Substring(0,1)).DriveType==DriveType.Fixed?path:null;}
  catch(IOException){return null;}catch(ArgumentException){return null;}catch(UnauthorizedAccessException){return null;}
 }
 static string LocalProgramPath(string command){var path=ParsedProgram(command);return path!=null&&File.Exists(path)?path:null;}
 static bool MissingProgram(string command){
  var path=ParsedProgram(command);if(path==null)return false;
  try{File.GetAttributes(path);return false;}catch(FileNotFoundException){return true;}catch(DirectoryNotFoundException){return true;}catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
 }
 static void ReadLoginState(Finding row,LoginControl item){
  row.Value=null;
  string where=ShortHive(item.Hive)+" · "+item.Group+" · "+(item.Shortcut!=null?"启动目录":item.View==RegistryView.Registry32?"32 位来源":"原生视图");
  try{
   if(item.Shortcut==null&&LoginPolicyDisabled(item.Hive)){row.StartupState="已禁用 · 登录策略";row.Detail=where+"。Explorer 组策略禁止处理该来源。";return;}
   string key=ApprovalRoot+item.Group;
   object raw=ReadValue(item.Hive,NativeView,key,item.Name);bool? enabled=DecodeApproval(raw);
   if(item.Hive==RegistryHive.LocalMachine){
    var perUser=ReadValue(RegistryHive.CurrentUser,NativeView,key,item.Name);
    if(perUser!=null&&DecodeApproval(perUser)!=enabled){row.StartupState="无法确定 · 批准记录冲突";row.Detail=where+"。当前用户和系统的同名批准记录不一致。";return;}
   }
   if(!enabled.HasValue){row.StartupState="无法确定 · 批准格式未知";row.Detail=where+"。记录长度或状态码不在本版核实范围。";return;}
   if(item.Shortcut==null&&String.IsNullOrWhiteSpace(item.Command)){row.StartupState="无法确定 · 登录命令为空";row.Detail=where+"。缺少可识别的登录命令。";return;}
   var bytes=raw as byte[];item.Record=bytes;item.Enabled=enabled.Value;
   if(item.Shortcut==null&&MissingProgram(item.Command)){row.StartupState=enabled.Value?"目标缺失 · 无法启动":"已禁用 · 目标缺失";row.Detail=where+"。本机固定磁盘上的命令目标已不存在。单项批准状态："+(enabled.Value?"允许":"禁用")+"。";return;}string scope=item.Hive==RegistryHive.CurrentUser?"当前用户登录":"所有用户登录";
   row.StartupState=(enabled.Value?"已启用 · ":"已禁用 · ")+scope;
   row.Detail=where+"。"+(bytes==null?"无单项禁用记录，按 Windows 默认登录配置。":"Windows 启动批准码 "+BitConverter.ToUInt32(bytes,0)+"。")+"此状态表示登录配置，进程是否成功启动需另行核实。";
   if(item.Hive!=RegistryHive.CurrentUser){row.Detail+=" 共享登录配置请在系统管理界面更改。";return;}
   if(bytes!=null&&BitConverter.ToUInt32(bytes,0)>3){row.Detail+=" 此记录含系统状态标志，本页只读。";return;}
   if(item.Shortcut!=null&&bytes==null){row.Value=true;return;}
   // Only change an existing, locally recognized ordinary approval record.
   if(bytes==null)row.Detail+=" 切换时创建当前用户的单项批准记录。";
   using(var root=RegistryKey.OpenBaseKey(item.Hive,NativeView))using(var writable=root.OpenSubKey(key,true)){
    if(writable!=null)row.Value=item;else row.Detail+=" 批准记录不可写。";
   }
  }catch(UnauthorizedAccessException){if(String.IsNullOrEmpty(row.StartupState))row.StartupState="无法确定 · 配置拒绝访问";row.Detail=where+"。当前用户没有所需的配置访问权限。";}
  catch(SecurityException){row.StartupState="无法确定 · 权限受限";row.Detail=where+"。注册表安全策略限制访问。";}
  catch(IOException){row.StartupState="无法确定 · 配置读取失败";row.Detail=where+"。重新扫描可复核当前配置。";}
 }
 static void SetLoginApproval(LoginControl item,bool enable){
  if(item.Hive!=RegistryHive.CurrentUser||(item.Record!=null&&(item.Record.Length!=12||BitConverter.ToUInt32(item.Record,0)>3)))throw new IOException("此类批准配置仅供查看。");
  if(item.Shortcut==null&&enable&&MissingProgram(item.Command))throw new IOException("登录命令的目标已不存在。");if(item.Shortcut!=null){if(!File.Exists(item.Shortcut)||!String.Equals(Path.GetDirectoryName(item.Shortcut),StartupFolder,StringComparison.OrdinalIgnoreCase))throw new IOException("快捷方式已变化。");}
  else if(LoginPolicyDisabled(item.Hive)||!Object.Equals(ReadValue(item.Hive,item.View,RunRegistry,item.Name),item.Command))throw new IOException("登录命令或组策略已变化，请重新扫描。");
  using(var root=RegistryKey.OpenBaseKey(item.Hive,NativeView))using(var key=root.OpenSubKey(ApprovalRoot+item.Group,true)){
   if(key==null)throw new IOException("当前用户批准配置不可写。");var raw=key.GetValue(item.Name);var previous=raw as byte[];
   if(item.Record==null?raw!=null:previous==null||!previous.SequenceEqual(item.Record))throw new IOException("批准记录已变化，请重新扫描。");
   var data=new byte[12];Array.Copy(BitConverter.GetBytes(enable?2:3),data,4);
   if(!enable)Array.Copy(BitConverter.GetBytes(DateTime.UtcNow.ToFileTimeUtc()),0,data,4,8);
   key.SetValue(item.Name,data,RegistryValueKind.Binary);
   var check=ReadValue(item.Hive,NativeView,ApprovalRoot+item.Group,item.Name) as byte[];
   if(check==null||!check.SequenceEqual(data))throw new IOException("Windows 回读与请求状态不一致，请刷新核对。");
  }
 }
 void CollectLogin(List<Finding> list,System.Threading.CancellationToken ct){
  foreach(var hive in new[]{RegistryHive.CurrentUser,RegistryHive.LocalMachine}){
   // Windows shares HKCU\Software across WOW64 views. HKLM\Software\...\Run is redirected.
   foreach(var view in hive==RegistryHive.LocalMachine&&Environment.Is64BitOperatingSystem?new[]{RegistryView.Registry64,RegistryView.Registry32}:new[]{NativeView}){
    ct.ThrowIfCancellationRequested();
    try{using(var root=RegistryKey.OpenBaseKey(hive,view))using(var key=root.OpenSubKey(RunRegistry)){
     if(key==null)continue;
     foreach(string name in key.GetValueNames()){
      var command=key.GetValue(name,null,RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
      var row=new Finding{Name=name,Category="登录启动",Path=key.Name,IconPath=LocalProgramPath(command)};
      ReadLoginState(row,new LoginControl{Hive=hive,View=view,Group=hive==RegistryHive.LocalMachine&&Environment.Is64BitOperatingSystem&&view==RegistryView.Registry32?"Run32":"Run",Name=name,Command=command});list.Add(row);
     }
    }}catch(UnauthorizedAccessException){unreadable++;}catch(SecurityException){unreadable++;}
   }
  }
 }
}
}