using System;
using System.IO;
using System.Collections;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;

partial class PageProbe {
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr hwnd);
 [System.Runtime.InteropServices.DllImport("winsqlite3.dll",CallingConvention=System.Runtime.InteropServices.CallingConvention.Cdecl)]static extern int sqlite3_open_v2(byte[] name,out IntPtr db,int flags,IntPtr vfs);
 [System.Runtime.InteropServices.DllImport("winsqlite3.dll",CallingConvention=System.Runtime.InteropServices.CallingConvention.Cdecl)]static extern int sqlite3_exec(IntPtr db,byte[] sql,IntPtr cb,IntPtr arg,IntPtr err);
 [System.Runtime.InteropServices.DllImport("winsqlite3.dll",CallingConvention=System.Runtime.InteropServices.CallingConvention.Cdecl)]static extern int sqlite3_close(IntPtr db);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr key,IntPtr flags);
 static void MakeHistory(string path){IntPtr db;if(sqlite3_open_v2(System.Text.Encoding.UTF8.GetBytes(path+"\0"),out db,6,IntPtr.Zero)!=0)throw new IOException();try{if(sqlite3_exec(db,System.Text.Encoding.UTF8.GetBytes("CREATE TABLE visits(id);CREATE TABLE downloads(id);INSERT INTO visits VALUES(1),(2);INSERT INTO downloads VALUES(1);\0"),IntPtr.Zero,IntPtr.Zero,IntPtr.Zero)!=0)throw new IOException();}finally{sqlite3_close(db);}}
 static DataGridView GridFor(int n){return (DataGridView)F(Page(n),"Table");}
 static DataGridViewRow FindRow(int n,string fragment){return GridFor(n).Rows.Cast<DataGridViewRow>().First(x=>Convert.ToString(x.Cells[2].Value).Contains(fragment));}
 static void GridClick(int n,DataGridViewRow row,int col){var grid=GridFor(n);grid.CurrentCell=row.Cells[col];typeof(DataGridView).GetMethod("OnCellClick",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(grid,new object[]{new DataGridViewCellEventArgs(col,row.Index)});Pump(100);}
 static string ReviewText(){return All(form).OfType<TextBox>().First(t=>t.Visible&&t.ReadOnly&&t.Multiline).Text;}
 static void StartPage(int id,string scope){Only(id);if(scope!=null)Set(Page(id),"Scope",scope);Btn("一键扫描").PerformClick();Idle();Go(id);}
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern IntPtr GetLastActivePopup(IntPtr hwnd);
 static void CancelDialog(string label){
  var owner=form.Handle;bool seen=false;using(var t=new Timer{Interval=120}){
   t.Tick+=(o,e)=>{var pop=GetLastActivePopup(owner);int pid;GetWindowThreadProcessId(pop,out pid);if(pop!=owner&&pop!=IntPtr.Zero&&pid==System.Diagnostics.Process.GetCurrentProcess().Id){seen=true;PostMessage(pop,16,IntPtr.Zero,IntPtr.Zero);}};
   t.Start();Btn(label).PerformClick();t.Stop();Check(seen,"opened and cancelled "+label);}
 }
 static partial void NewPage(string stage){
  if(stage=="new-pickers239"){Pickers239();return;}if(stage=="new-detail239"){Detail239();return;}if(stage=="new-audit239"){Audit239();return;}if(stage=="new-extra239"){Extra239();return;}if(stage=="new-system239"){System239();return;}if(stage=="new-tasks239"){Tasks239();return;}if(stage=="new-clean239"){Clean239();return;}if(stage=="new-hud239"){Hud239();return;}if(stage=="new-menu238-live"){Menus238();return;}if(stage=="new-startbar-live"){Startbar();return;}if(stage=="new-login238-live"){TestLoginRecord();return;}
  string sandbox=Directory.CreateDirectory(Path.Combine(root,Guid.NewGuid().ToString("N").Substring(0,7))).FullName;form.Size=new Size(1000,640);Pump(50);
  if(stage=="new-startaudit-live"){StartupAudit();return;}if(stage=="new-loginswitch"){TestLoginRecord();return;}
  if(stage=="new-user-uninstall"){UserUninstall();return;}
  if(stage=="new-catalog-restore"){CatalogRestore();return;}
  if(stage=="new-explorer-db"){ExplorerDb(sandbox);return;}
  if(stage=="new-open-edge"||stage=="new-open-chrome"){
   Go(7);ApproveTest();Btn(stage=="new-open-edge"?"Edge 清理设置 ↗":"Chrome 清理设置 ↗").PerformClick();Pump(300);Console.WriteLine("Confirmed browser privacy navigation");return;
  }
  if(stage=="new-browser-fallback"){
   Go(7);foreach(string app in new[]{"Chrome","Edge"}){
    bool saw=false;using(var t=new Timer{Interval=120}){t.Tick+=(sender,e)=>{var w=GetLastActivePopup(form.Handle);if(w==form.Handle||w==IntPtr.Zero)return;int pid;GetWindowThreadProcessId(w,out pid);if(pid!=System.Diagnostics.Process.GetCurrentProcess().Id)return;
     saw=UiProbe.Labels(w).Any(label=>label.Contains("Ctrl+Shift+Delete")&&label.Contains(app));PostMessage(w,16,IntPtr.Zero,IntPtr.Zero);};t.Start();Btn(app+" 清理设置 ↗").PerformClick();Check(saw,"visible fallback before opening "+app);}
   }return;
  }
  if(stage=="new-fixture-msi"){
   const string code="{6f9b5694-f0f1-437c-919b-0d2daf2d9dea}";string target=Path.GetFullPath(Path.Combine("samples","V235卸载样本","仅卸载验收","test.txt"));Check(new FileInfo(target).Length==17,"isolated MSI fixture payload");
   StartPage(8,null);var items=((IList)F(Page(8),"Rows")).Cast<object>().Where(r=>String.Equals((string)F(r,"Name"),"MsiPackage",StringComparison.Ordinal)&&String.Equals((string)F(F(r,"Value"),"ProductCode"),code,StringComparison.OrdinalIgnoreCase)).ToList();Check(items.Count==1,"exact registered disposable product code");
   ((TextBox)F(Page(8),"Search")).Text="MsiPackage";var grid=GridFor(8);var row=grid.Rows.Cast<DataGridViewRow>().Single(r=>r.Tag==items[0]);GridClick(8,row,4);Check(ReviewText().Contains("Windows Installer")&&ReviewText().Contains("MsiPackage"),"row preview names fixture");
   Btn("返回结果").PerformClick();Check(File.Exists(target),"preview cancellation preserves sample");
   GridClick(8,grid.Rows.Cast<DataGridViewRow>().Single(r=>r.Tag==items[0]),4);ApproveTest();Btn("确认执行").PerformClick();var timeout=System.Diagnostics.Stopwatch.StartNew();while(F(form,"job")!=null&&timeout.Elapsed.TotalSeconds<180)Pump(60);Check(F(form,"job")==null,"uninstaller completed");
   Check(!File.Exists(target),"fixture payload removed");Check(!((IList)F(Page(8),"Rows")).Cast<object>().Any(r=>String.Equals((string)F(F(r,"Value"),"ProductCode"),code,StringComparison.OrdinalIgnoreCase)),"installed list reread without fixture");return;
  }
  if(stage=="new-memory-existing"){
   var originals=System.Diagnostics.Process.GetProcessesByName("memreduct").Select(p=>p.Id).OrderBy(x=>x).ToArray();Check(originals.Length>0,"existing Mem Reduct found");var clicked=false;
   using(var timer=new Timer{Interval=100}){timer.Tick+=(o,e)=>{var win=FindWindow("#32770",null);int pid;GetWindowThreadProcessId(win,out pid);if(win!=IntPtr.Zero&&pid==System.Diagnostics.Process.GetCurrentProcess().Id){clicked=true;PostMessage(win,273,(IntPtr)1,IntPtr.Zero);}};timer.Start();Btn("系统内存清理").PerformClick();timer.Stop();}
   Pump(150);var after=System.Diagnostics.Process.GetProcessesByName("memreduct").Select(p=>p.Id).OrderBy(x=>x).ToArray();Check(originals.SequenceEqual(after),"same Mem Reduct processes after opening optional entry");Console.WriteLine("existing tray notice="+clicked);return;
  }
  if(stage=="new-system"){
   var locations=F(form,"locations");Set(locations,"Win",sandbox);var dirs=new[]{@"Installer\$PatchCache$", @"IME\IMEJP",@"IME\IMEKR",@"IME\IMETC"};foreach(var folder in dirs){var p=Directory.CreateDirectory(Path.Combine(sandbox,folder));File.WriteAllBytes(Path.Combine(p.FullName,"fixture.bin"),new byte[120]);}
   var other=Directory.CreateDirectory(Path.Combine(sandbox,"zz-other")).FullName;var measured=Path.Combine(sandbox,dirs[1],"fixture.bin");Check(CreateHardLink(Path.Combine(other,"alias.bin"),measured,IntPtr.Zero),"fixture hard link across measured and generic source");StartPage(1,sandbox);var inv=F(form,"inventory");var groups=((IDictionary)F(inv,"Buckets")).Values.Cast<object>().Where(o=>((string)F(F(o,"Origin"),"Source")).Contains("输入法资源")||((string)F(F(o,"Origin"),"Source")).Contains("补丁基线")).ToList();Check(groups.Count==4&&groups.All(o=>(long)F(o,"FoundBytes")==120)&&(long)F(inv,"Bytes")==480&&(long)F(inv,"HardLinks")>=1,"four system sources measured individually");Check(((IList)F(Page(1),"Rows")).Count==0,"input-method resources and baseline never offered for cleanup");return;
  }
  if(stage=="new-denied"){
   var loc=F(form,"locations");Set(loc,"Win",sandbox);string dir=Directory.CreateDirectory(Path.Combine(sandbox,"IME","IMEJP")).FullName;File.WriteAllText(Path.Combine(dir,"keep.dat"),"fixture");var old=Directory.GetAccessControl(dir);
   try{var acl=Directory.GetAccessControl(dir);acl.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(System.Security.Principal.WindowsIdentity.GetCurrent().User,System.Security.AccessControl.FileSystemRights.ListDirectory,System.Security.AccessControl.AccessControlType.Deny));Directory.SetAccessControl(dir,acl);StartPage(1,sandbox);var inv=F(form,"inventory");var bucket=((IDictionary)F(inv,"Buckets")).Values.Cast<object>().Single(o=>(string)F(F(o,"Origin"),"Source")=="日文输入法资源");Check((bool)F(bucket,"Partial")&&(long)F(bucket,"FoundCount")==0,"denied source marked unreadable not empty");}finally{Directory.SetAccessControl(dir,old);}
   Go(0);Only(4);Btn("重新扫描").PerformClick();Idle();Go(4);string source=Path.Combine(sandbox,"便携样本.exe");File.Copy(Path.Combine(distribution,"小杨电脑优化.exe"),source);Call(form,"AddPortable",source);((TextBox)F(Page(4),"Search")).Text="便携样本";old=Directory.GetAccessControl(dir);
   try{var acl=Directory.GetAccessControl(dir);acl.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(System.Security.Principal.WindowsIdentity.GetCurrent().User,System.Security.AccessControl.FileSystemRights.CreateFiles,System.Security.AccessControl.AccessControlType.Deny));Directory.SetAccessControl(dir,acl);Call(form,"SetSoftwareFolder",dir);GridClick(4,FindRow(4,"便携样本"),4);Idle();Check(!Btn("确认执行").Enabled&&ReviewText().Contains("新建文件权限"),"readable but nonwritable destination blocked in preview");Btn("返回结果").PerformClick();Check(File.Exists(source)&&!File.Exists(Path.Combine(dir,"便携样本.exe")),"source preserved");}finally{Directory.SetAccessControl(dir,old);}return;
  }
  if(stage=="new-rule-dialog"){
   Go(9);var blockers=F(form,"blockers");string exe=typeof(PageProbe).Assembly.Location;
   Action<bool,bool> change=(apply,check)=>{using(var t=new Timer{Interval=150}){t.Tick+=(sender,e)=>{var dlg=Application.OpenForms.Cast<Form>().FirstOrDefault(x=>x.Text=="QQ 标题规则");if(dlg==null)return;t.Stop();var list=All(dlg).OfType<CheckedListBox>().Single();Check(list.Items.Count>=25,"catalog renders observed distinct titles");list.SetItemChecked(list.Items.IndexOf("腾讯新闻"),check);if(!apply){dlg.Refresh();using(var shot=new Bitmap(dlg.Width,dlg.Height)){using(var g=Graphics.FromImage(shot)){var dc=g.GetHdc();try{PrintWindow(dlg.Handle,dc,2);}finally{g.ReleaseHdc(dc);}}shot.Save(Path.Combine(shots,"QQ标题规则.png"));}}All(dlg).OfType<Button>().First(b=>b.Text==(apply?"确认应用":"返回")).PerformClick();};t.Start();if(apply)Call(blockers,"ConfigureTitles",form,exe);else Btn("QQ 标题规则").PerformClick();}};
   change(false,true);Check(((Array)Call(blockers,"Active")).Length==0,"cancel leaves no active rules");
   var pi=new System.Diagnostics.ProcessStartInfo(exe,"--view 腾讯新闻"){UseShellExecute=false,CreateNoWindow=true};using(var helper=System.Diagnostics.Process.Start(pi)){try{var handle=IntPtr.Zero;for(int i=0;i<120;i++){Pump(30);helper.Refresh();handle=helper.MainWindowHandle;if(handle!=IntPtr.Zero)break;}
    Check(handle!=IntPtr.Zero&&IsWindowVisible(handle),"dedicated title window visible");change(true,true);for(int i=0;i<120&&IsWindowVisible(handle);i++)Pump(50);Check(!IsWindowVisible(handle),"confirmed catalog rule hides only fixture target");var activeRules=(Array)Call(blockers,"Active");Check(activeRules.Length==1&&(int)F(activeRules.GetValue(0),"Hits")>=1,"actual template hit counted");change(true,false);Pump(250);Check(IsWindowVisible(handle)&&((Array)Call(blockers,"Active")).Length==0,"unchecking restores window and removes rule");}finally{if(!helper.HasExited){helper.CloseMainWindow();if(!helper.WaitForExit(1500))helper.Kill();}}}return;
  }
  if(stage=="new-rules"){
   var rules=form.GetType().Assembly.GetType("DiskKeeper.PopupRules");var itemType=rules.GetNestedType("Item",BindingFlags.NonPublic);var recognize=rules.GetMethod("Recognized");string qq=Environment.GetEnvironmentVariable("XY_TEST_QQ_EXE");Check(File.Exists(qq),"installed QQ executable metadata available");
   var item=Activator.CreateInstance(itemType,true);Set(item,"Exe",qq);
   foreach(string title in (string[])rules.GetField("Titles",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null)){Set(item,"Title",title);Check((bool)recognize.Invoke(null,new[]{item}),"recognized dedicated title "+title);}
   Set(item,"Title","普通聊天窗口");Check(!(bool)recognize.Invoke(null,new[]{item}),"ordinary chat not recognized");Set(item,"Title","腾讯新闻");Set(item,"Exe",typeof(PageProbe).Assembly.Location);Check(!(bool)recognize.Invoke(null,new[]{item}),"unrelated program not recognized");return;
  }
  if(stage=="new-rowaudit-live"){
   Only(4,8,10);Btn("一键扫描").PerformClick();Idle();
   foreach(int page in new[]{4,8,10}){Go(page);var v=Page(page);var grid=GridFor(page);int total=0,sections=0;
    while(true){sections++;
     foreach(DataGridViewRow row in grid.Rows){var f=row.Tag;if(f==null)throw new Exception("missing data row");
      string name=(string)F(f,"Name");if(!Convert.ToString(row.Cells[2].Value).StartsWith(name,StringComparison.Ordinal))throw new Exception("name mapping");
      string status=Convert.ToString(row.Cells[3].Value);if(page==10){if(status!=(string)F(f,"StartupState"))throw new Exception("startup data mapping");}
      else {long size=(long)F(f,"Size");string expected=size<0?"未知":(string)form.GetType().Assembly.GetType("DiskKeeper.Core").GetMethod("Bytes").Invoke(null,new object[]{size});if(status!=expected)throw new Exception("size mapping");}
      grid.CurrentCell=row.Cells[2];if(String.IsNullOrWhiteSpace(Convert.ToString(row.Cells[4].Value)))throw new Exception("empty action");total++;
     }
     var next=(Button)F(v,"Next");if(!next.Visible||!next.Enabled)break;next.PerformClick();Pump(80);
    }
    Check(total==((IList)F(v,"Rows")).Count,"all rows visited page "+page+" rows="+total+" pages="+sections);
    var prev=(Button)F(v,"Prev");while(prev.Visible&&prev.Enabled){prev.PerformClick();Pump(50);}Check((int)F(v,"Offset")==0,"returned first page "+page);
   }return;
  }
  if(stage=="new-dialogs"){
   foreach(int p in new[]{1,2,3,4,5,6,7,10}){
    Go(p);string[] items=p==1?new[]{"选择扫描范围"}:p==2?new[]{"手选数据目录"}:p==3?new[]{"选择扫描范围","选择其他位置","个人文件归档"}:p==4?new[]{"选择其他位置","添加便携副本"}:p==5?new[]{"选择扫描范围","选择普通文件"}:p==6?new[]{"选择扫描范围","添加另一目录","优先保留目录"}:p==7?new[]{"Edge 清理设置 ↗","Chrome 清理设置 ↗"}:new[]{"管理登录启动 ↗","管理任务 ↗","管理服务 ↗"};
    foreach(var item in items)CancelDialog(item);
   }return;
  }
  if(stage=="new-clean-ui"){
   sandbox=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"XiaoYangAcceptance",Guid.NewGuid().ToString("N"))).FullName;var loc=F(form,"locations");Set(loc,"Temp",sandbox);var file=Path.Combine(sandbox,"隔离.tmp");File.WriteAllText(file,"fixture");File.SetLastWriteTimeUtc(file,DateTime.UtcNow.AddDays(-12));Only(1);Set(Page(1),"Scope",sandbox);Btn("一键扫描").PerformClick();Idle();Btn("立即处理").PerformClick();Pump(80);Check(File.Exists(file),"home action opens reviewable results");var rows=(IList)F(Page(1),"Rows");Check(rows.Count==1&&(bool)F(rows[0],"Marked"),"only old temporary sample recommended");Btn("预览勾选项").PerformClick();Check(ReviewText().Contains(file),"preview includes exact fixture");Btn("返回结果").PerformClick();Check(File.Exists(file),"return leaves original");Btn("预览勾选项").PerformClick();ApproveTest();Btn("确认执行").PerformClick();Idle();foreach(var line in ((ListBox)F(form,"history")).Items.Cast<object>().Select(o=>o.ToString()).Where(x=>x.Contains("跳过")||x.Contains("回收站")))Console.WriteLine(line.Replace(sandbox,"[隔离目录]"));bool recycled=!File.Exists(file);Btn("下一项：微信 QQ 专清").PerformClick();Check((int)F(form,"active")==2,"manual next enters chat");Check(recycled,"only confirmed fixture recycled");return;
  }
  if(stage=="new-twin-live"){TwinProbe();return;}
  if(stage=="new-audit-live"){
   Only(1,22);Btn("一键扫描").PerformClick();Idle();Check((int)F(form,"active")==0,"completed round returned home");
   var d=(IDictionary)F(form,"snapshots");Console.WriteLine("C "+F(d[1],"Text")+" QQ "+F(d[22],"Text"));
   var inventory=F(form,"inventory");Console.WriteLine("PAGE_BYTES="+F(inventory,"PageBytes")+" BIN_BYTES="+F(inventory,"BinBytes")+" DENIED="+F(inventory,"Misses"));foreach(DictionaryEntry kv in (IDictionary)F(inventory,"Buckets")){var o=F(kv.Value,"Origin");if((bool)F(o,"Measured"))Console.WriteLine(F(o,"Source")+" | "+F(kv.Value,(distribution=="release-v2.3.5"||distribution=="release-v2.3.6"||distribution=="release-v2.3.7")?"FoundCount":"Count")+" | "+F(kv.Value,(distribution=="release-v2.3.5"||distribution=="release-v2.3.6"||distribution=="release-v2.3.7")?"FoundBytes":"Bytes"));}
   var groups=((IEnumerable)F(d[22],"Rows")).Cast<object>().GroupBy(o=>(string)F(o,"Category"));foreach(var g in groups)Console.WriteLine(g.Key+" | "+g.Count()+" | "+g.Sum(o=>(long)F(o,"Size")));
   Save("首页-本轮完成");return;
  }
  if(stage=="new-cancel-live"){
   Only(1);Btn("一键扫描").PerformClick();Pump(400);Check(F(form,"job")!=null,"real scan active");Save("扫描相位甲");Pump(250);Save("扫描相位乙");
   var time=System.Diagnostics.Stopwatch.StartNew();Btn("取消扫描").PerformClick();Check(!((Button)F(form,"scanCancel")).Enabled,"cancel feedback immediate");Idle();Console.WriteLine("cancel_to_idle_ms="+time.ElapsedMilliseconds);
   int here=(int)F(form,"active");Pump(400);Check(here==(int)F(form,"active")&&!((Panel)F(form,"scanPanel")).Visible,"no navigation or activity after cancel");
   Go(0);Btn("重新扫描").PerformClick();Pump(400);time.Restart();form.Close();while(!form.IsDisposed&&time.ElapsedMilliseconds<5000)Pump(10);Check(form.IsDisposed,"non-tray close during scan disposes window");Console.WriteLine("close_to_dispose_ms="+time.ElapsedMilliseconds);return;
  }
  if(stage=="new-evidence"||stage=="new-online"){bool online=stage=="new-online";
   string sample=Path.Combine(sandbox,"文档.txt");File.WriteAllText(sample,"offline fixture");Go(1);Set(Page(1),"Scope",sandbox);AuditMenu(1,"空间分析");Idle();
   var tree=All(form).OfType<TreeView>().First(x=>x.Visible&&x.Nodes.Count>0&&x.Nodes[0].Nodes.Count>0&&x.Nodes[0].Nodes[0].Text.Contains("文档.txt"));
   tree.SelectedNode=tree.Nodes[0].Nodes[0];var panel=tree.Parent;Button inspect=All(panel).OfType<Button>().Single(x=>x.Text=="文件归属");
   var old=System.Net.WebRequest.DefaultWebProxy;if(!online)System.Net.WebRequest.DefaultWebProxy=new System.Net.WebProxy("http://127.0.0.1:1");
   int phase=0;bool local=false,offline=false;var timeout=System.Diagnostics.Stopwatch.StartNew();
   using(var timer=new Timer{Interval=120}){timer.Tick+=(o,e)=>{var dialog=Application.OpenForms.Cast<Form>().FirstOrDefault(f=>f.Text=="文件归属");if(dialog==null)return;
    var box=All(dialog).OfType<RichTextBox>().Single();if(phase==0){phase=1;local=box.Text.Contains("未知");var terms=All(dialog).OfType<ComboBox>().Single();foreach(var index in Enumerable.Range(0,terms.Items.Count))terms.SelectedIndex=index;
     ApproveTest();All(dialog).OfType<Button>().Single(x=>x.Text=="联网查询").PerformClick();}
    else if(box.Text.Contains("查询日期")||box.Text.Contains("联网查询不可用")||timeout.Elapsed.TotalSeconds>20){offline=(online?box.Text.Contains("https://learn.microsoft.com/")&&box.Text.Contains("查询日期"):box.Text.Contains("联网查询不可用"))&&box.Text.Contains("未知");if(online)foreach(string ln in box.Lines.Where(line=>line.StartsWith("https://learn.microsoft.com/")||line.StartsWith("查询日期")||line.StartsWith("联网查询不可用")))Console.WriteLine(ln);timer.Stop();dialog.Close();}};
    try{timer.Start();inspect.PerformClick();}finally{timer.Stop();System.Net.WebRequest.DefaultWebProxy=old;}}
   Check(local,"local unknown origin visible");Check(offline,online?"public source and date returned with local evidence":"failed query retains local evidence");Btn("返回清理结果").PerformClick();Check(File.ReadAllText(sample)=="offline fixture","space tree returned and original unchanged");return;
  }
  if(stage=="new-options"){
   for(int page=0;page<12;page++){Go(page);Console.WriteLine("PAGE "+page);
    foreach(var c in All(form).Where(c=>c.Visible&&(c is Button||c is CheckBox||c is ComboBox))){if(((Button[])F(form,"nav")).Contains(c as Button))continue;
     if(c is ComboBox){var combo=(ComboBox)c;var orig=combo.SelectedIndex;var items=combo.Items.Cast<object>().ToList();foreach(var item in items){combo.SelectedItem=item;Pump(5);}combo.SelectedIndex=orig;Console.WriteLine("下拉 | "+combo.AccessibleName+" | "+String.Join("、",items));}
     else Console.WriteLine("控件 | "+c.Text+" | "+(c.Enabled?"可用":"禁用"));}
    if(page>=2&&page<=10)Console.WriteLine("列 | "+String.Join("、",GridFor(page).Columns.Cast<DataGridViewColumn>().Where(c=>c.Visible).OrderBy(c=>c.DisplayIndex).Select(c=>c.HeaderText)));}
   return;
  }
  if(stage=="new-tray-state"){
   var m=F(form,"monitor");var tray=(NotifyIcon)F(m,"tray");var sampler=(Timer)F(m,"timer");Btn("资源监控").PerformClick();
   form.WindowState=FormWindowState.Maximized;Pump(100);form.Close();Pump(100);tray.ContextMenuStrip.Items[0].PerformClick();Pump(150);
   Check(form.Visible&&form.WindowState==FormWindowState.Maximized,"closing maximized to tray and reopening preserves maximized state");
   form.WindowState=FormWindowState.Minimized;Pump(120);tray.ContextMenuStrip.Items[0].PerformClick();Pump(120);
   Check(form.Visible&&form.WindowState==FormWindowState.Maximized,"minimize from maximized and reopen restores maximized state");
   form.WindowState=FormWindowState.Normal;Pump(100);var normal=form.Bounds;form.WindowState=FormWindowState.Minimized;Pump(100);tray.ContextMenuStrip.Items[0].PerformClick();Pump(120);Check(form.Bounds==normal&&form.WindowState==FormWindowState.Normal,"normal geometry restored");
   tray.ContextMenuStrip.Items[3].PerformClick();Pump(100);Check(form.IsDisposed&&!tray.Visible&&!sampler.Enabled,"quit stops sampler");return;
  }
  if(stage=="new-monitor"){
   var monitor=F(form,"monitor");var widget=(Form)F(monitor,"widget");var tray=(NotifyIcon)F(monitor,"tray");var timer=(Timer)F(monitor,"timer");
   Check(!tray.Visible&&!timer.Enabled,"cold launch has no sampler or tray");
   Btn("资源监控").PerformClick();Pump(3300);Check(timer.Enabled&&widget.Visible&&tray.Visible,"visible monitor samples");
   var readings=String.Join(" | ",((Label[])F(monitor,"values")).Select(v=>v.Text));Console.WriteLine(readings);
   Save("首页-监控启用");form.Close();Pump(100);Check(!form.Visible&&!form.IsDisposed,"close hides enabled owner");
   tray.ContextMenuStrip.Items[1].PerformClick();Check(!widget.Visible&&!timer.Enabled,"tray hide stops sampling");
   tray.ContextMenuStrip.Items[0].PerformClick();Check(form.Visible,"tray restores owner");
   tray.ContextMenuStrip.Items[1].PerformClick();Check(widget.Visible&&timer.Enabled,"tray show resumes sampling");
   tray.ContextMenuStrip.Items[2].PerformClick();Check(form.Visible&&!timer.Enabled&&!tray.Visible,"stop removes tray and sampler");
   Btn("资源监控").PerformClick();tray.ContextMenuStrip.Items[3].PerformClick();Pump(80);Check(form.IsDisposed&&!timer.Enabled&&!tray.Visible,"quit disposes window tray and timer");return;
  }
  if(stage=="new-cache"){
   var l=F(form,"locations");Set(l,"Local",sandbox);var relative=@"Google\Chrome\User Data\Default";
   foreach(string d in new[]{"GPUCache",@"Extensions\private\GPUCache"}){var directory=Directory.CreateDirectory(Path.Combine(sandbox,relative,d));string f=Path.Combine(directory.FullName,"data");File.WriteAllText(f,"fixture");File.SetLastWriteTimeUtc(f,DateTime.UtcNow.AddDays(-10));}
   StartPage(1,sandbox);Save("C盘-隔离样本分类");var rows=(IEnumerable)F(Page(1),"Rows");int count=0;foreach(var row in rows){string path=(string)F(row,"Path");Check(path.IndexOf("Extensions",StringComparison.OrdinalIgnoreCase)<0,"nested private folder excluded");count++;}Check(count==1,"only actual profile cache eligible");return;
  }
  if(stage=="new-feedback"){
   var card=((CheckBox)((IDictionary)F(form,"cards"))[1]).Parent;
   var button=card.Controls.OfType<Button>().Single();
   form.Activate();Cursor.Position=form.PointToScreen(new Point(1,1));Pump(160);
   Func<Color> pixel=()=>{using(var bitmap=new Bitmap(button.Width,button.Height)){button.DrawToBitmap(bitmap,button.ClientRectangle);return bitmap.GetPixel(button.Width/2,4);}};
   var normal=pixel();var point=new Point(button.Width/2,button.Height/2);
   Cursor.Position=button.PointToScreen(point);Pump(220);
   var over=pixel();Check(normal!=over,"native hover changes action fill");
   IntPtr position=(IntPtr)((point.Y<<16)|point.X);
   SendMessage(button.Handle,0x201,(IntPtr)1,position);Pump(80);
   var down=pixel();Check(down!=over,"pressed action changes fill");
   SendMessage(button.Handle,0x202,IntPtr.Zero,position);Pump(80);
   Check((int)F(form,"active")==1,"release enters only selected page");
   Go(0);button.Enabled=false;Check(!button.CanSelect,"disabled button cannot activate");return;
  }
  if(stage=="new-rounded"){
   var navigation=(Button[])F(form,"nav");
   var actions=All(form).OfType<Button>().Where(b=>!navigation.Contains(b)).ToArray();
   Check(actions.Length>40&&actions.All(b=>b.GetType().Name=="RoundedButton"&&b.Region!=null),"all page action buttons use native rounded Buttons");
   Check(All(form).OfType<CheckBox>().All(c=>c.Region==null),"square checkboxes preserved");
   foreach(var size in new[]{new Size(1000,640),new Size(780,560)}){
    form.Size=size;Pump(70);var scan=Btn("一键扫描");var go=Btn("前往处理");
    Check(!scan.Region.IsVisible(0,0)&&scan.Region.IsVisible(scan.Width/2,scan.Height/2),"rounded boundary "+size.Width);
    Check(go.Region.IsVisible(go.Width/2+TextRenderer.MeasureText(go.Text,go.Font).Width/2-1,go.Height/2),"last caption glyph fits "+size.Width);
   }
   var enter=((CheckBox)((IDictionary)F(form,"cards"))[1]).Parent.Controls.OfType<Button>().Single();Check(enter.Focus()&&enter.Focused,"keyboard focus");
   SendMessage(enter.Handle,0x100,(IntPtr)Keys.Space,(IntPtr)1);SendMessage(enter.Handle,0x101,(IntPtr)Keys.Space,(IntPtr)0xC0000001L);Pump(130);Check((int)F(form,"active")==1,"space on focused action opens C results");
   var re=Btn("重新扫描");re.Focus();Save("圆角-C盘窄窗");
   Go(8);var disabled=All(form).OfType<Button>().First(b=>b.Visible&&!b.Enabled&&b.Region!=null);
   Check(!disabled.CanFocus,"disabled action excluded from keyboard focus");
   Go(0);form.Size=new Size(1000,640);Save("圆角-首页");return;
  }
  if(stage=="new-home"){foreach(var size in new[]{new Size(1000,640),new Size(780,560)}){form.Size=size;Pump(80);var button=Btn("前往处理");Check(button.ClientSize.Width>=TextRenderer.MeasureText(button.Text,button.Font).Width+4,"full home action fits at "+size.Width);Save("首页-"+size.Width);}form.Scale(new SizeF(1.5f,1.5f));form.Size=new Size(1180,840);Pump(100);var zoom=Btn("前往处理");Check(zoom.Width>=TextRenderer.MeasureText(zoom.Text,zoom.Font).Width+4,"enlarged home action fits");Save("首页-放大布局");return;}
  if(stage=="new-layout"){var rowButtons=new[]{"展开","立即搬家","立即压缩","预览卸载","停止并恢复","查看原因"};foreach(var size in new[]{new Size(780,560),new Size(1180,840)}){if(size.Width>1000)form.Scale(new SizeF(1.5f,1.5f));form.Size=size;Pump(75);foreach(var id in new[]{0,1,2,3,4,5,6,7,8,9,10,11}){Go(id);var panel=(Panel)F(Page(id),"Panel");Check(panel.ClientRectangle.Width>0&&panel.ClientRectangle.Height>0,"page content visible "+id+"/"+size.Width);if(id>=2&&id<=10){var grid=GridFor(id);var rect=grid.GetColumnDisplayRectangle(4,false);Check(grid.Height>=grid.ColumnHeadersHeight+25&&rect.Width>=TextRenderer.MeasureText(rowButtons.OrderByDescending(x=>x.Length).First(),grid.Font).Width,"action width and result viewport "+id+"/"+size.Width);}}}return;}
  if(stage=="new-large"){foreach(string n in new[]{"隔离压缩包.zip","隔离安装包.msi","隔离视频.mp4"})using(var f=File.Create(Path.Combine(sandbox,n)))f.SetLength(100L*1024*1024);
   StartPage(3,sandbox);var snapshot=F(Page(3),"Rows");Check(GridFor(3).Rows.Count==3,"three collapsed types");GridClick(3,FindRow(3,"压缩包"),4);GridClick(3,FindRow(3,"隔离压缩包"),0);GridClick(3,FindRow(3,"安装包"),4);Save("大文件-两个分类展开");
   GridClick(3,FindRow(3,"压缩包　"),4);Check(GridFor(3).Rows.Count==4,"collapsing one type keeps the other open");Go(0);Go(3);GridClick(3,FindRow(3,"压缩包　"),4);Check((bool)F(FindRow(3,"隔离压缩包").Tag,"Marked")&&ReferenceEquals(snapshot,F(Page(3),"Rows")),"same scan and checked file retained");
   var dest=Directory.CreateDirectory(Path.Combine(sandbox,"目标")).FullName;Call(form,"SetMoveDestination",dest);Btn("预览迁移").PerformClick();Check(ReviewText().Contains(dest)&&ReviewText().Contains("隔离压缩包")&&!ReviewText().Contains("隔离安装包"),"large-file preview source and selected destination");Btn("返回结果").PerformClick();return;}
  if(stage=="new-software"){StartPage(4,null);var lookup=(TextBox)F(Page(4),"Search");lookup.Text="Motrix";Pump(50);if(GridFor(4).Rows.Count>0){Save("软件搬家-同机图标");}lookup.Text="";var parent=Directory.CreateDirectory(Path.Combine(sandbox,"源")).FullName;var dest=Directory.CreateDirectory(Path.Combine(sandbox,"目标 中文")).FullName;string original=Path.GetFullPath(Path.Combine(distribution,"小杨电脑优化.exe"));
   var a=Path.Combine(parent,"隔离甲.exe");var b=Path.Combine(parent,"隔离乙.exe");File.Copy(original,a);File.Copy(original,b);Call(form,"AddPortable",a);Call(form,"AddPortable",b);if(distribution=="release-v2.3.5")Check(((Label)((IDictionary)F(form,"notes"))[4]).Text.Contains("源端已核 2 款"),"dashboard counts two verified portable files");((TextBox)F(Page(4),"Search")).Text="隔离";Call(form,"SetSoftwareFolder",dest);
   var missing=Path.Combine(sandbox,"不存在");try{Call(form,"SetSoftwareFolder",missing);throw new Exception("missing folder accepted");}catch(TargetInvocationException ex){Check(ex.InnerException is IOException,"missing folder rejected");}GridClick(4,FindRow(4,"隔离乙"),0);Save("软件搬家-目标与选择");GridClick(4,FindRow(4,"隔离甲"),4);Idle();string p=ReviewText();Check(p.Contains(Path.Combine(dest,"隔离甲.exe"))&&!p.Contains("隔离乙.exe"),"row scope and exact destination");Save("软件搬家-单行预览");Btn("返回结果").PerformClick();Check(File.Exists(a)&&File.Exists(b),"cancel preserves sources");
   Btn("预览勾选软件").PerformClick();Idle();Check(ReviewText().Contains("隔离乙.exe")&&!ReviewText().Contains("隔离甲.exe"),"batch uses only checked software");Btn("返回结果").PerformClick();
   File.Copy(original,Path.Combine(dest,"隔离乙.exe"));Btn("预览勾选软件").PerformClick();Idle();Check(!Btn("确认执行").Enabled&&ReviewText().Contains("不覆盖"),"existing destination blocked");Btn("返回结果").PerformClick();
   GridClick(4,FindRow(4,"隔离甲"),4);Idle();ApproveTest();Btn("确认执行").PerformClick();Idle();Check(!File.Exists(a)&&File.ReadAllBytes(Path.Combine(dest,"隔离甲.exe")).SequenceEqual(File.ReadAllBytes(original))&&File.Exists(b),"only requested portable copy moved and verified");
   if(Environment.GetEnvironmentVariable("XY_LAUNCH_MOVED")=="1"){
    string project=Directory.CreateDirectory(Path.Combine(sandbox,"原测试资料")).FullName,first=Path.Combine(project,"甲.txt"),second=Path.Combine(project,"乙.txt");File.WriteAllText(first,"portable project sample");File.Copy(first,second);
    var info=new System.Diagnostics.ProcessStartInfo(Path.Combine(dest,"隔离甲.exe"),"\""+project+"\""){UseShellExecute=false};
    using(var launched=System.Diagnostics.Process.Start(info)){IntPtr window=IntPtr.Zero;try{var w=System.Diagnostics.Stopwatch.StartNew();while(window==IntPtr.Zero&&w.Elapsed.TotalSeconds<10){Pump(40);window=UiProbe.Window(launched.Id,"小杨电脑优化");}Check(window!=IntPtr.Zero,"moved executable opened its own window");UiProbe.Click(window,"一键扫描");w.Restart();bool recognized=false;while(w.Elapsed.TotalSeconds<65){Pump(150);var labels=UiProbe.Labels(window);if(labels.Contains("立即处理")&&labels.Any(x=>x.Contains("1 个副本")&&x.Contains("1 组"))){recognized=true;break;}}Check(recognized&&File.ReadAllText(first)==File.ReadAllText(second),"moved process read original two-file corpus and identified exact duplicate group");}
    finally{if(window!=IntPtr.Zero)UiProbe.PostMessage(window,16,IntPtr.Zero,IntPtr.Zero);if(!launched.WaitForExit(5000)&&!launched.HasExited)launched.Kill();}}}
   Call(form,"SetSoftwareFolder",parent);GridClick(4,FindRow(4,"隔离甲"),4);Idle();ApproveTest();Btn("确认执行").PerformClick();Idle();Check(File.Exists(a)&&!File.Exists(Path.Combine(dest,"隔离甲.exe")),"portable copy restored using reverse destination");
   ((TextBox)F(Page(4),"Search")).Text="Windows 应用包";var package=GridFor(4).Rows.Cast<DataGridViewRow>().FirstOrDefault();if(package!=null){Call(form,"SetSoftwareFolder",Environment.GetFolderPath(Environment.SpecialFolder.Windows));GridClick(4,package,4);Idle();Check(!Btn("确认执行").Enabled&&ReviewText().Contains("同卷"),"Windows same-volume package is blocked");Btn("返回结果").PerformClick();Call(form,"SetSoftwareFolder",dest);GridClick(4,package,4);Idle();Check(!Btn("确认执行").Enabled&&ReviewText().Contains("未登记"),"non-registered application volume blocked");Btn("返回结果").PerformClick();}return;}
  if(stage=="new-compress"){var first=Path.Combine(sandbox,"隔离甲.txt");var second=Path.Combine(sandbox,"隔离乙.txt");File.WriteAllText(first,new string('A',1024*100));File.WriteAllText(second,new string('B',1024*100));StartPage(5,sandbox);GridClick(5,GridFor(5).Rows[0],4);Idle();Check(ReviewText().Contains(first)&&ReviewText().Contains(second),"software row previews files for its directory");Btn("返回结果").PerformClick();GridClick(5,GridFor(5).Rows[0],0);Btn("展开待压缩文件").PerformClick();Idle();GridClick(5,FindRow(5,"隔离乙"),0);Save("软件压缩-单行与批量");GridClick(5,FindRow(5,"隔离甲"),4);Idle();Check(ReviewText().Contains(first)&&!ReviewText().Contains(second),"single row excludes checked neighbour");Btn("返回结果").PerformClick();Check((File.GetAttributes(first)&FileAttributes.Compressed)==0,"cancel preserved NTFS attribute");GridClick(5,FindRow(5,"隔离甲"),4);Idle();ApproveTest();Btn("确认执行").PerformClick();Idle();Check((File.GetAttributes(first)&FileAttributes.Compressed)!=0&&(File.GetAttributes(second)&FileAttributes.Compressed)==0&&File.ReadAllText(first)==new string('A',1024*100),"NTFS compression and exact contents verified");Btn("压缩记录").PerformClick();Idle();Check(ReviewText().Contains(first)&&ReviewText().Contains("物理占用"),"scoped compression history shows actual allocation");Btn("返回结果").PerformClick();return;}
  if(stage=="new-cross-duplicates"){
   string token=Guid.NewGuid().ToString("N");string other=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"XY-Duplicate-QA-"+token);
   Check(Path.GetPathRoot(other)!=Path.GetPathRoot(sandbox),"two physical volume letters");
   Directory.CreateDirectory(other);var files=new System.Collections.Generic.List<string>();var folders=new System.Collections.Generic.List<string>();
   try{for(int i=0;i<192;i++){string a=Directory.CreateDirectory(Path.Combine(sandbox,i.ToString("D3"))).FullName,b=Directory.CreateDirectory(Path.Combine(other,i.ToString("D3"))).FullName;
    folders.Add(a);folders.Add(b);foreach(var f in new[]{Path.Combine(a,"同名.bin"),Path.Combine(b,(i%2==0?"同名":"异名")+".bin")}){File.WriteAllText(f,"fixture-"+token+i.ToString("D3"));files.Add(f);}}
    Set(Page(6),"Extra",other);Set(Page(6),"Prefer",sandbox);StartPage(6,sandbox);Btn("智能选择副本").PerformClick();var all=((IList)F(Page(6),"Rows")).Cast<object>().ToList();
    var marked=all.Where(f=>(bool)F(f,"Marked")).ToList();Check(marked.Count==192,"192 duplicate copies selected");Check(marked.All(f=>((string)F(f,"Path")).StartsWith(other+"\\")&&((string)F(F(f,"Plan"),"Other")).StartsWith(sandbox+"\\")),"all keepers on preferred drive and all copies on other drive");
    Btn("预览勾选项").PerformClick();Check(ReviewText().Contains("保留项"),"batch preview identifies retainers");Btn("返回结果").PerformClick();Check(files.All(File.Exists),"384 files remain after cancellation");
   }finally{foreach(var f in files)File.Delete(f);foreach(var d in folders)Directory.Delete(d,false);Directory.Delete(other,false);}
   return;
  }
  if(stage=="new-dupes"){File.WriteAllText(Path.Combine(sandbox,"原件.txt"),"fixture");File.WriteAllText(Path.Combine(sandbox,"副本.txt"),"fixture");StartPage(6,sandbox);Btn("展开 / 收起全部").PerformClick();Btn("智能选择副本").PerformClick();Save("重复-分组与选择");Btn("预览勾选项").PerformClick();Check(ReviewText().Contains("保留项")&&ReviewText().Contains("副本"),"duplicate preview names keeper");Btn("返回结果").PerformClick();Check(Directory.GetFiles(sandbox).Length==2,"both copies retained on cancel");return;}
  if(stage=="new-uninstall"){StartPage(8,null);var grid=GridFor(8);Check(grid.Rows.Count>1,"installed inventory populated");((TextBox)F(Page(8),"Search")).Text="Google Chrome";Pump(70);if(grid.Rows.Count>0)Save("卸载-行按钮");((TextBox)F(Page(8),"Search")).Text="";GridClick(8,grid.Rows[1],0);var name=(string)F(grid.Rows[0].Tag,"Name");GridClick(8,grid.Rows[0],4);Check(ReviewText().Contains(name),"row uninstall preview");Btn("返回结果").PerformClick();((TextBox)F(Page(8),"Search")).Text="无此专用条目098765";Check(!Btn("预览卸载").Enabled&&grid.Rows.Count==0,"no uninstall from empty filter");Save("卸载-空筛选");return;}
  if(stage=="new-wx"||stage=="new-qq"){bool wx=stage=="new-wx";foreach(var account in wx?new[]{"wxid_aaa","wxid_bbb"}:new[]{"10001","10002"}){var store=Directory.CreateDirectory(Path.Combine(sandbox,wx?"xwechat_files":"Tencent Files",account,wx?@"msg\file":"FileRecv")).FullName;File.WriteAllText(Path.Combine(store,account.EndsWith("a")||account.EndsWith("1")?"隔离甲.txt":"隔离乙.txt"),"sample");}
   Set(Page(2),"Scope",sandbox);int id=wx?21:22;Only(id);Btn("一键扫描").PerformClick();Idle();Go(2);Btn(wx?"微信专清":"QQ 专清").PerformClick();var combo=(ComboBox)F(form,"chatAccount");Check(combo.Items.Count==2,"two accounts discovered");GridClick(2,GridFor(2).Rows[0],4);GridClick(2,GridFor(2).Rows[0],0);var a=(string)F(GridFor(2).Rows[1].Tag,"Name");Btn("预览勾选项").PerformClick();Check(ReviewText().Contains(a),"group checkbox leads to scoped preview");Btn("返回结果").PerformClick();combo.SelectedIndex=1;Pump(50);Check(!Btn("预览勾选项").Enabled,"second account starts unselected");GridClick(2,GridFor(2).Rows[0],0);Btn("预览勾选项").PerformClick();Check(!ReviewText().Contains(a),"no first-account selection leaked");Btn("返回结果").PerformClick();Save(wx?"微信-分组":"QQ-分组");Btn("重新扫描").PerformClick();Idle();var restored=((IList)F(Page(2),"Rows")).Cast<object>().Where(o=>(bool)F(o,"Marked")).Count();Check(restored==2,"rescan preserves both individual account selections");return;}
  if(stage=="new-privacy"){string file=Path.Combine(sandbox,"隔离记录.lnk");File.WriteAllText(file,"fixture");string dir=Directory.CreateDirectory(Path.Combine(sandbox,@"Google\Chrome\User Data\Default")).FullName;MakeHistory(Path.Combine(dir,"History"));StartPage(7,sandbox);var browser=FindRow(7,"浏览器隐私");Check(Convert.ToString(browser.Cells[3].Value)=="3 条","actual SQLite counts without reading browsing content");GridClick(7,browser,4);GridClick(7,FindRow(7,"Google Chrome"),0);Check(!Btn("预览勾选项").Enabled,"read-only counts cannot enter processing");GridClick(7,FindRow(7,"访问记录"),0);Save("隐私-分组条数");Btn("预览勾选项").PerformClick();Check(ReviewText().Contains(file)&&!ReviewText().Contains("History"),"only disposable shortcut in preview");Btn("返回结果").PerformClick();return;}
  if(stage=="new-popup"){string name="小杨测试窗口-"+Guid.NewGuid().ToString("N").Substring(0,5);var pi=new System.Diagnostics.ProcessStartInfo(typeof(PageProbe).Assembly.Location,"--view "+name){UseShellExecute=false,CreateNoWindow=true};using(var helper=System.Diagnostics.Process.Start(pi)){try{for(int j=0;j<120&&FindWindow(null,name)==IntPtr.Zero;j++)Pump(50);var handle=FindWindow(null,name);Check(handle!=IntPtr.Zero,"dedicated popup created");StartPage(9,null);((TextBox)F(Page(9),"Search")).Text=name;GridClick(9,GridFor(9).Rows[0],4);var row=FindRow(9,name);ApproveTest();GridClick(9,row,4);Idle();for(int j=0;j<110&&IsWindowVisible(handle);j++)Pump(40);Check(!IsWindowVisible(handle),"only test popup hidden");Btn("重新扫描").PerformClick();Idle();GridClick(9,GridFor(9).Rows[0],4);row=FindRow(9,name);Check(!Convert.ToString(row.Cells[3].Value).StartsWith("0"),"actual hit counted");Save("弹窗-已启用规则");GridClick(9,row,4);Idle();Check(IsWindowVisible(handle),"one rule stopped and window restored");}finally{if(!helper.HasExited){helper.CloseMainWindow();if(!helper.WaitForExit(2000))helper.Kill();}}}return;}
  throw new Exception("unknown "+stage);
 }
}
