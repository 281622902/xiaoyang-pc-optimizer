using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
[assembly:AssemblyTitle("小杨电脑优化安装程序")]
[assembly:AssemblyVersion("2.3.11.0")]
public class InstallWindow : Form {
 const string Product="小杨电脑优化";
 TextBox path=new TextBox();
 Button change=new Button(), install=new Button(), cancel=new Button();
 bool busy;
 public InstallWindow(){
 Text=Product+" 安装"; Font=new Font("Microsoft YaHei UI",10); BackColor=Color.White;
 AutoScaleMode=AutoScaleMode.Dpi; ClientSize=new Size(550,250); FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=false; StartPosition=FormStartPosition.CenterScreen;
 Controls.Add(new Label{Text="安装"+Product,Font=new Font(Font.FontFamily,18,FontStyle.Bold),AutoSize=true,Location=new Point(24,22)});
 Controls.Add(new Label{Text="版本 2.3.11",AutoSize=true,ForeColor=Color.DimGray,Location=new Point(27,66)});
 Controls.Add(new Label{Text="安装位置",AutoSize=true,Location=new Point(27,108)});
 path.SetBounds(28,138,383,30);path.Text=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs",Product);path.ReadOnly=true;Controls.Add(path);
 change.SetBounds(419,135,104,32);change.Text="更改位置…";Controls.Add(change);change.Click+=delegate{using(var p=new FolderBrowserDialog()){p.Description="选择安装位置";p.SelectedPath=Directory.Exists(path.Text)?path.Text:Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);if(p.ShowDialog(this)==DialogResult.OK){var dir=new DirectoryInfo(p.SelectedPath);path.Text=String.Equals(dir.Name,Product,StringComparison.OrdinalIgnoreCase)?dir.FullName:Path.Combine(dir.FullName,Product);}}};
 install.SetBounds(320,195,98,36);install.Text="安装";install.BackColor=Color.Teal;install.ForeColor=Color.White;install.FlatStyle=FlatStyle.Flat;install.Click+=Run;Controls.Add(install);
 cancel.SetBounds(427,195,96,36);cancel.Text="取消";cancel.Click+=delegate{Close();};Controls.Add(cancel);AcceptButton=install;CancelButton=cancel;
 Shown+=delegate{string existing=FindInstalled();if(existing!=null){path.Text=Path.GetDirectoryName(existing);change.Enabled=false;if(IsNew(existing))ShowOptions(existing);else install.Text="更新";}}; FormClosing+=delegate(object s,FormClosingEventArgs e){if(busy)e.Cancel=true;};
 }
 async void Run(object sender,EventArgs args){
 string dest=path.Text;busy=true;change.Enabled=cancel.Enabled=install.Enabled=false;install.Text="安装中…";
 try{int code=await Task.Run(()=>InstallPackage(dest));if(code==1602)return;if(code!=0&&code!=3010)throw new Exception("Windows Installer 返回 "+code);
 string exe=FindInstalled(); if(exe==null || !IsNew(exe))throw new Exception("无法定位已安装的主程序。"); busy=false;ShowOptions(exe);}
 catch(Exception ex){MessageBox.Show(this,ex.Message,"安装提示");}
 finally{busy=false;if(!IsDisposed){change.Enabled=cancel.Enabled=install.Enabled=true;install.Text="安装";}}
 }
 static bool IsNew(string exe){var v=FileVersionInfo.GetVersionInfo(exe);return new Version(v.FileMajorPart,v.FileMinorPart,v.FileBuildPart,v.FilePrivatePart)>=new Version(2,3,11,0);} static string FindInstalled(){
 var path=new System.Text.StringBuilder(32768);uint size=(uint)path.Capacity;
 int state=MsiGetComponentPath("{486D9045-AC94-4E53-B69A-FF201EAE2310}","{40E666B8-B248-4584-9D07-FE3370086DDA}",path,ref size);
 return state==3 && File.Exists(path.ToString())?path.ToString():null;
 }
 [System.Runtime.InteropServices.DllImport("msi.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
 static extern int MsiGetComponentPath(string product,string component,System.Text.StringBuilder path,ref uint length);
 static string LinkPath(Environment.SpecialFolder folder){return Path.Combine(Environment.GetFolderPath(folder),Product+".lnk");}
 public static void ApplyLink(string link,string exe,bool enabled){
 if(!enabled && !File.Exists(link))return;
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 dynamic item=shell.CreateShortcut(link);
 if(File.Exists(link) && !String.Equals((string)item.TargetPath,exe,StringComparison.OrdinalIgnoreCase))
 throw new IOException("此处已有同名快捷方式，请检查："+link);
 if(!enabled){File.Delete(link);return;}
 item.TargetPath=exe;item.WorkingDirectory=Path.GetDirectoryName(exe);item.IconLocation=exe+",0";item.Save();
 }
 public void ShowOptions(string exe){
 Controls.Clear();AcceptButton=null;CancelButton=null;
 Controls.Add(new Label{Text="安装完成",Font=new Font(Font.FontFamily,18,FontStyle.Bold),AutoSize=true,Location=new Point(26,20)});
 Controls.Add(new Label{Text=exe,AutoEllipsis=true,Location=new Point(30,64),Size=new Size(485,27)});
 var desktop=new CheckBox{Text="创建桌面快捷方式",AutoSize=true,Checked=true,Location=new Point(30,107)};
 var startup=new CheckBox{Text="登录 Windows 时自动启动",AutoSize=true,Checked=File.Exists(LinkPath(Environment.SpecialFolder.Startup)),Location=new Point(30,146)};
 var done=new Button{Text="完成",Location=new Point(425,193),Size=new Size(97,36),BackColor=Color.Teal,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
 done.Click+=delegate{try{ApplyLink(LinkPath(Environment.SpecialFolder.DesktopDirectory),exe,desktop.Checked);ApplyLink(LinkPath(Environment.SpecialFolder.Startup),exe,startup.Checked);Close();}catch(Exception e){MessageBox.Show(this,e.Message,"选项未全部保存");}};
 Controls.AddRange(new Control[]{desktop,startup,done});AcceptButton=done;
 }
 static int InstallPackage(string dest){string tmp=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"XY-"+Guid.NewGuid().ToString("N"))).FullName;string msi=Path.Combine(tmp,"XiaoYang.msi");
 try{using(var key=Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full")){if(key==null || Convert.ToInt32(key.GetValue("Release",0))<528040){string runtime=Path.Combine(tmp,"dotnet48.exe");try{using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("runtime"))using(var output=File.Create(runtime))stream.CopyTo(output);using(var rp=Process.Start(runtime)){rp.WaitForExit();if(rp.ExitCode==3010)throw new Exception("运行库已更新，请重启后继续安装。");if(rp.ExitCode!=0)return rp.ExitCode;}}finally{if(File.Exists(runtime))File.Delete(runtime);}}}using(var src=Assembly.GetExecutingAssembly().GetManifestResourceStream("package"))using(var f=File.Create(msi))src.CopyTo(f);
 using(var proc=Process.Start(Path.Combine(Environment.SystemDirectory,"msiexec.exe"),"/i \""+msi+"\" INSTALLDIR=\""+dest+"\" /qb /norestart"+(FindInstalled()!=null?" REINSTALL=ALL REINSTALLMODE=vomus":""))){proc.WaitForExit();return proc.ExitCode;}}
 finally{if(File.Exists(msi))File.Delete(msi);Directory.Delete(tmp,false);}}
 [STAThread] public static void Main(){Application.EnableVisualStyles();Application.Run(new InstallWindow());}
}


