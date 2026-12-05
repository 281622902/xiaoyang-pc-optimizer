using System;
using System.Linq;
using System.Collections;
using System.IO;
using System.Windows.Forms;
partial class PageProbe {
 static void CancelMenu239(int page,string name){
  var owner=form.Handle;bool seen=false;using(var timer=new Timer{Interval=120}){
   timer.Tick+=(s,e)=>{var popup=GetLastActivePopup(owner);int pid;GetWindowThreadProcessId(popup,out pid);if(popup!=IntPtr.Zero&&popup!=owner&&pid==System.Diagnostics.Process.GetCurrentProcess().Id){seen=true;PostMessage(popup,16,IntPtr.Zero,IntPtr.Zero);}};
   timer.Start();AuditMenu(page,name);timer.Stop();Check(seen,"cancel menu dialog "+page+" "+name);}
 }
 static void Detail239(){
  var folder=Path.Combine(root,"XY239-page2");Directory.CreateDirectory(folder);
  for(int i=0;i<2002;i++){string f=Path.Combine(folder,i.ToString("0000")+".tmp");File.WriteAllText(f,"x");File.SetLastWriteTimeUtc(f,DateTime.UtcNow.AddDays(-12));}
  Set(F(form,"locations"),"Temp",folder);Set(Page(1),"Scope",folder);Go(1);Btn("重新扫描").PerformClick();Idle();
  var host=(FlowLayoutPanel)F(form,"tileOverview");var all=host.Controls.OfType<CheckBox>().First();all.AccessibilityObject.DoDefaultAction();Pump(150);var tile=All(host).OfType<CheckBox>().First(c=>c.Enabled&&c.Text==""&&c.Visible&&c.AccessibleName.Contains("Temp"));Click(tile.Parent);
  var list=(ListView)F(Page(1),"List");Check(list.Items.Count==2000,"first 2000 detail rows");list.Items[0].Checked=true;Btn("下一批明细").PerformClick();Check(list.Items.Count==2,"last two detail rows reachable");list.Items[1].Checked=true;Btn("上一批明细").PerformClick();Check(list.Items[0].Checked,"earlier mark retained");Pump(120);Btn("预览勾选项").PerformClick();Check(ReviewText().Split(new[]{"文件位置："},StringSplitOptions.None).Length==3,"two across batches in preview");Btn("返回结果").PerformClick();
  Go(3);foreach(var name in new[]{"选择扫描范围","个人文件归档","文件归属"})CancelMenu239(3,name);var before=(bool)F(form,"archiveByMonth");AuditMenu(3,"归档方式");Check((bool)F(form,"archiveByMonth")!=before,"archive grouping toggles");AuditMenu(3,"归档方式");
  Go(4);CancelMenu239(4,"添加便携副本");
  Go(5);CancelMenu239(5,"选择安装目录");CancelMenu239(5,"选择普通文件");
  Go(6);CancelDialog("选择扫描范围");CancelMenu239(6,"添加另一目录");CancelMenu239(6,"优先保留目录");
  string dup=Directory.CreateDirectory(Path.Combine(root,"XY239-same")).FullName;
  foreach(string name in new[]{"A.txt","B.txt","C.txt"})File.WriteAllText(Path.Combine(dup,name),"sample.txt");
  Set(Page(6),"Scope",dup);Link239();AuditMenu(6,"选择全部副本");Check(((IList)F(Page(6),"Rows")).Cast<object>().Count(x=>(bool)F(x,"Marked"))==2,"select all duplicates excludes keeper");
 }
}
