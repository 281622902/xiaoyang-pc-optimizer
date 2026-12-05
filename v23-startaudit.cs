using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;
partial class PageProbe {
 static void StartupAudit(){
  StartPage(10,null);
  var rows=((IList)F(Page(10),"Rows")).Cast<object>().ToList();
  foreach(var group in rows.GroupBy(o=>(string)F(o,"Category"))){
   Console.WriteLine("分类 "+group.Key+" "+group.Count()+"　"+String.Join("；",group.GroupBy(o=>((string)F(o,"StartupState")).Split('·')[0].Trim()).Select(g=>g.Key+"="+g.Count())));
  }
  foreach(var o in rows.Where(r=>new[]{"Gemini","KeePassXC","Mem Reduct","Ollama","Snipaste","Fences","SecurityHealth","memreductTask","GCC"}.Contains((string)F(r,"Name"))||new[]{"AppIDSvc","AppVClient","Bonjour Service","ClickToRunSvc"}.Contains((string)F(r,"Path")))){
   Console.WriteLine(F(o,"Category")+" | "+F(o,"Name")+" | "+F(o,"StartupState")+" | "+(o.GetType().GetField("RuntimeState")==null?"":F(o,"RuntimeState")));
  }
  Save("启动-全部");var search=(TextBox)F(Page(10),"Search");search.Text="Gemini";Pump(50);Save("启动-Gemini");
 }
 static void TestLoginRecord(){
  const string run=@"Software\Microsoft\Windows\CurrentVersion\Run",approval=@"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
  string name="小杨登录验收-"+Guid.NewGuid().ToString("N").Substring(0,10);
  // A zero-side-effect command; the fixture is never launched.
  string cmd="\""+Path.Combine(Environment.SystemDirectory,"where.exe")+"\" /?";
  using(var key=Registry.CurrentUser.OpenSubKey(run,true))using(var shell=Registry.CurrentUser.OpenSubKey(approval,true)){
   if(key==null||shell==null||key.GetValue(name)!=null||shell.GetValue(name)!=null)throw new IOException("fixture keys unavailable");
   try{
    var bytes=new byte[12];bytes[0]=2;if(distribution!="release-v2.3.8")shell.SetValue(name,bytes,RegistryValueKind.Binary);key.SetValue(name,cmd,RegistryValueKind.String);
    StartPage(10,null);var search=(TextBox)F(Page(10),"Search");search.Text=name;Pump(60);
    foreach(bool enable in new[]{false,true}){
     var row=GridFor(10).Rows[0];Check(Convert.ToString(row.Cells[4].Value)==(enable?"启用":"禁用"),"explicit reversible login action");
     ApproveTest();GridClick(10,row,4);Idle();
     var actual=(byte[])shell.GetValue(name);Check(BitConverter.ToUInt32(actual,0)==(enable?2u:3u)&&cmd.Equals(key.GetValue(name)),"Windows approval reread without changing command");
     Btn("重新扫描").PerformClick();Idle();Check(Convert.ToString(GridFor(10).Rows[0].Cells[3].Value).StartsWith(enable?"已启用":"已禁用"),"fresh enumeration persists login state");Save(enable?"登录样本-恢复":"登录样本-禁用");
    }
    var odd=new byte[12];odd[0]=99;shell.SetValue(name,odd);Btn("重新扫描").PerformClick();Idle();Check(Convert.ToString(GridFor(10).Rows[0].Cells[3].Value).Contains("格式未知")&&Convert.ToString(GridFor(10).Rows[0].Cells[4].Value)==((distribution=="release-v2.3.8"||distribution=="release-v2.3.9")?"启动设置 ↗":"查看原因"),"unknown approval is read-only");
   }finally{key.DeleteValue(name,false);shell.DeleteValue(name,false);}
   Check(key.GetValue(name)==null&&shell.GetValue(name)==null,"only dedicated login fixture removed");
  }
 }
}
