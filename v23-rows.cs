using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Collections;
using System.Windows.Forms;
partial class PageProbe {
 static partial void Later(string stage){
  if(stage=="startup"||stage=="history"){FinalPage(stage);return;}
  int page=Int32.Parse(stage);Only(page);
  string helperName="小杨弹窗测试-"+Guid.NewGuid().ToString("N").Substring(0,6);System.Diagnostics.Process helper=null;try{
  if(page==9){var start=new System.Diagnostics.ProcessStartInfo(typeof(PageProbe).Assembly.Location,"--view "+helperName){UseShellExecute=false,CreateNoWindow=true};helper=System.Diagnostics.Process.Start(start);var time=System.Diagnostics.Stopwatch.StartNew();while(!helper.HasExited&&FindWindow(null,helperName)==IntPtr.Zero&&time.ElapsedMilliseconds<6000)Pump(40);Check(FindWindow(null,helperName)!=IntPtr.Zero,"dedicated popup visible");form.Activate();form.BringToFront();Pump(100);}
  string sample=Path.Combine(root,"page"+page);Directory.CreateDirectory(sample);
  if(page==3){using(var f=File.Create(Path.Combine(sample,"测试大文件.zip")))f.SetLength(100L*1024*1024);}
  if(page==5)File.WriteAllText(Path.Combine(sample,"测试压缩.txt"),new string('a',8192));
  if(page==6){File.WriteAllText(Path.Combine(sample,"保留.txt"),"test duplicate");File.WriteAllText(Path.Combine(sample,"副本.txt"),"test duplicate");}
  if(page==7)File.WriteAllText(Path.Combine(sample,"隔离访问记录.lnk"),"sample");
  if(new[]{3,5,6,7}.Contains(page))Set(Page(page),"Scope",sample);
  Btn("一键扫描").PerformClick();Idle();Go(page);var list=(ListView)F(Page(page),"List");if(page==9){((TextBox)F(Page(page),"Search")).Text=helperName;Pump(100);}
  Check(list.Items.Count>0,"objects discovered");var item=list.Items[0];Check(list.SmallImageList!=null&&list.SmallImageList.Images.IndexOfKey(item.ImageKey)>=0,"visible object icon");
  Hover((Control)F(form,"status"));var point=list.PointToScreen(new Point(item.Bounds.X+50,item.Bounds.Y+5));Cursor.Position=point;Pump(120);
  Console.WriteLine("hover bounds="+item.Bounds+" client="+list.ClientRectangle+" cursor="+list.PointToClient(Cursor.Position)+" hit="+(list.GetItemAt(list.PointToClient(Cursor.Position).X,list.PointToClient(Cursor.Position).Y)==item));if(page==3)Save("05-悬停核对");Check(item.BackColor!=Color.Empty&&item.BackColor!=list.BackColor,"hover highlights row");if(list.CheckBoxes)item.Checked=true;item.Selected=true;Pump(50);
  if(page==3)Check(item.SubItems[2].ForeColor.R>item.SubItems[2].ForeColor.G&&Btn("预览迁移").Enabled,"red logical size and selection enables preview");
  Hover((Control)F(form,"status"));Check(item.BackColor==list.BackColor||item.BackColor==Color.Empty,"leaving clears hover");if(list.CheckBoxes)Check(item.Checked,"check survives mouse leave");
  using(var image=Frame()){using(var g=Graphics.FromImage(image)){var pos=list.PointToScreen(Point.Empty);int x=pos.X-form.Left+list.Columns[0].Width+list.Columns[1].Width+list.Columns[2].Width;int y=pos.Y-form.Top+25;
   if(page!=3&&page!=5&&page!=6&&page!=7)g.FillRectangle(Brushes.White,x,y,Math.Max(1,form.Width-x-15),Math.Max(1,list.Height-25));
   if(page==4||page==8||page==9){var detail=(Control)F(Page(page),"Detail");var d=detail.PointToScreen(Point.Empty);g.FillRectangle(Brushes.White,d.X-form.Left,d.Y-form.Top,detail.Width,detail.Height);}
  }image.Save(Path.Combine(shots,(page+2).ToString("00")+"-页面.png"));}
  if(page==3){Call(form,"SetMoveDestination",Path.Combine(root,"目标"));Btn("预览迁移").PerformClick();Pump(60);var preview=All(form).OfType<TextBox>().Single(t=>t.Visible&&t.Multiline&&t.ReadOnly);Check(preview.Text.Contains("迁移到：")&&preview.Text.Contains("源")||preview.Text.Contains("文件位置：")&&preview.Text.Contains("目标"),"preview names source and destination");Save("05-迁移预览");Btn("返回结果").PerformClick();}
  if(page==5){Btn("展开待压缩文件").PerformClick();Idle();Check(list.Items.Count==1&&list.Items[0].Text=="测试压缩.txt","directory expands to fixture");}
  if(page==6||page==7){Btn("预览勾选项").PerformClick();Pump(60);Check(Btn("返回结果").Visible,"preview opened");Btn("返回结果").PerformClick();}
  if(page==8){((TextBox)F(Page(page),"Search")).Text="无此测试应用XYZ";Pump(35);Check(list.Items.Count==0&&!Btn("预览卸载").Enabled,"empty search disables uninstall");}
  if(page==9){Check(Btn("拦截勾选窗口").Enabled,"manual candidate enabled only with selection");}
 }finally{if(helper!=null){if(!helper.HasExited){helper.CloseMainWindow();if(!helper.WaitForExit(2500))helper.Kill();}helper.Dispose();}}
 }
 static partial void FinalPage(string stage);
}