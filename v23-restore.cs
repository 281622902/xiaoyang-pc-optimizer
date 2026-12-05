using System;
using System.Windows.Forms;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Drawing;
using System.Collections;
using System.Runtime.InteropServices;
partial class PageProbe {
 [DllImport("user32")] static extern bool IsIconic(IntPtr h);
 [DllImport("user32")] static extern bool IsZoomed(IntPtr h);
 static string[] Catalog(){return (string[])Assembly.LoadFrom(Path.GetFullPath(Path.Combine(distribution,"小杨电脑优化.exe"))).GetType("DiskKeeper.PopupRules").GetField("Titles",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);}
 static void CatalogWindows(){var windows=Catalog().Concat(new[]{"小杨隔离普通窗口"}).Select(t=>new Form{Text=t,Size=new Size(170,80),ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,Location=new Point(50,50)}).ToArray();foreach(var w in windows)w.Show();windows[0].WindowState=FormWindowState.Maximized;windows[1].WindowState=FormWindowState.Minimized;Application.Run(windows.Last());}
 static void CatalogRestore(){var titles=Catalog();var all=titles.Concat(new[]{"小杨隔离普通窗口"}).ToArray();var exe=typeof(PageProbe).Assembly.Location;
  using(var p=Process.Start(new ProcessStartInfo(exe,"--popup-catalog"){UseShellExecute=false,CreateNoWindow=true})){try{
   Func<string,IntPtr> hwnd=title=>UiProbe.Window(p.Id,title);IntPtr[] ws=null;for(int i=0;i<100;i++){Pump(60);ws=all.Select(hwnd).ToArray();if(ws.All(h=>h!=IntPtr.Zero)&&IsZoomed(ws[0])&&IsIconic(ws[1]))break;}
   Console.WriteLine("visible="+ws.Count(h=>h!=IntPtr.Zero)+" max="+IsZoomed(ws[0])+" min="+IsIconic(ws[1]));Check(ws.All(h=>h!=IntPtr.Zero)&&IsZoomed(ws[0])&&IsIconic(ws[1]),"28 owned windows and control visible; first maximized, second minimized");
   var rules=F(form,"blockers");Action<bool> change=set=>{using(var timer=new Timer{Interval=100}){timer.Tick+=(s,e)=>{var d=Application.OpenForms.Cast<Form>().FirstOrDefault(f=>f.Text=="QQ 标题规则");if(d==null)return;timer.Stop();var checks=All(d).OfType<CheckedListBox>().Single();for(int k=0;k<checks.Items.Count;k++)checks.SetItemChecked(k,set||k!=2);All(d).OfType<Button>().First(b=>b.Text=="确认应用").PerformClick();};timer.Start();Call(rules,"ConfigureTitles",form,exe);}};
   Go(9);change(true);for(int i=0;i<100&&ws.Take(titles.Length).Any(IsWindowVisible);i++)Pump(80);
   Check(ws.Take(titles.Length).All(h=>!IsWindowVisible(h))&&IsWindowVisible(ws.Last()),"28/28 selected titles hidden; ordinary window unaffected");
   change(false);Pump(300);Check(IsWindowVisible(ws[2])&&ws.Take(titles.Length).Where((h,i)=>i!=2).All(h=>!IsWindowVisible(h)),"unchecking one title restored only its own window");
   form.Close();Pump(400);Check(ws.All(IsWindowVisible),"exit restored all owned windows");Check(IsZoomed(ws[0])&&IsIconic(ws[1]),"restored maximized and minimized states");}
   finally{var e=UiProbe.Window(p.Id,all.Last());if(e!=IntPtr.Zero)PostMessage(e,16,IntPtr.Zero,IntPtr.Zero);if(!p.WaitForExit(2500))p.Kill();}}
 }
 static void ExplorerDb(string sandbox){var l=F(form,"locations");Set(l,"Local",sandbox);Set(l,"Win",Path.Combine(sandbox,"Windows"));string update=Directory.CreateDirectory(Path.Combine(sandbox,@"Windows\SoftwareDistribution\DataStore\Logs")).FullName;File.WriteAllBytes(Path.Combine(update,"fixture.log"),new byte[97]);string dir=Directory.CreateDirectory(Path.Combine(sandbox,@"Microsoft\Windows\Explorer")).FullName;
 foreach(var n in new[]{"thumbcache_16.db","iconcache_32.db","other.db"})File.WriteAllBytes(Path.Combine(dir,n),new byte[131]);string sub=Directory.CreateDirectory(Path.Combine(dir,"隔离子目录")).FullName;File.WriteAllBytes(Path.Combine(sub,"iconcache_99.db"),new byte[50]);
 foreach(string rel in new[]{@"Netease\CloudMusic\webapp91x64\Code Cache",@"Netease\CloudMusic\downloads\Code Cache",@"Netease\CloudMusic\update",@"Microsoft\Windows\WebCache"}){
 string path=Path.Combine(Directory.CreateDirectory(Path.Combine(sandbox,rel)).FullName,"sample.dat");File.WriteAllBytes(path,new byte[113]);}
 foreach(string browser in new[]{@"Google\Chrome\User Data",@"Microsoft\Edge\User Data"}){
  string user=Path.Combine(sandbox,browser);
  foreach(string rel in new[]{@"Default\Service Worker\CacheStorage",@"Profile 7\Service Worker\ScriptCache",@"Default\DawnWebGPUCache","component_crx_cache",@"Default\private\Service Worker\CacheStorage"}){
   string path=Path.Combine(Directory.CreateDirectory(Path.Combine(user,rel)).FullName,"fixture.bin");
   File.WriteAllBytes(path,new byte[75]);File.SetLastWriteTimeUtc(path,DateTime.UtcNow.AddDays(-12));}
 } Check(CreateHardLink(Path.Combine(dir,"iconcache_alias.db"),Path.Combine(dir,"iconcache_32.db"),IntPtr.Zero),"hardlink fixture created");
 StartPage(1,sandbox);var inv=F(form,"inventory");var buckets=(IDictionary)F(inv,"Buckets");
 foreach(var name in new[]{"Windows 缩略图缓存","Windows 图标缓存"}){var b=buckets["缓存文件\n"+name];Check(b!=null&&(long)F(b,"FoundBytes")==131&&(long)F(b,"FoundCount")==1,name+" only direct matching file, counted once");}
  foreach(string app in new[]{"Google Chrome","Microsoft Edge"})foreach(string category in new[]{"站点离线存储","站点工作线程脚本","图形缓存","组件与扩展下载缓存"}){
 var hit=buckets["缓存文件\n"+app+" "+category];Check(hit!=null&&(long)F(hit,"FoundBytes")==75&&(long)F(hit,"FoundCount")==1,app+" "+category+" exact folder only");}
 Check((long)F(buckets["应用程序\n网易云音乐更新文件"],"FoundBytes")==113&&(long)F(buckets["缓存文件\n网易云音乐网页组件缓存"],"FoundBytes")==113&&(long)F(buckets["系统相关\nWindows WebCache 数据库"],"FoundBytes")==113,"music component and web database measured; unrelated download excluded");var updateBucket=buckets["系统相关\nWindows 更新记录"];Check(updateBucket!=null&&(long)F(updateBucket,"FoundBytes")==97,"Windows update database and logs counted once");Check(((IList)F(Page(1),"Rows")).Count==0&&(long)F(inv,"Bytes")==1742,"all logical files accounted; protected caches unselectable");Save("C盘-隔离来源总览");}
}
