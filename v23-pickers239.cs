using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Windows.Forms;
using System.Runtime.InteropServices;
partial class PageProbe{
 [DllImport("user32.dll",EntryPoint="SendMessageW",CharSet=CharSet.Unicode)]static extern IntPtr SetPickerPath(IntPtr h,int msg,IntPtr w,string p);
 static void Choose239(Action click,string path,bool folder){
  var owner=form.Handle;bool sent=false;int ticks=0;using(var t=new Timer{Interval=180}){
   t.Tick+=(s,e)=>{var h=GetLastActivePopup(owner);int pid;GetWindowThreadProcessId(h,out pid);if(h==owner||pid!=System.Diagnostics.Process.GetCurrentProcess().Id)return;
    if(++ticks>35){PostMessage(h,16,IntPtr.Zero,IntPtr.Zero);return;}
    if(!sent){sent=true;if(folder)SetPickerPath(h,0x467,(IntPtr)1,path);else System.Threading.Tasks.Task.Run(()=>{try{
      var dlg=System.Windows.Automation.AutomationElement.FromHandle(h);
      var edits=dlg.FindAll(System.Windows.Automation.TreeScope.Descendants,new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.ControlTypeProperty,System.Windows.Automation.ControlType.Edit)).Cast<System.Windows.Automation.AutomationElement>();
      var edit=edits.First(x=>x.Current.Name.Contains("文件名")||x.Current.AutomationId=="1148");
      ((System.Windows.Automation.ValuePattern)edit.GetCurrentPattern(System.Windows.Automation.ValuePattern.Pattern)).SetValue(path);
      var b=dlg.FindFirst(System.Windows.Automation.TreeScope.Descendants,new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.AutomationIdProperty,"1"));((System.Windows.Automation.InvokePattern)b.GetCurrentPattern(System.Windows.Automation.InvokePattern.Pattern)).Invoke();
     }catch(Exception ex){Console.WriteLine(ex.Message);}});}
    else if(folder)PostMessage(h,273,(IntPtr)1,IntPtr.Zero);};
   t.Start();click();t.Stop();Check(sent,"native chooser accepted request "+Path.GetFileName(path));}
 }
 static void Pickers239(){
  string dir=Directory.CreateDirectory(Path.Combine(root,"XY239-choices")).FullName;
  foreach(int page in new[]{3,4}){Go(page);Choose239(()=>Btn("选择其他位置").PerformClick(),dir,true);var target=page==3?(string)F(form,"moveDestination"):All(form).OfType<Label>().Where(l=>l.Visible&&l.Text.Contains(dir)).Select(l=>dir).FirstOrDefault();Check(target==dir,"native chosen directory forwarded "+page);}
  Go(6);Choose239(()=>Btn("选择扫描范围").PerformClick(),dir,true);Check((string)F(Page(6),"Scope")==dir&&File.ReadAllText(Path.Combine(root,".小杨测试记录","重复扫描范围.txt"))==dir,"custom duplicate path persisted");
  string source=Path.Combine(dir,"XY239-recover.txt"),dest=Path.Combine(dir,"recovered","XY239-recover.txt");File.WriteAllText(source,"recover sample");Directory.CreateDirectory(Path.GetDirectoryName(dest));var fi=new FileInfo(source);
  string journalDir=Directory.CreateDirectory(Path.Combine(root,".小杨测试记录","任务")).FullName,journal=Path.Combine(journalDir,"XY239-recovery.task");
  Func<string,string> enc=s=>Convert.ToBase64String(Encoding.UTF8.GetBytes(s));File.WriteAllText(journal,enc(source)+"\t"+enc(dest)+"\t"+fi.Length+"\t"+fi.LastWriteTimeUtc.Ticks+Environment.NewLine);
  Go(3);Btn("搬家记录").PerformClick();Idle();Choose239(()=>Btn("恢复中断任务").PerformClick(),journal,false);var grid=GridFor(3);Check(((System.Collections.IList)F(Page(3),"Rows")).Count==1,"only journal item loaded");GridClick(3,grid.Rows[0],4);GridClick(3,FindRow(3,"XY239-recover"),0);Btn("立即搬家").PerformClick();Check(ReviewText().Contains(dest),"recovery previews journal target");ApproveTest();Btn("确认执行").PerformClick();Idle();Check(!File.Exists(source)&&File.ReadAllText(dest)=="recover sample","journal resume verifies and moves owned file");Btn("搬家记录").PerformClick();Idle();Check(!All(form).OfType<Button>().Any(b=>b.Visible&&b.Text=="恢复中断任务"),"finished journal no longer offered");
 }
}
