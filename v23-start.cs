using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Collections;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;
partial class PageProbe {
 [DllImport("user32",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cls,string caption);
 [DllImport("user32")]static extern uint GetWindowThreadProcessId(IntPtr hwnd,out int pid);
 [DllImport("user32")]static extern bool PostMessage(IntPtr hwnd,int msg,IntPtr w,IntPtr l);
 static void ApproveTest(){int id=System.Diagnostics.Process.GetCurrentProcess().Id;ThreadPool.QueueUserWorkItem(_=>{for(int i=0;i<300;i++){var w=FindWindow("#32770","小杨电脑优化");int owner;GetWindowThreadProcessId(w,out owner);if(w!=IntPtr.Zero&&owner==id){PostMessage(w,273,(IntPtr)1,IntPtr.Zero);return;}Thread.Sleep(12);}});}
 static partial void FinalPage(string stage){if(stage=="history"){History();return;}Startup();}
 static partial void History();
 static void Startup(){
  string token="小杨启动验收-"+Guid.NewGuid().ToString("N").Substring(0,10);var startup=Environment.GetFolderPath(Environment.SpecialFolder.Startup);
  var file=Path.Combine(startup,token+".lnk");var off=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"小杨电脑优化","暂停的启动快捷方式",token+".lnk");dynamic tasks=null,folder=null;
  bool createdTask=false;try{
   if(File.Exists(file)||File.Exists(off))throw new IOException("test name collision");
   dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));dynamic link=shell.CreateShortcut(file);link.TargetPath=Path.Combine(Environment.SystemDirectory,"where.exe");link.Description="仅用于可回滚的启动状态验收";link.Save();Marshal.ReleaseComObject(link);Marshal.ReleaseComObject(shell);
   try{tasks=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));tasks.Connect();folder=tasks.GetFolder(@"\");dynamic def=tasks.NewTask(0);
    def.RegistrationInfo.Description="一次性测试，无触发器，禁止手动启动";def.Settings.AllowDemandStart=false;def.Principal.UserId=WindowsIdentity.GetCurrent().User.Value;def.Principal.LogonType=3;
    dynamic act=def.Actions.Create(0);act.Path=Path.Combine(Environment.SystemDirectory,"where.exe");folder.RegisterTaskDefinition(token,def,2,null,null,3,null);createdTask=true;
   }catch(COMException ex){Console.WriteLine("TASK_FIXTURE_UNAVAILABLE 0x"+ex.ErrorCode.ToString("X8"));}
   Only(10);Btn("一键扫描").PerformClick();Idle();Go(10);var page=Page(10);var list=(ListView)F(page,"List");var search=(TextBox)F(page,"Search");
   var all=((IList)F(page,"Rows")).Cast<object>().ToList();Console.WriteLine("sources "+String.Join(", ",all.GroupBy(f=>F(f,"Category")).Select(g=>g.Key+"="+g.Count())));
   Check(all.All(f=>!String.IsNullOrWhiteSpace((string)F(f,"StartupState"))),"all rows have an explicit state");
   Check(all.Any(f=>(string)F(f,"Category")=="Windows 服务"&&((string)F(f,"StartupState")).Contains("开机")),"service auto-start configuration read");
   Check(all.Any(f=>(string)F(f,"Category")=="计划任务"&&((string)F(f,"StartupState")).Contains(" · ")),"scheduler enabled state and trigger read");
   search.Text=token;Pump(60);var original=File.ReadAllBytes(file);
   if(distribution!="release-v2.3"){foreach(bool enable in new[]{false,true}){var row=FindRow(10,"快捷方式");Check(Convert.ToString(row.Cells[3].Value).StartsWith(enable?"已禁用":"已启用"),"shortcut state read");ApproveTest();GridClick(10,row,4);Idle();Check(File.Exists(file)==enable&&File.Exists(off)!=enable,"row action and system location verified");Save(enable?"启动项-恢复":"启动项-禁用");}Check(original.SequenceEqual(File.ReadAllBytes(file)),"restored shortcut byte-identical");if(createdTask)foreach(bool enable in new[]{false,true}){var row=FindRow(10,"计划任务");ApproveTest();GridClick(10,row,4);Idle();Check((bool)folder.GetTask(token).Enabled==enable,"scheduler switch readback "+enable);}return;}
   foreach(bool enable in new[]{false,true}){
    var item=list.Items.Cast<ListViewItem>().Single(t=>t.SubItems[1].Text.Contains("快捷方式"));item.Selected=true;item.Focused=true;Pump(40);
    Check(item.SubItems[2].Text.StartsWith(enable?"已禁用":"已启用"),"observed shortcut state "+enable);
    var button=Btn(enable?"启用所选项":"禁用所选项");Check(button.Enabled,"one applicable command enabled");
    ApproveTest();button.PerformClick();Idle();Check(File.Exists(file)==enable&&File.Exists(off)!=enable,"system location verified "+enable);
    var current=list.Items.Cast<ListViewItem>().Single(t=>t.SubItems[1].Text.Contains("快捷方式"));Check(current.SubItems[2].Text.StartsWith(enable?"已启用":"已禁用"),"reread state "+enable);
    using(var pic=Frame())using(var crop=pic.Clone(new Rectangle(0,0,Math.Min(pic.Width,775),pic.Height),pic.PixelFormat))crop.Save(Path.Combine(shots,enable?"12-启动项已恢复.png":"12-启动项已禁用.png"));
   }
   Check(original.SequenceEqual(File.ReadAllBytes(file)),"restored shortcut byte-identical");
   if(createdTask){foreach(bool enable in new[]{false,true}){
    var item=list.Items.Cast<ListViewItem>().Single(t=>t.SubItems[1].Text=="计划任务");foreach(ListViewItem k in list.SelectedItems.Cast<ListViewItem>().ToList())k.Selected=false;
    item.Selected=true;Pump(50);var button=Btn(enable?"启用所选项":"禁用所选项");Check(button.Enabled,"task switch available");
    ApproveTest();button.PerformClick();Idle();Check((bool)folder.GetTask(token).Enabled==enable,"Task Scheduler confirmed "+enable);
   }}
  }finally{if(createdTask)folder.DeleteTask(token,0);if(File.Exists(file))File.Delete(file);if(File.Exists(off))File.Delete(off);}
  Check(!File.Exists(file)&&!File.Exists(off),"dedicated shortcut removed after rollback");
 }
}