using System;
using System.Linq;
using System.IO;
using System.Collections;
using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;
using System.Windows.Forms;
partial class PageProbe{
 [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr CreateDesktop(string name,IntPtr device,IntPtr mode,int flags,uint access,IntPtr security);
 [DllImport("user32.dll",SetLastError=true)]static extern bool SetThreadDesktop(IntPtr desktop);
 static void UsePrivateDesktop(){if(Environment.GetEnvironmentVariable("XY_PRIVATE_DESK")=="launched"){var writer=new StreamWriter(Environment.GetEnvironmentVariable("XY_DUPE_LOG"));writer.AutoFlush=true;Console.SetOut(writer);return;}var desk=CreateDesktop("XY-Duplicate-"+Guid.NewGuid().ToString("N"),IntPtr.Zero,IntPtr.Zero,0,0x1ff,IntPtr.Zero);if(desk==IntPtr.Zero||!SetThreadDesktop(desk))throw new Exception("private desktop unavailable "+Marshal.GetLastWin32Error());}
 static void DuplicateLoad(){
  var folder=Environment.GetEnvironmentVariable("XY_DUPE_FILES");int groupCount=int.Parse(Environment.GetEnvironmentVariable("XY_GROUPS")??"2300");bool updated=distribution.EndsWith(".10");Only(6);Set(Page(6),"Scope",folder);
  var proc=Process.GetCurrentProcess();var watch=Stopwatch.StartNew();Btn("一键扫描").PerformClick();Idle();Console.WriteLine("scan_ms="+watch.ElapsedMilliseconds);
  var page=Page(6);var data=(IList)F(page,"Rows");Check(data.Count==groupCount+160,"complete copy count "+data.Count);Check((int)F(form,"active")==0,"home scan returned home");
  proc.Refresh();long before=proc.WorkingSet64;watch.Restart();((Button[])F(form,"nav"))[6].PerformClick();form.Update();Application.DoEvents();watch.Stop();proc.Refresh();
  var grid=GridFor(6);Console.WriteLine("entry_ms="+watch.ElapsedMilliseconds+" before_ws="+before+" after_ws="+proc.WorkingSet64+" visible_model_rows="+grid.Rows.Count+" cache_entries="+((IDictionary)F(form,"workIcons")).Count);
  Check(Object.ReferenceEquals(data,F(page,"Rows"))&&F(form,"job")==null,"navigation reused scan");
  if(updated){Check(grid.Rows.Count==64,"bounded group binding");var seen=new System.Collections.Generic.HashSet<string>();
   while(true){foreach(DataGridViewRow row in grid.Rows)seen.Add((string)F(row.Tag,"Name"));var next=(Button)F(page,"Next");if(!next.Enabled)break;next.PerformClick();}Check(seen.Count==groupCount,"every group reachable");
   var search=(TextBox)F(page,"Search");search.Text="biggroup";Check(grid.Rows.Count==1,"one large group");GridClick(6,grid.Rows[0],4);Check(grid.Rows.Count==66,"bounded expanded members");GridClick(6,grid.Rows[1],0);for(int i=0;i<2;i++)GridClick(6,grid.Rows.Cast<DataGridViewRow>().Single(r=>""+r.Cells[4].Value=="下一批副本"),4);Check(grid.Rows.Count<=67,"last member batch bounded");while(grid.Rows.Cast<DataGridViewRow>().Any(r=>""+r.Cells[4].Value=="上一批副本"))GridClick(6,grid.Rows.Cast<DataGridViewRow>().Single(r=>""+r.Cells[4].Value=="上一批副本"),4);Check((bool)F(grid.Rows[1].Tag,"Marked"),"selection retained across member pages");
   Go(0);Btn("重新扫描").PerformClick();Pump(100);Check(F(form,"job")!=null,"rescan active");watch.Restart();((Button)F(form,"cancel")).PerformClick();Idle();Console.WriteLine("cancel_idle_ms="+watch.ElapsedMilliseconds);Go(0);Btn("重新扫描").PerformClick();Pump(100);watch.Restart();form.Close();while(!form.IsDisposed&&watch.ElapsedMilliseconds<5000)Pump(5);Check(form.IsDisposed,"close during scan");Console.WriteLine("close_ms="+watch.ElapsedMilliseconds);
  }
 }
}
