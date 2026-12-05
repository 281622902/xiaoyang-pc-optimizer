using System;
using System.Linq;
using System.IO;
using System.Collections;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
partial class PageProbe{
 static void System239(){
  form.ClientSize=new Size(1060,670);Save("首页-窗口");var windowBtns=All(form).OfType<Button>().ToList();var max=windowBtns.Single(b=>b.AccessibleName=="最大化或还原");var old=form.Bounds;
  max.PerformClick();Pump(100);Check(form.WindowState==FormWindowState.Maximized,"maximize");max.PerformClick();Pump(100);Check(form.Bounds==old,"restore geometry");windowBtns.Single(b=>b.AccessibleName=="最小化").PerformClick();Pump(100);Check(form.WindowState==FormWindowState.Minimized,"minimize");form.WindowState=FormWindowState.Normal;
  var id=Environment.GetEnvironmentVariable("XY239_VENDOR");string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs",id);
  Go(8);Link239();var search=(TextBox)F(Page(8),"Search");search.Text=id;var grid=GridFor(8);Check(grid.Rows.Count==1&&""+grid.Rows[0].Cells[5].Value=="未知","owned registration with missing date");Save("卸载-样本");
  foreach(bool confirm in new[]{false,true}){GridClick(8,grid.Rows[0],4);var sw=Stopwatch.StartNew();IntPtr dlg;while((dlg=FindWindow("#32770",id))==IntPtr.Zero&&sw.Elapsed.TotalSeconds<10)Pump(50);Check(dlg!=IntPtr.Zero&&!All(form).Any(c=>c.Visible&&c.Name=="Review"),"direct vendor confirmation");PostMessage(dlg,273,(IntPtr)(confirm?1:2),IntPtr.Zero);Idle();Check(File.Exists(Path.Combine(dir,"sample.txt"))!=confirm,"vendor outcome "+confirm);}
  Go(9);Btn("重新扫描").PerformClick();Idle();Save("弹窗-来源");
  Go(10);Btn("重新扫描").PerformClick();Idle();var row=GridFor(10).Rows.Cast<DataGridViewRow>().First(r=>File.Exists(""+F(r.Tag,"IconPath")));var g=GridFor(10);g.CurrentCell=row.Cells[6];var rect=g.GetCellDisplayRectangle(6,row.Index,true);Cursor.Position=g.PointToScreen(new Point(rect.Left+rect.Width/2,rect.Top+rect.Height/2));Pump(100);Save("启动-定位悬停");Check(!String.IsNullOrEmpty(row.Cells[6].ToolTipText),"file location shown for focused row");
  Go(11);Btn("读取历史记录").PerformClick();Idle();Save("操作记录");windowBtns.Single(b=>b.AccessibleName=="关闭").PerformClick();Check(form.IsDisposed,"close exits without tray");
 }
}
