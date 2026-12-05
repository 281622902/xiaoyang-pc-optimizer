using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Diagnostics;
using System.Windows.Forms;
partial class PageProbe {
 static void UserUninstall(){
  var token=Environment.GetEnvironmentVariable("XY_QA_ID");
  string name="小杨卸载测试 "+token.Substring(0,8), folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","XY-Uninstall-QA-"+token);
  string title="专用用户级卸载验证 "+token;StartPage(8,null);
  Action preview=()=>{((TextBox)F(Page(8),"Search")).Text=name;GridClick(8,FindRow(8,name),4);Check(ReviewText().Contains(Path.Combine(folder,"Uninstall.exe")),"preview contains only owned executable");};
  Action start=()=>{preview();ApproveTest();Btn("确认执行").PerformClick();};
  Func<IntPtr> window=()=>{IntPtr w=IntPtr.Zero;var sw=Stopwatch.StartNew();while(w==IntPtr.Zero&&sw.ElapsedMilliseconds<10000){Pump(30);w=FindWindow(null,title);}while(w!=IntPtr.Zero&&!UiProbe.Labels(w).Contains("卸载样本")&&sw.ElapsedMilliseconds<10000)Pump(40);Check(w!=IntPtr.Zero,"owned vendor window opened");return w;};
  Func<string> detail=()=>((Control)F(Page(8),"Detail")).Text;
  preview();Btn("返回结果").PerformClick();Check(File.Exists(Path.Combine(folder,"Sample.exe")),"back from preview keeps payload");
  foreach(var branch in new[]{new[]{"取消","用户取消"},new[]{"模拟失败","返回码 23"},new[]{"保持登记并退出","尚未证实"}}){start();UiProbe.Click(window(),branch[0]);Idle();Check(detail().Contains(branch[1])&&File.Exists(Path.Combine(folder,"Sample.exe")),detail());}
  start();var external=window();((Button)F(form,"cancel")).PerformClick();Idle();Check(detail().Contains("停止等待")&&FindWindow(null,title)==external,detail());start();Idle();Check(detail().Contains("已有卸载程序"),detail());UiProbe.Click(external,"取消");Pump(350);
  start();UiProbe.Click(window(),"卸载样本");Idle();Check(!Directory.Exists(folder)&&detail().Contains("卸载完成"),detail());Check(!((IList)F(Page(8),"Rows")).Cast<object>().Any(r=>(string)F(r,"Name")==name),"refreshed list excludes removed app");Save("卸载-完成回读");
 }
}
