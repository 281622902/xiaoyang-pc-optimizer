using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Drawing;
using System.Windows.Forms;
partial class PageProbe{
 static void Clean239(){
  string folder=Environment.GetEnvironmentVariable("XY239_FIXTURE");if(!Directory.Exists(folder)||!Path.GetFileName(folder).StartsWith("XY239-"))throw new Exception("missing dedicated fixture");
  form.ClientSize=new Size(1060,670);Set(F(form,"locations"),"Temp",folder);Set(Page(1),"Scope",folder);Go(1);
  Btn("重新扫描").PerformClick();Idle();Check(((IList)F(Page(1),"Rows")).Count==0&&!Btn("预览勾选项").Enabled,"empty result blocks preview");
  for(int i=0;i<205;i++){string f=Path.Combine(folder,"XY239-"+i.ToString("000")+".tmp");using(var writer=new FileStream(f,FileMode.CreateNew))writer.WriteByte((byte)i);File.SetLastWriteTimeUtc(f,DateTime.UtcNow.AddDays(-12));}
  Btn("重新扫描").PerformClick();Idle();var rows=((IList)F(Page(1),"Rows")).Cast<object>().ToArray();Check(rows.Length==205,"205 one-byte candidates");var host=(FlowLayoutPanel)F(form,"tileOverview");
  var first=host.Controls.OfType<FlowLayoutPanel>().First();Check(first.Controls.Count>=6&&first.Controls.Cast<Control>().Take(6).All(c=>c.Top==first.Controls[0].Top),"six source icons on same row");
  Save("C盘-六列总览");var all=host.Controls.OfType<CheckBox>().First();all.AccessibilityObject.DoDefaultAction();Pump(150);Check(!Btn("预览勾选项").Enabled,"zero checked after group clear");
  var tile=All(host).OfType<CheckBox>().First(c=>c.Enabled&&c.Text==""&&c.Visible&&c.AccessibleName.Contains("Temp"));var panel=tile.Parent;Click(panel);
  var list=(ListView)F(Page(1),"List");Check(list.Items.Count==205,"single scroll list spans former 180 cutoff");var a=list.Items[0];var b=list.Items[204];a.Checked=true;b.EnsureVisible();b.Checked=true;Pump(140);var names=new[]{a.Text,b.Text};Btn("预览勾选项").PerformClick();Check(names.All(n=>ReviewText().Contains(n))&&ReviewText().Split(new[]{"文件位置："},StringSplitOptions.None).Length==3,"preview contains exactly both selected files");Btn("返回结果").PerformClick();Check(rows.Count(f=>(bool)F(f,"Marked"))==2,"return preserves picks");Btn("分类总览").PerformClick();Btn("更多").PerformClick();SendKeys.SendWait("{ESC}");Pump(80);
  Btn("预览勾选项").PerformClick();CancelDialog("确认执行");Check(names.All(n=>File.Exists(Path.Combine(folder,n))),"cancel preserves both files");
  Btn("返回结果").PerformClick();Btn("预览勾选项").PerformClick();ApproveTest();Btn("确认执行").PerformClick();Idle();Check(!names.Any(n=>File.Exists(Path.Combine(folder,n)))&&Directory.GetFiles(folder).Length==203,"only selected two went to Recycle Bin");Console.WriteLine("recycled="+String.Join(",",names));
 }
 static void Hud239(){
  var monitor=F(form,"monitor");var w=(Form)F(monitor,"widget");var timer=(Timer)F(monitor,"timer");var tray=(NotifyIcon)F(monitor,"tray");
  Btn("资源监控").PerformClick();Pump(7000);var labels=(Label[])F(monitor,"values");Console.WriteLine("values "+String.Join(" | ",labels.Select(l=>l.Text)));
  Check(labels.All(l=>l.PointToScreen(Point.Empty).Y==labels[0].PointToScreen(Point.Empty).Y)&&labels.All(l=>TextRenderer.MeasureText(l.Text,l.Font).Width<=l.Width),"one row with all readings fitting");using(var bmp=new Bitmap(w.Width,w.Height)){w.DrawToBitmap(bmp,w.ClientRectangle);bmp.Save(Path.Combine(shots,"单行资源浮窗.png"));}
  tray.ContextMenuStrip.Items[1].PerformClick();Check(!w.Visible&&!timer.Enabled,"hide stops sampling");tray.ContextMenuStrip.Items[1].PerformClick();Check(w.Visible&&timer.Enabled,"show restarts sampling");tray.ContextMenuStrip.Items[2].PerformClick();Check(!tray.Visible&&!timer.Enabled,"stop removes tray");
 }
}
