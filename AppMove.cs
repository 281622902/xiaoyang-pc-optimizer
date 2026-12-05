using System;
using System.Text;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Windows.Forms;
using System.Drawing;
namespace DiskKeeper {
partial class Desktop {
 static string WinPS(string command,string package=null,string store=null){
  string script="$ErrorActionPreference='Stop';[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false);"+command;
  var info=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),"-NoProfile -NonInteractive -EncodedCommand "+Convert.ToBase64String(Encoding.Unicode.GetBytes(script))){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
  if(package!=null)info.EnvironmentVariables["DISKKEEPER_PACKAGE"]=package;if(store!=null)info.EnvironmentVariables["DISKKEEPER_STORE"]=store;
  using(var proc=Process.Start(info)){var errors=proc.StandardError.ReadToEndAsync();string output=proc.StandardOutput.ReadToEnd();proc.WaitForExit();if(proc.ExitCode!=0)throw new IOException(errors.Result);return output.Trim();}
 }
 async void SystemMove(){
  using(var f=new Form{Text="Windows 应用移动",Size=new Size(690,380),StartPosition=FormStartPosition.CenterParent}){
   var stack=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,Padding=new Padding(12),WrapContents=false};f.Controls.Add(stack);
   var list=new ComboBox{Width=630,DropDownStyle=ComboBoxStyle.DropDownList};var volumes=new ComboBox{Width=630,DropDownStyle=ComboBoxStyle.DropDownList};
   var result=new TextBox{Width=630,Height=102,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical};var move=new Button{Text="移动所选应用",AutoSize=true,Enabled=false};
   stack.Controls.Add(new Label{Text="当前账户的应用包",AutoSize=true});stack.Controls.Add(list);stack.Controls.Add(new Label{Text="目标应用卷",AutoSize=true});stack.Controls.Add(volumes);stack.Controls.Add(move);stack.Controls.Add(result);
   string query="Get-AppxPackage | Where-Object {!$_.NonRemovable -and !$_.IsFramework -and !$_.IsResourcePackage -and !$_.IsDevelopmentMode} | ForEach-Object {$_.PackageFullName+'|'+$_.InstallLocation}";
   f.Shown+=async(o,e)=>{try{result.Text="正在读取系统应用卷…";var packages=await Task.Run(()=>WinPS(query));var targets=await Task.Run(()=>WinPS("Get-AppxVolume | Where-Object {!$_.IsOffline} | ForEach-Object {$_.PackageStorePath}"));if(f.IsDisposed)return;list.Items.AddRange(Lines(packages));volumes.Items.AddRange(Lines(targets));if(list.Items.Count>0)list.SelectedIndex=0;if(volumes.Items.Count>0)volumes.SelectedIndex=0;move.Enabled=list.Items.Count>0&&volumes.Items.Count>0;result.Text="Windows 在执行时核验包策略。若只有当前卷，请先在 Windows 存储设置中配置目标应用卷。";}catch(Exception ex){if(!f.IsDisposed)result.Text=ex.Message;}};
   bool moving=false;f.FormClosing+=(o,e)=>{if(moving)e.Cancel=true;};
   move.Click+=async(o,e)=>{var row=list.Text.Split('|');string dest=volumes.Text;if(Core.Under(row[1],dest)){result.Text="应用已在所选卷";return;}
    if(!Confirm("通过 Windows 移动 "+row[0]+" 到 "+dest+"？请先关闭该应用。"))return;move.Enabled=false;moving=true;
    try{var after=await Task.Run(()=>WinPS("$v=Get-AppxVolume | Where-Object {$_.PackageStorePath -eq $env:DISKKEEPER_STORE -and !$_.IsOffline};if(!$v){throw '目标卷离线'};Move-AppxPackage -Package $env:DISKKEEPER_PACKAGE -Volume $v; (Get-AppxPackage | Where-Object {$_.PackageFullName -eq $env:DISKKEEPER_PACKAGE}).InstallLocation",row[0],dest));
     result.Text="安装位置："+after+"\r\n目标卷核实："+(Path.IsPathRooted(after)&&Core.Under(after,dest)?"通过":"未确认")+"\r\n启动与原项目可读性：待用户验证。";Record(result.Text);}
    catch(Exception ex){result.Text="系统移动未确认："+ex.Message;}finally{moving=false;move.Enabled=true;}};
   f.ShowDialog(this);
  }await Task.FromResult(0);
 }
 static string[] Lines(string data){return data.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);}
}
}
