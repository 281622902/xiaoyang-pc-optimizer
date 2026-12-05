using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Collections;
using System.Diagnostics;
using System.Windows.Forms;
using System.Drawing.Imaging;

partial class Acceptance {
 static ListView Rows(int page){return (ListView)F(Page(page),"List");}
 static ComboBox Combo(int page,string label){return All((Panel)F(Page(page),"Panel")).OfType<ComboBox>().Single(x=>x.AccessibleName==label);}
 static string Summary(int page){return ((Label)F(Page(page),"Summary")).Text;}
 static void Frame(string name,int width=760,int height=430){
  main.Refresh();Pump(100);using(var bmp=new Bitmap(main.Width,main.Height))using(var g=Graphics.FromImage(bmp)){
   var h=g.GetHdc();bool ok=PrintWindow(main.Handle,h,2);g.ReleaseHdc(h);if(!ok)throw new IOException("frame failed");
   using(var area=bmp.Clone(new Rectangle(203,33,width,height),bmp.PixelFormat))area.Save(Path.Combine(shots,"新版-"+name+".png"),ImageFormat.Png);
  }
 }
 static string PreviewText(){return All(main).OfType<TextBox>().First(t=>t.Visible&&t.ReadOnly&&t.Multiline).Text;}
 static void AuditPages(IDictionary cards){
  shots=Directory.CreateDirectory(Path.Combine(shots,"..","逐页实测")).FullName;
  Make(Path.Combine(root,"xwechat_files","测试账号"),"微信图片.png",47);
  var privacy=Make(root,"专用访问记录.lnk",37);var popupTitle="小杨验收专用窗口-"+Guid.NewGuid().ToString("N").Substring(0,6);
  using(var dummy=Process.Start(Application.ExecutablePath,"--popup "+popupTitle)){
   try{
    foreach(DictionaryEntry c in cards)((CheckBox)c.Value).Checked=true;
    Click("重新扫描");Idle();var inventory=F(main,"inventory");Frame("00",840,550);
    Check((int)F(main,"active")==0&&Txt(21).Contains("2 项")&&Txt(22).Contains("1 项"),"P00 home counts: WeChat 2, QQ 1");
    Click("立即处理");Check((int)F(main,"active")==1&&Object.ReferenceEquals(inventory,F(main,"inventory")),"P01 immediately opens same C scan");Frame("01",740,390);
    Click("下一项：微信 QQ 专清");Click("微信专清");var chat=Rows(2);var chatBar=(Control)F(Page(2),"Tools");Check(chat.PointToScreen(Point.Empty).Y-chatBar.PointToScreen(new Point(0,chatBar.Height)).Y<70,"P02 results sit directly below toolbar");Check(chat.Items.Count==2,"P02 WeChat shows its two files");
    Combo(2,"附件类型").SelectedItem="图片";Pump(50);Check(chat.Items.Count==1&&chat.Items[0].Text=="微信图片.png","P02 type filter available");
    chat.Items[0].Checked=true;Pump(40);Check(Summary(2).Contains("已选 1 项"),"P02 selected count live");Frame("02",735,305);
    Click("QQ 专清");Check(chat.Items.Count==1&&chat.Items[0].Text=="QQ样本.txt"&&!Button("预览勾选项").Enabled,"P03 QQ separate unchecked");
    chat.Items[0].Checked=true;Pump(40);Frame("03",735,305);Click("预览勾选项");
    Check(PreviewText().Contains("QQ样本.txt")&&!PreviewText().Contains("微信图片.png"),"P03 preview excludes marked WeChat");Go(0);Call(main,"OpenCard",21);Check(!All(main).OfType<TextBox>().Any(t=>t.Visible&&t.ReadOnly&&t.Multiline),"P02 switching product closes old preview");Click("QQ 专清");
    Combo(2,"修改时间").SelectedIndex=1;Pump(35);Check(chat.Items.Count==0&&!Button("预览勾选项").Enabled,"P03 empty recent range disables preview");
    Click("微信专清");Check(chat.Items.Count==1&&chat.Items[0].Checked&&Combo(2,"附件类型").Text=="图片","P02 return preserves type and mark");
    Go(0);Call(main,"OpenCard",22);Check(Combo(2,"修改时间").SelectedIndex==1&&chat.Items.Count==0,"P03 home opens correct tab and time filter");Combo(2,"修改时间").SelectedIndex=0;
    Click("重新扫描");Idle();Click("微信专清");Check(chat.Items.Count==1&&chat.Items[0].Checked,"P03 QQ-only rescan retained WeChat");
    Go(3);var files=Rows(3);Check(files.Items.Cast<ListViewItem>().Any(i=>i.Text=="大文件样本.bin"),"P04 100 MiB threshold includes fixture");Combo(3,"大文件搬家分类").SelectedItem="压缩包";Check(files.Items.Count==0&&!Button("预览迁移").Enabled,"P04 archive filter excludes bin");Combo(3,"大文件搬家分类").SelectedIndex=0;Frame("04",610,315);
    Go(4);Combo(4,"软件搬家分类").SelectedItem="Windows 应用包";Check(!Rows(4).CheckBoxes&&Rows(4).Items.Cast<ListViewItem>().All(i=>i.SubItems[1].Text=="Windows 应用包"),"P05 move shows applicable package category");Frame("05",615,242);
    bool inspected=false;using(var t=new Timer{Interval=100}){var limit=Stopwatch.StartNew();t.Tick+=(o,e)=>{var dialog=Application.OpenForms.Cast<Form>().FirstOrDefault(f=>f.Text=="Windows 应用移动");if(dialog==null)return;var fields=All(dialog).OfType<ComboBox>().ToList();var msg=All(dialog).OfType<TextBox>().First().Text;if(fields[1].Items.Count>0||limit.Elapsed.TotalSeconds>16){var action=All(dialog).OfType<Button>().Single();inspected=fields[1].Items.Count==1&&!action.Enabled;Console.WriteLine("P05 volumes="+fields[1].Items.Count+" moveEnabled="+action.Enabled+" message="+msg);t.Stop();dialog.Close();}};t.Start();Click("Windows 包移动");}Check(inspected,"P05 one current volume disables move");
    Go(5);Rows(5).Items[0].Selected=true;Click("展开待压缩文件");Idle();Check(Rows(5).Items.Count==2,"P06 expand two compression candidates");Rows(5).Items[0].Checked=true;string compressPath=(string)F(Rows(5).Items[0].Tag,"Path");var hashBefore=File.ReadAllBytes(compressPath);Frame("06",630,310);Click("预览勾选项");Respond(1);Click("确认执行");Idle();Check((File.GetAttributes(compressPath)&FileAttributes.Compressed)!=0&&File.ReadAllBytes(compressPath).SequenceEqual(hashBefore),"P06 fixture NTFS compressed and bytes unchanged");
    Go(6);var dup=Rows(6);Check(dup.Items.Count>0&&Summary(6).Contains("保留组"),"P07 duplicate grouping lists retained originals");dup.Items[0].Checked=true;Frame("07",580,315);Click("预览勾选项");Check(PreviewText().Contains("保留项"),"P07 preview names retained file");Respond(2);Click("确认执行");Click("返回结果");
    Go(7);var recent=Rows(7).Items.Cast<ListViewItem>().Single(x=>x.Text=="专用访问记录.lnk");recent.Checked=true;Frame("08",615,300);Click("预览勾选项");Check(PreviewText().Contains("快捷方式"),"P08 preview describes shortcut effect");Respond(2);Click("确认执行");Check(File.Exists(privacy),"P08 cancelling preserves isolated shortcut");Click("返回结果");
    Go(8);var search=(TextBox)F(Page(8),"Search");search.Text="绝无此程序-XY-audit";Check(Rows(8).Items.Count==0&&!Button("预览卸载").Enabled,"P09 uninstall search no results");search.Clear();var msi=Rows(8).Items.Cast<ListViewItem>().FirstOrDefault(x=>F(F(x.Tag,"Value"),"ProductCode")!=null);
    Check(msi!=null,"P09 registered MSI found");msi.Selected=true;Frame("09",630,220);Click("预览卸载");Check(PreviewText().Contains("Windows Installer"),"P09 MSI uninstall reached preview");Click("返回结果");
    Go(9);var psearch=(TextBox)F(Page(9),"Search");psearch.Text=popupTitle;var w=Rows(9).Items.Cast<ListViewItem>().Single();w.Checked=true;Frame("10",610,265);Respond(1);Click("拦截勾选窗口");Idle();Pump(3400);var handle=FindWindow(null,popupTitle);Check(handle!=IntPtr.Zero&&!IsWindowVisible(handle),"P10 rule hides only named test helper");Click("停止并恢复");Idle();Check(IsWindowVisible(handle),"P10 stop restores helper");
    Go(10);Combo(10,"启动项管理分类").SelectedItem="Windows 服务";Check(!All(main).OfType<Button>().Any(b=>b.Visible&&b.Enabled&&(b.Text=="暂停 / 恢复快捷方式"||b.Text=="启用所选项"||b.Text=="禁用所选项"))&&!Rows(10).CheckBoxes&&Rows(10).Items.Count>0&&Rows(10).Items.Cast<ListViewItem>().All(x=>x.SubItems[1].Text=="Windows 服务"),"P11 services have status, row selection, no false toggles");Frame("11",635,262);
    Go(11);Click("读取历史记录");Idle();int n=((ListBox)F(main,"history")).Items.Count;Check(n>0&&Txt(11).Contains(n+" 条"),"P12 refreshed history matches home count");Frame("12",450,63);
    Go(1);Button("重新扫描").PerformClick();Check(((Panel)F(main,"scanPanel")).Visible&&((System.Windows.Forms.Timer)F(F(main,"ring"),"animation")).Enabled,"P01 explicit page rescan shows active animation");Button("取消扫描").PerformClick();Idle();Check(!((Panel)F(main,"scanPanel")).Visible&&!((System.Windows.Forms.Timer)F(F(main,"ring"),"animation")).Enabled&&(int)F(main,"active")==1,"P01 cancel stops page timer and returns to C");
   }finally{if(!dummy.HasExited){dummy.CloseMainWindow();if(!dummy.WaitForExit(2500))dummy.Kill();}}
  }
 }
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr window);
}