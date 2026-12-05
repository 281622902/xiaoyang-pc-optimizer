using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using System.Runtime.InteropServices;
namespace DiskKeeper {
static class MemoryTool {
 const string PathName=@"D:\Software（软件与游戏）\Apps\轻量内存清理\memreduct.exe";
 [DllImport("user32")]static extern bool ShowWindowAsync(IntPtr h,int cmd);
 [DllImport("user32")]static extern bool SetForegroundWindow(IntPtr h);
 public static bool Available{get{return File.Exists(PathName);}} public static void Open(){try{if(!File.Exists(PathName)){MessageBox.Show("未找到 Mem Reduct，请检查安装位置。\n"+PathName);return;}
  foreach(var p in Process.GetProcessesByName("memreduct"))using(p){if(p.MainWindowHandle!=IntPtr.Zero){ShowWindowAsync(p.MainWindowHandle,9);SetForegroundWindow(p.MainWindowHandle);}else MessageBox.Show("Mem Reduct 已在运行。请从 Windows 通知区域打开它的界面。");return;}
  Process.Start(new ProcessStartInfo(PathName){WorkingDirectory=Path.GetDirectoryName(PathName),UseShellExecute=true});
 }catch(Exception ex){MessageBox.Show("内存清理工具未能打开："+ex.Message);}}
}
}

