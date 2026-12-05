using System;
using System.Linq;
using System.Collections;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
partial class PageProbe {
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern void mouse_event(uint flags,uint dx,uint dy,uint data,UIntPtr extra);
 static void Menus238(){
  var home=(IDictionary)F(form,"cards");var notes=(IDictionary)F(form,"notes");
  foreach(DictionaryEntry card in home){
   int id=(int)card.Key;var checkbox=(CheckBox)card.Value;bool checkedBefore=checkbox.Checked;
   Click((Control)notes[id]);Check((int)F(form,"active")==(id>20?2:id)&&checkedBefore==checkbox.Checked,"card body routes directly "+id);Go(0);
  }
  foreach(int i in new[]{1,2,3,5,6,7})Set(Page(i),"Scope",System.IO.Path.GetFullPath("v2"));
  ((Button)F(form,"homeScanButton")).PerformClick();var timeout=Stopwatch.StartNew();while(F(form,"job")!=null&&timeout.Elapsed.TotalSeconds<180)Pump(40);Check(F(form,"job")==null,"selected modules finished");
  var nav=(Button[])F(form,"nav");
  for(int i=0;i<nav.Length;i++){
   var clock=Stopwatch.StartNew();nav[i].PerformClick();Application.DoEvents();Check((int)F(form,"active")==i,"populated navigation "+i);Console.WriteLine("PAGE "+i+" ms="+clock.ElapsedMilliseconds);
   var panel=(Panel)F(Page(i),"Panel");var grid=All(panel).OfType<DataGridView>().FirstOrDefault(c=>c.Visible);
   if(grid==null){Console.WriteLine("native content "+String.Join(",",All(panel).Where(c=>c.Visible&&(c is TreeView||c is ListView||c is ListBox||c is ScrollableControl&&((ScrollableControl)c).VerticalScroll.Visible)).Select(c=>c.GetType().Name).Distinct()));continue;}
   var scroll=grid.Controls.OfType<VScrollBar>().FirstOrDefault(c=>c.Visible);if(scroll==null){Console.WriteLine("fits viewport rows="+grid.Rows.Count);continue;}
   grid.Focus();grid.FirstDisplayedScrollingRowIndex=0;Pump(20);SendMessage(grid.Handle,0x20a,(IntPtr)(-120*65536),IntPtr.Zero);Application.DoEvents();Check(grid.FirstDisplayedScrollingRowIndex>0,"wheel "+i);grid.FirstDisplayedScrollingRowIndex=0;Pump(30);
   var origin=scroll.PointToScreen(Point.Empty);int x=scroll.Width/2,y=SystemInformation.VerticalScrollBarArrowHeight+3,end=scroll.Height*2/3;
   var old=Cursor.Position;Cursor.Position=new Point(origin.X+x,origin.Y+y);var driver=new System.Threading.Thread(()=>{try{mouse_event(2,0,0,0,UIntPtr.Zero);System.Threading.Thread.Sleep(40);for(int p=y+2;p<=end;p+=6){Cursor.Position=new Point(origin.X+x,origin.Y+p);System.Threading.Thread.Sleep(6);}}finally{mouse_event(4,0,0,0,UIntPtr.Zero);}});driver.Start();while(driver.IsAlive)Pump(10);Pump(40);Cursor.Position=old;Check(grid.FirstDisplayedScrollingRowIndex>0,"thumb "+i);
  }
  Go(10);var tabs=((IList)F(form,"startupTabs")).Cast<Button>().ToList();tabs[3].PerformClick();var service=GridFor(10).Rows[0];
  var prior=Process.GetProcessesByName("mmc").Select(p=>p.Id).ToArray();GridClick(10,service,4);
  Process[] created=null;var wait=Stopwatch.StartNew();do{Pump(100);created=Process.GetProcessesByName("mmc").Where(p=>!prior.Contains(p.Id)&&p.MainWindowHandle!=IntPtr.Zero).ToArray();}while(created.Length==0&&wait.Elapsed.TotalSeconds<8);
  Check(created.Length==1,"single row click opens one MMC window");Console.WriteLine("console title "+created[0].MainWindowTitle);if(created[0].MainWindowTitle.Contains("服务"))created[0].CloseMainWindow();
 }
 static void Startbar(){
  bool newer=distribution.EndsWith(".8");StartPage(10,null);
  var page=Page(10);var g=GridFor(10);var snapshot=F(page,"Rows");var search=(TextBox)F(page,"Search");
  if(newer){
   var tabs=((IList)F(form,"startupTabs")).Cast<Button>().ToList();
   int sum=0;foreach(var b in tabs.Where(b=>b.Visible)){
    b.PerformClick();Application.DoEvents();var tags=g.Rows.Cast<DataGridViewRow>().Select(r=>r.Tag).ToList();var n=int.Parse(b.Text.Split('(')[1].TrimEnd(')'));
    Check(tags.Count==Math.Min(180,n)&&b.ForeColor==Color.White,"active tab "+b.Text);
    if(b!=tabs[0]){sum+=n;var method=form.GetType().GetMethod("StartupType",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);Check(tags.All(f=>(int)method.Invoke(null,new[]{f})==tabs.IndexOf(b)),"only matching rows");}
    if(b==tabs[3]){form.ClientSize=new Size(1060,670);Pump(90);Save("启动项-常规");form.Size=new Size(860,600);Pump(90);Save("启动项-窄窗");Console.WriteLine("narrow window "+form.Size+" grid "+g.ClientSize+" columns "+g.Columns.Cast<DataGridViewColumn>().Where(c=>c.Visible).Sum(c=>c.Width));}
   }
   Check(sum==((IList)snapshot).Count&&Object.ReferenceEquals(snapshot,F(page,"Rows")),"categories partition same inventory");tabs[1].PerformClick();search.Text="不存在-XY-238";Check(g.Rows.Count==0,"empty search inside active tab");search.Clear();tabs[0].PerformClick();
   var iconMethod=form.GetType().GetMethod("WorkIcon",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
   var file=Activator.CreateInstance(((IList)snapshot)[0].GetType());Set(file,"Name","XY missing icon");Set(file,"Category","计划任务");Set(file,"Path","");var fallback=(Bitmap)iconMethod.Invoke(form,new[]{(object)10,file,null});Set(file,"IconPath",System.IO.Path.Combine(Environment.SystemDirectory,"notepad.exe"));var actual=(Bitmap)iconMethod.Invoke(form,new[]{(object)10,file,null});Check(actual.Size==fallback.Size&&!Enumerable.Range(0,actual.Width).All(px=>Enumerable.Range(0,actual.Height).All(py=>actual.GetPixel(px,py)==fallback.GetPixel(px,py))),"real executable icon and embedded fallback differ at identical canvas size");
  }else {var combo=All(form).OfType<ComboBox>().First(c=>c.Visible);Console.WriteLine("old dropdown "+String.Join("/",combo.Items.Cast<string>()));var row=g.Rows.Cast<DataGridViewRow>().First(r=>""+r.Cells[4].Value=="查看原因");GridClick(10,row,4);Check(((Label)F(page,"Detail")).Text==(string)F(row.Tag,"Detail"),"old 查看原因 only populates footer");}
  form.Size=new Size(1000,640);Pump(160);
  var nav=(Button[])F(form,"nav");var times=new System.Collections.Generic.List<long>();
  for(int pass=0;pass<2;pass++)for(int i=0;i<nav.Length;i++){var sw=Stopwatch.StartNew();nav[i].PerformClick();Application.DoEvents();Check((int)F(form,"active")==i,"navigation "+i);times.Add(sw.ElapsedMilliseconds);}
  Console.WriteLine("nav ms "+String.Join(",",times));Go(10);g.Focus();var timer=Stopwatch.StartNew();int first=g.FirstDisplayedScrollingRowIndex;
  for(int i=0;i<5;i++){SendMessage(g.Handle,0x20a,(IntPtr)(-120*65536),IntPtr.Zero);Application.DoEvents();}
  Console.WriteLine("5 wheel messages ms="+timer.ElapsedMilliseconds+" first="+first+" last="+g.FirstDisplayedScrollingRowIndex);Check(g.FirstDisplayedScrollingRowIndex>first,"wheel moves grid");var scroll=g.Controls.OfType<VScrollBar>().First(c=>c.Visible);
  g.FirstDisplayedScrollingRowIndex=0;Pump(80);int y=SystemInformation.VerticalScrollBarArrowHeight+4;
  int x=scroll.Width/2,end=scroll.Height*2/3;var oldCursor=Cursor.Position;
  var origin=scroll.PointToScreen(Point.Empty);Cursor.Position=new Point(origin.X+x,origin.Y+y);timer.Restart();
  var driver=new System.Threading.Thread(()=>{try{mouse_event(2,0,0,0,UIntPtr.Zero);System.Threading.Thread.Sleep(40);for(int pos=y+2;pos<=end;pos+=6){Cursor.Position=new Point(origin.X+x,origin.Y+pos);System.Threading.Thread.Sleep(6);}}finally{mouse_event(4,0,0,0,UIntPtr.Zero);}});driver.Start();while(driver.IsAlive)Pump(10);Pump(50);Cursor.Position=oldCursor;
  Console.WriteLine("drag ms="+timer.ElapsedMilliseconds+" first="+g.FirstDisplayedScrollingRowIndex);Check(g.FirstDisplayedScrollingRowIndex>0&&g.Rows[g.FirstDisplayedScrollingRowIndex].Cells[2].Value.ToString().StartsWith((string)F(g.Rows[g.FirstDisplayedScrollingRowIndex].Tag,"Name")),"scroll thumb moved to matching row");
  Go(1);Set(Page(1),"Scope",@"C:\");Btn("重新扫描").PerformClick();Pump(250);Check(F(form,"job")!=null,"real scan active");nav[10].PerformClick();Application.DoEvents();Console.WriteLine("during scan navigation active="+F(form,"active"));if(newer)Check((int)F(form,"active")==10,"read-only navigation during scan");
  if(newer){g.Focus();var initialRow=g.FirstDisplayedScrollingRowIndex;SendMessage(g.Handle,0x20a,(IntPtr)(120*65536),IntPtr.Zero);Application.DoEvents();Check(g.FirstDisplayedScrollingRowIndex<initialRow,"scroll prior list during scan");}timer.Restart();((Button)F(form,"cancel")).PerformClick();Idle();Console.WriteLine("cancel ms="+timer.ElapsedMilliseconds);
 }
}
