using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Windows.Forms;
using System.Drawing;
partial class PageProbe{
 static void Extra239(){
  string a=Environment.GetEnvironmentVariable("XY239_C"),b=Environment.GetEnvironmentVariable("XY239_D");
  Set(Page(1),"Scope",a);Set(Page(6),"Scope",a);Set(Page(6),"Extra",b);Only(1,6);Btn("一键扫描").PerformClick();Idle();Go(6);
  var rows=(IList)F(Page(6),"Rows");Check(rows.Count==1,"same content on C and D gives one duplicate");var plan=F(rows[0],"Plan");Check(Path.GetPathRoot((string)F(plan,"Source"))!=Path.GetPathRoot((string)F(plan,"Other")),"different actual volumes");Go(1);Check((string)F(F(form,"inventory"),"Scope")==a,"C inventory scoped to C test folder");Go(6);Check(ReferenceEquals(rows,F(Page(6),"Rows")),"same round on sidebar");
  Go(10);Btn("重新扫描").PerformClick();Idle();var page=Page(10);var list=(IList)F(page,"Rows");var entry=Activator.CreateInstance(list[0].GetType());Set(entry,"Name","XY239 定位样本");Set(entry,"Category","登录启动");Set(entry,"Path",Path.Combine(b,"XY239-d.txt"));Set(entry,"StartupState","已禁用 · 样本");Set(entry,"Detail","验收专用行");list.Add(entry);((TextBox)F(page,"Search")).Text="XY239 定位样本";var grid=GridFor(10);Check(grid.Rows.Count==1,"only artificial location row");var row=grid.Rows[0];var state=row.Cells[3].Value;GridClick(10,row,6);
  dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));bool ok=false;var timer=System.Diagnostics.Stopwatch.StartNew();
  do{Pump(150);foreach(dynamic win in shell.Windows()){try{if(!String.Equals((string)win.Document.Folder.Self.Path,b,StringComparison.OrdinalIgnoreCase))continue;dynamic selected=win.Document.SelectedItems();if((int)selected.Count==1&&String.Equals((string)selected.Item(0).Path,Path.Combine(b,"XY239-d.txt"),StringComparison.OrdinalIgnoreCase)){ok=true;win.Quit();break;}}catch(System.Runtime.InteropServices.COMException){}catch(Microsoft.CSharp.RuntimeBinder.RuntimeBinderException){}}}while(!ok&&timer.Elapsed.TotalSeconds<8);
  Check(ok&&Object.Equals(state,row.Cells[3].Value),"Explorer selected exact fixture; startup state unchanged");
 }
}
