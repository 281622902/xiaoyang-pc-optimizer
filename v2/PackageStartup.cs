using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Microsoft.Win32;
namespace DiskKeeper {
partial class Desktop {
 void CollectPackageStartup(List<Finding> rows,CancellationToken ct){
  const string script=@"
$ProgressPreference='SilentlyContinue'
foreach($pkg in Get-AppxPackage){
 if($pkg.IsFramework -or $pkg.IsResourcePackage){continue}
 try{
  $manifest=Get-AppxPackageManifest -Package $pkg -ErrorAction Stop
  foreach($task in $manifest.SelectNodes(""//*[local-name()='Extension' and @Category='windows.startupTask']/*[local-name()='StartupTask']"")){
   $id=$task.GetAttribute('TaskId')
   if($id){($pkg.Name,$pkg.PackageFamilyName,$id,$task.GetAttribute('DisplayName')) -join [char]9}
  }
 }catch{'!unread'}
}";
  try{
   foreach(string line in Lines(WinPS(script,ct:ct))){
    ct.ThrowIfCancellationRequested();
    if(line=="!unread"){unreadable++;continue;}
    var parts=line.Split('\t');if(parts.Length!=4||parts[2].Contains("\\"))continue;
    string family=parts[1],id=parts[2],name=parts[3];
    if(String.IsNullOrEmpty(name)||name.StartsWith("ms-resource:",StringComparison.OrdinalIgnoreCase))name=parts[0];
    string state="无法确定 · 状态未登记",evidence="已声明登录任务，当前用户没有可核实的状态记录。";
    try{
     var value=ReadValue(RegistryHive.CurrentUser,NativeView,@"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData\"+family+"\\"+id,"State");
     if(value is int){
      string[] labels={"已禁用 · 当前用户登录","已禁用 · 用户设置","已启用 · 当前用户登录","已禁用 · 管理策略","已启用 · 管理策略"};
      int index=(int)value;state=index>=0&&index<labels.Length?labels[index]:"无法确定 · 未知状态码";
      evidence="已安装包清单与用户状态码 "+index+" 已匹配。";
     }
    }catch(UnauthorizedAccessException){state="无法确定 · 状态拒绝访问";}catch(System.Security.SecurityException){state="无法确定 · 权限受限";}
    rows.Add(new Finding{Name=name,Path=family+" / "+id,Category="打包应用登录",StartupState=state,Detail=evidence+" 此应用的登录授权可在 Windows「启动应用」管理。"});
   }
  }catch(IOException){unreadable++;}catch(System.ComponentModel.Win32Exception){unreadable++;}
 }
}
}