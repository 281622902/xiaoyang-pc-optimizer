using System;
using System.Linq;
using System.Text;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections;
using System.Reflection;
using System.Windows.Forms;
using System.Threading;
using System.Runtime.InteropServices;
using System.Diagnostics;
partial class Acceptance {
 [DllImport("user32.dll")]static extern bool PrintWindow(IntPtr hwnd,IntPtr hdc,uint flags);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cls,string title);
 [DllImport("user32.dll")]static extern IntPtr GetDlgItem(IntPtr h,int id);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,uint msg,IntPtr wp,IntPtr lp);
 static string root,shots;static Form main;static int checks;
 static bool SupportsVolumeTests(string dir){return dir.StartsWith("release-v2.2",StringComparison.OrdinalIgnoreCase)||dir=="release-v2.3";}
 static object F(object o,string field){return o.GetType().GetField(field,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(o);}
 static object Call(object o,string m,params object[] args){return o.GetType().GetMethod(m,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Invoke(o,args);}
 static void Pump(int ms){var w=Stopwatch.StartNew();while(w.ElapsedMilliseconds<ms){Application.DoEvents();Thread.Sleep(8);}}
 static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);Console.WriteLine("PASS "+msg);checks++;}
 static object Page(int i){return ((Array)F(main,"pages")).GetValue(i);}
 static Control[] All(Control p){return p.Controls.Cast<Control>().SelectMany(c=>new[]{c}.Concat(All(c))).ToArray();}
 static Button Button(string t){return All(main).OfType<Button>().First(b=>b.Visible&&b.Text==t);}
 static void Click(string t){Button(t).PerformClick();Pump(80);}
 static void Go(int page){((Button[])F(main,"nav"))[page].PerformClick();Pump(70);}
 static void Idle(){var w=Stopwatch.StartNew();while(F(main,"job")!=null&&w.ElapsedMilliseconds<30000)Pump(25);Check(F(main,"job")==null,"worker returned");}
 static void Shot(string name){main.Refresh();Pump(120);using(var bmp=new Bitmap(main.Width,main.Height))using(var g=Graphics.FromImage(bmp)){var h=g.GetHdc();bool ok=PrintWindow(main.Handle,h,2);g.ReleaseHdc(h);if(!ok)throw new Exception("PrintWindow failed");bmp.Save(Path.Combine(shots,name+".png"),ImageFormat.Png);}}
 static void PageHeader(int page){
  Pump(100);using(var bitmap=new Bitmap(main.Width,main.Height))using(var g=Graphics.FromImage(bitmap)){
   var dc=g.GetHdc();bool ok=PrintWindow(main.Handle,dc,2);g.ReleaseHdc(dc);if(!ok)throw new Exception("screen capture failed");
   int height=page==1?158:132;
   using(var crop=bitmap.Clone(new Rectangle(204,33,bitmap.Width-220,height),bitmap.PixelFormat))
    crop.Save(Path.Combine(shots,"页面-"+page.ToString("00")+".png"),ImageFormat.Png);
  }
 }
 static void Respond(int id){ThreadPool.QueueUserWorkItem(o=>{int own=Process.GetCurrentProcess().Id;for(int j=0;j<400;j++){IntPtr dlg=FindWindow("#32770","小杨电脑优化");int pid;GetWindowThreadProcessId(dlg,out pid);if(dlg!=IntPtr.Zero&&pid==own){PostMessage(dlg,273,(IntPtr)id,GetDlgItem(dlg,id));return;}Thread.Sleep(15);}});}

 static void Set(object o,string key,object value){o.GetType().GetField(key,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(o,value);}
 static string Make(string dir,string name,int bytes,bool old=true){Directory.CreateDirectory(dir);string p=Path.Combine(dir,name);using(var file=File.Create(p))file.SetLength(bytes);if(old)File.SetLastWriteTimeUtc(p,DateTime.UtcNow.AddDays(-9));return p;}
 static object Row(int i,string name){return ((IList)F(Page(i),"Rows")).Cast<object>().Single(f=>(string)F(f,"Name")==name);}
 static string Txt(int id){return ((Label)((IDictionary)F(main,"notes"))[id]).Text;}
 static void SelectFile(string name,bool chosen){var list=(ListView)F(Page(1),"List");var item=list.Items.Cast<ListViewItem>().Single(x=>x.Text==name);item.Checked=chosen;Pump(60);}
 static void Source(string source){var tree=(TreeView)F(main,"cleanTree");Call(main,"Drill",tree.Nodes.Find(source,true).Single());Pump(70);}
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool CreateHardLink(string path,string existing,IntPtr security);
 [STAThread]static int Main(string[] args){
#if PAGE_AUDIT
 if(args.Length==2&&args[0]=="--popup"){Application.Run(new Form{Text=args[1],Width=320,Height=100});return 0;}
#endif
 string releaseDir=args.Length==0?"release-v2.1":args[0];string denied=null;System.Security.AccessControl.DirectorySecurity oldAcl=null;try{
 Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);root=Directory.CreateDirectory(Path.GetFullPath(Path.Combine("samples","汇总验收",Guid.NewGuid().ToString("N")))).FullName;
 shots=Directory.CreateDirectory(Path.GetFullPath(Path.Combine(releaseDir,"界面实图"))).FullName;var vol=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"小杨盘面验收",Guid.NewGuid().ToString("N"))).FullName;
 var tmp=Path.Combine(vol,"User","Temp");var local=Path.Combine(vol,"User","Local");var win=Path.Combine(vol,"Windows");string doc=Make(Path.Combine(vol,"User","Documents"),"私人文档.txt",4096);var keep=Make(tmp,"保留.tmp",1024);var change=Make(tmp,"变化.tmp",2048);var remove=Make(tmp,"撤掉.tmp",3072);
 Make(Path.Combine(local,"D3DSCache"),"着色样本.bin",8192);Make(Path.Combine(local,@"Google\Chrome\User Data\Default\Cache\Cache_Data"),"浏览器样本.bin",4096);
 if(SupportsVolumeTests(releaseDir)){Make(Path.Combine(local,@"Google\Chrome\User Data\Profile 1\Cache\Cache_Data"),"新缓存.bin",1536,false);Make(Path.Combine(local,@"Microsoft\Edge\User Data\Default\Cache\Cache_Data"),"新缓存.bin",768,false);Make(Path.Combine(local,@"Google\Chrome\User Data\Profile 1"),"Bookmarks",9876);Make(Path.Combine(local,@"Netease\CloudMusic\Cache"),"缓存样本.bin",2468);Make(Path.Combine(vol,@"User\Roaming\Tencent\QQ\Temp"),"临时样本.bin",333);Make(Path.Combine(vol,@"User\Roaming\BaiduNetdisk\Cache"),"缓存样本.bin",444);Make(Path.Combine(win,@"assembly\NativeImages_test"),"受保护映像.bin",999);}
 Make(Path.Combine(win,"Temp"),"旧安装临时.tmp",512);var wer=Make(Path.Combine(local,@"Microsoft\Windows\WER\ReportArchive"),"手选诊断.wer",256);
 Make(Path.Combine(win,@"SoftwareDistribution\DataStore"),"记录样本.edb",64);Make(Path.Combine(win,@"System32\config\RegBack"),"备份样本",512);Make(Path.Combine(vol,"没有已知来源"),"用途未知.xyz",128);
 var linked=Make(Path.Combine(win,"WinSxS"),"共享样本.dll",100);Directory.CreateDirectory(Path.Combine(win,"System32"));Check(CreateHardLink(Path.Combine(win,"System32","共享样本.dll"),linked,IntPtr.Zero),"fixture hard link");
 denied=Directory.CreateDirectory(Path.Combine(vol,"受限目录")).FullName;Make(denied,"不可列.txt",128);oldAcl=Directory.GetAccessControl(denied);var acl=Directory.GetAccessControl(denied);acl.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(System.Security.Principal.WindowsIdentity.GetCurrent().User,System.Security.AccessControl.FileSystemRights.ListDirectory,System.Security.AccessControl.AccessControlType.Deny));Directory.SetAccessControl(denied,acl);
 Make(Path.Combine(root,"xwechat_files","测试账号"),"微信附件.txt",4096);Make(Path.Combine(root,"Tencent Files","测试账号"),"QQ样本.txt",2048);var large=Make(root,"大文件样本.bin",104857600);var comp=Directory.CreateDirectory(Path.Combine(root,"压缩样本")).FullName;Make(comp,"内容一.txt",4096);Make(comp,"内容二.txt",8192);
 var asm=Assembly.LoadFrom(Path.GetFullPath(Path.Combine(releaseDir,"小杨电脑优化.exe")));main=(Form)Activator.CreateInstance(asm.GetType("DiskKeeper.Desktop"),new object[]{root});Set(Page(1),"Scope",vol);Set(Page(5),"Scope",comp);var loc=F(main,"locations");Set(loc,"Win",win);Set(loc,"Local",local);if(SupportsVolumeTests(releaseDir))Set(loc,"Roaming",Path.Combine(vol,"User","Roaming"));Set(loc,"Temp",tmp);Set(loc,"User",Path.Combine(vol,"User"));Set(loc,"Apps",Path.Combine(vol,"Apps"));Set(loc,"Apps86",Path.Combine(vol,"Apps86"));Set(loc,"Common",Path.Combine(vol,"Data"));main.Show();Pump(150);
 var cards=(IDictionary)F(main,"cards");var autoPages=new System.Collections.Generic.List<int>();bool v22=SupportsVolumeTests(releaseDir);
 if(v22){Check(cards.Values.Cast<CheckBox>().All(c=>c.Checked),"fresh installation selects all scan scopes");((Label)F(main,"scanTitle")).TextChanged+=(sender,evt)=>autoPages.Add((int)F(main,"active"));}
 foreach(DictionaryEntry c in cards)((CheckBox)c.Value).Checked=true;Click("一键扫描");Idle();Check((int)F(main,"active")==0&&Button("立即处理").Visible,"scan stayed home and offered manual processing");if(v22){Check(autoPages.SequenceEqual(new[]{1,2,2,3,7,5,9,4,6,8,10,11}),"auto pages "+String.Join(",",autoPages));Check(!((System.Windows.Forms.Timer)F(F(main,"ring"),"animation")).Enabled,"completed animation timer stopped");}
 Shot("01-首页扫描完成");var inv=F(main,"inventory");Check((long)F(inv,"HardLinks")==1&&(int)F(inv,"Misses")>=1,"hard links deduped and denied scope counted");
 Check(Txt(1).Contains("7 项")&&Txt(3).Contains("100.0 MB")&&Txt(5).Contains("2 个文件")&&Txt(5).Contains("12.0 KB"),"home counts and bytes from fixtures");
 var snapshots=(IDictionary)F(main,"snapshots");var startInventory=inv;for(int page=1;page<=11;page++){Go(page);if(v22&&page!=11)PageHeader(page);if(page==11)continue;Check(((Label)F(Page(page),"Summary")).Text.Length>0,"navigation reused result "+page);}Check(Object.ReferenceEquals(F(main,"inventory"),startInventory),"navigation did not replace inventory");foreach(DictionaryEntry pair in snapshots){int id=(int)pair.Key;int page=id==21||id==22?2:id;Go(0);Call(main,"OpenCard",id);int expected=((IList)F(pair.Value,"Rows")).Count;int shown=page==11?((ListBox)F(main,"history")).Items.Count:((ListView)F(Page(page),"List")).Items.Count;Check(shown==(v22&&page!=11?Math.Min(expected,180):expected),"home card details agree "+id);var badge=((Label[])F(main,"badges"))[page];Check((expected==0||badge.Visible)&&badge.BackColor.R>badge.BackColor.G&&badge.ForeColor==Color.White,"red navigation badge "+id);var needed=TextRenderer.MeasureText(badge.Text,badge.Font,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine);Check(badge.Width>=needed.Width&&badge.Right<=badge.Parent.ClientSize.Width&&badge.Top<5,"badge fitted in upper right "+id);}
 Check(Object.ReferenceEquals(F(main,"inventory"),startInventory),"all card clicks used same inventory");Go(0);Click("立即处理");Check((int)F(main,"active")==1&&((IList)F(Page(1),"Rows")).Count==7,"immediate processing reused current C result");Shot("02-C盘分组推荐");
 if(v22){long discovery=(long)Call(main,"DiscoveredSize");
 var boxes=All(main).OfType<CheckBox>().ToList();var chrome=boxes.Single(b=>b.AccessibleName=="Google Chrome 勾选");
 Check(chrome.Enabled&&chrome.Checked,"source checkbox is visibly selected");
 Check(!boxes.Single(b=>b.AccessibleName=="网易云音乐 勾选").Enabled,"read-only source visibly disabled");
 var buckets=(IDictionary)F(inv,"Buckets");var chromeBucket=buckets["缓存文件\nGoogle Chrome 磁盘缓存"];
 Check((long)F(chromeBucket,"Bytes")==5632,"multiple profiles counted once; bookmarks excluded");
 chrome.AccessibilityObject.DoDefaultAction();Pump(250);
 Check(!((bool)F(Row(1,"浏览器样本.bin"),"Marked"))&&discovery==(long)Call(main,"DiscoveredSize"),"source check toggles files, discovery stays fixed");
 var groupBox=All(main).OfType<CheckBox>().First(b=>b.AccessibleName=="全部可处理项 勾选");Check(groupBox.CheckState==CheckState.Indeterminate,"parent checkbox reflects mixed leaves");Shot("08-常显复选框与半选");
 var again=All(main).OfType<CheckBox>().Single(b=>b.AccessibleName=="Google Chrome 勾选");again.AccessibilityObject.DoDefaultAction();Pump(160);Check((bool)F(Row(1,"浏览器样本.bin"),"Marked"),"rechecking restores file selection");
 main.Size=new Size(760,510);Pump(80);Shot("09-小窗口复选框");main.Scale(new SizeF(1.25f,1.25f));Pump(100);Shot("10-放大复选框");main.Scale(new SizeF(.8f,.8f));main.Size=new Size(1076,709);Pump(100);
 }
 Check((bool)F(Row(1,"保留.tmp"),"Marked")&&!(bool)F(Row(1,"手选诊断.wer"),"Marked"),"temp recommended and report opt-in");
 Call(main,"Overview");var overview=(FlowLayoutPanel)F(main,"tileOverview");var bottom=overview.Controls.Cast<Control>().Last();overview.ScrollControlIntoView(bottom);Pump(150);Shot("02b-系统备份与未统计");Source("用户 Temp");SelectFile("保留.tmp",false);SelectFile("变化.tmp",false);Source("Windows 错误报告归档");SelectFile("手选诊断.wer",true);
 Go(2);Check(((IList)F(Page(2),"Rows")).Cast<object>().All(x=>!(bool)F(x,"Marked")),"chat remains unchecked");Go(1);Check(!((bool)F(Row(1,"保留.tmp"),"Marked")),"manual deselection persisted");
 File.Delete(remove);File.AppendAllText(change,"changed");File.SetLastWriteTimeUtc(change,DateTime.UtcNow.AddDays(-8));Make(tmp,"新增.tmp",512);Click("重新扫描");Idle();
 Check(!(bool)F(Row(1,"保留.tmp"),"Marked")&&(bool)F(Row(1,"变化.tmp"),"Marked")&&(bool)F(Row(1,"新增.tmp"),"Marked")&&(bool)F(Row(1,"手选诊断.wer"),"Marked"),"rescan preserved unchanged overrides and recalculated changed/new");
 Check(!((IList)F(Page(1),"Rows")).Cast<object>().Any(x=>Equals(F(x,"Name"),"撤掉.tmp")),"removed file no longer counted");Check(File.Exists(keep)&&File.Exists(change)&&File.Exists(wer)&&File.Exists(doc),"scan made no deletions");
 Source("用户 Temp");Shot("03-来源明细与勾选");Click("预览勾选项");Respond(2);Click("确认执行");Check(File.Exists(change)&&File.Exists(wer),"cancel leaves all intact");Respond(1);Click("确认执行");Idle();Check(Txt(1).Contains("1 项"),"post-processing homepage remaining count");Check((int)F(main,"active")==1&&File.Exists(keep)&&File.Exists(doc)&&!File.Exists(change),"explicit processing only and stayed in C");Shot("04-处理完成");Click("下一项：微信 QQ 专清");Check((int)F(main,"active")==2&&((IList)F(Page(2),"Rows")).Count==2,"manual advance reused both chat results");Shot("05-手动进入聊天专清");
 Go(0);main.Size=new Size(760,510);Pump(120);Shot("06-小窗口结果");Check(((Label[])F(main,"badges"))[4].Right<=((Label[])F(main,"badges"))[4].Parent.ClientSize.Width,"small window badge inside row");main.Scale(new SizeF(1.25f,1.25f));Pump(100);Shot("07-布局放大125");
 foreach(DictionaryEntry c in cards)((CheckBox)c.Value).Checked=(int)c.Key==1;Set(Page(1),"Scope",Path.Combine(vol,"不存在"));Click("重新扫描");Idle();Check(Txt(1).Contains("不可用")&&Txt(3).Contains("未勾选"),"unavailable and unselected distinct");
 var empty=Directory.CreateDirectory(Path.Combine(vol,"空目录")).FullName;Set(Page(1),"Scope",empty);Click("重新扫描");Idle();Check(Txt(1).Contains("0 项"),"successfully scanned zero distinct from failure");
 Set(Page(1),"Scope",vol);Button("重新扫描").PerformClick();((System.Threading.CancellationTokenSource)F(main,"job")).Cancel();Idle();Check(Txt(1)=="已取消","cancel state separate");if(v22){int n=autoPages.Count;Pump(350);Check(n==autoPages.Count&&!((System.Windows.Forms.Timer)F(F(main,"ring"),"animation")).Enabled,"cancel stops page transitions and animation");}
#if PAGE_AUDIT
 Go(0);main.Size=new Size(1076,709);Set(Page(1),"Scope",vol);AuditPages(cards);
#endif
 Console.WriteLine("COUNT="+checks);main.Close();return 0;
 }catch(Exception e){Console.WriteLine(e);return 1;}finally{if(oldAcl!=null&&denied!=null)Directory.SetAccessControl(denied,oldAcl);}}
}





