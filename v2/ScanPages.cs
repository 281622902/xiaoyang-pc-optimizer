using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using Microsoft.Win32;
using System.Windows.Forms;
namespace DiskKeeper {
partial class Desktop {
 string Scope(int i){return pages[i].Scope??initial;}
 void ScopeButton(int i,string label){Tool(i,label,()=>{string p=Pick(label);if(p!=null){pages[i].Scope=p;pages[i].Summary.Text="下次扫描："+p;}});}
 void Tool(int i,string text,Action fn){pages[i].Tools.Controls.Add(Act(text,fn));}
 void PageTools(int i,WorkspacePage page){
  if(i==3||i==4)Tool(i,"搬家记录",()=>OperationHistory(i,"搬家记录","归档","迁移任务","已核实位置"));if(i==5)Tool(i,"压缩记录",()=>OperationHistory(i,"压缩记录","完成 压缩"));if(i==9)Tool(i,"拦截记录",()=>OperationHistory(i,"拦截记录","隐藏已指定窗口","窗口规则"));
  if(i==1||i==3||i==5||i==6)ScopeButton(i,"选择扫描范围");

  if(i==3){var by=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=102,AccessibleName="归档方式"};by.Items.AddRange(new[]{"按文件类型","按修改年月"});by.SelectedIndex=0;by.SelectedIndexChanged+=(s,e)=>archiveByMonth=by.SelectedIndex==1;page.Tools.Controls.Add(by);Tool(i,"个人文件归档",()=>{var p=Pick("选择个人源目录");if(p!=null){pages[3].Scope=p;ScanMany(new[]{30});}});Tool(i,"恢复任务",Recover);}
  if(i==6){Tool(i,"展开 / 收起全部",()=>{var keys=page.Rows.Select(f=>"6|"+f.Category).Distinct().ToList();bool expand=keys.Any(k=>!openTypes.Contains(k));foreach(var k in keys){if(expand)openTypes.Add(k);else openTypes.Remove(k);}Render(page);});Tool(i,"智能选择副本",()=>{foreach(var f in page.Rows)f.Marked=f.Plan!=null&&f.Plan.Kind=="副本"&&!String.Equals(f.Path,f.Plan.Other,StringComparison.OrdinalIgnoreCase);Render(page);});Tool(i,"添加另一目录",()=>{var p=Pick("选择另一磁盘或目录");if(p!=null){page.Extra=p;page.Summary.Text="已添加："+p;}});Tool(i,"优先保留目录",()=>{var p=Pick("优先保留此目录的文件");if(p!=null){page.Prefer=p;page.Summary.Text="优先保留："+p;}});}
  if(i==4){Tool(i,"恢复便携迁移",()=>{Go(3);Recover();});Tool(i,"预览勾选软件",()=>PreviewSoftware(page.Rows.Where(r=>r.Marked).ToList()));Tool(i,"添加便携副本",PickPortable);Tool(i,"厂商 / 重装入口",()=>AppRoute(i));}
  if(i==5)Tool(i,"压缩勾选项",()=>PreviewCompression(page.Rows.Where(r=>r.Marked).ToList()));
  if(i==5)Tool(i,"展开待压缩文件",()=>CompressFiles(false));
  if(i==5)Tool(i,"选择普通文件",()=>CompressFiles(true));
  if(i==7){Tool(i,"Edge 清理设置 ↗",()=>ExternalBrowser("msedge.exe","edge://settings/clearBrowserData"));Tool(i,"Chrome 清理设置 ↗",()=>ExternalBrowser("chrome.exe","chrome://settings/clearBrowserData"));}
  if(i==8)Tool(i,"预览卸载",Uninstall);
  if(i==9){Tool(i,"QQ 标题规则",()=>{if(blockers.ConfigureQQ(this))ScanMany(new[]{9});});Tool(i,"拦截勾选窗口",EnableRules);Tool(i,"停止并恢复",()=>{blockers.Restore();ScanMany(new[]{9});});}
  if(i==10){Tool(i,"启用所选项",()=>ToggleStartup(true));Tool(i,"禁用所选项",()=>ToggleStartup(false));Tool(i,"所选项详情",()=>{var row=Selected(10);if(row!=null)ShowStartupFacts(row);});}
  if(new[]{5,6,7}.Contains(i)){Tool(i,"文件归属",()=>{var f=Selected(i);if(f!=null&&File.Exists(f.Path))ShowEvidence(f.Path);});if(i!=2&&i!=5)Tool(i,i==3?"预览迁移":"预览勾选项",()=>Prepare(i));}
 }
 void ScanMany(int[] ids){
  if(job!=null)return;
  if(active==0){StartHomeSelection();return;}
  if(ids[0]==2){RefreshChats();return;}SaveFileMarks();int key=ids[0], page=key==30?3:key;int[] linked=key==2?new[]{ChatId}:new[]{page};
  foreach(int id in linked){if(notes.ContainsKey(id)){finished.Remove(id);snapshots[id]=new HomeResult{State="扫描中",Text="重新扫描中"};notes[id].Text="重新扫描中";}}
  UpdateOverview("正在重新扫描");int displayId=linked[0];previousResult="";scanCount="";scanElapsed.Restart();currentModule="正在重新扫描 · "+cards[displayId].Text;ShowScanningPage(displayId,0,1);
  Run(ct=>{try{unreadable=0;var found=ScanPage(key,ct,key==2?linked:ids);ct.ThrowIfCancellationRequested();UI(()=>{
    ct.ThrowIfCancellationRequested();if(page==1)CommitVolume(found);ApplyFileMarks(page,found);if(page==2){string prefix=linked[0]==21?"微信 · ":"QQ · ";Results(2,pages[2].Rows.Where(f=>!f.Category.StartsWith(prefix)).Concat(found).ToList());}else Results(page,found);
    foreach(int id in linked){if(!notes.ContainsKey(id))continue;var rows=key==2?found.Where(x=>x.Category.StartsWith(id==21?"微信":"QQ")).ToList():found;
     var r=snapshots[id];r.Rows=rows;r.State=unreadable==0?"扫描完成":"部分可读";r.Text=CardText(id,rows);r.Note=Hints[page];finished[id]=DateTime.Now;notes[id].Text=r.Text;}
    UpdateOverview("本轮结果已更新");if(page==1)RefreshMarks();if(page==2)SyncStatus(2);
   });}catch(Exception ex){UI(()=>{foreach(int id in linked.Where(notes.ContainsKey)){var r=snapshots[id];r.State=r.Text=ex is OperationCanceledException?"已取消":"不可用";r.Note=ex.Message;notes[id].Text=r.State;}UpdateOverview("重扫未完成");pages[page].Summary.Text="重扫未完成，保留上次明细";});throw;}finally{UI(()=>{ring.StopSpin();scanPanel.Hide();scanElapsed.Stop();currentModule=null;});}},true);
 }
 string[] FileScopes(string custom,string single,string extra){
  var primary=custom!=null?new[]{custom}:batchActive?new[]{@"C:\",@"D:\"}:new[]{single};
  var requested=primary.Concat(new[]{extra}).Where(p=>!String.IsNullOrEmpty(p)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();var ready=requested.Where(Directory.Exists).ToArray();unreadable+=requested.Length-ready.Length;if(ready.Length==0)throw new IOException("所选扫描目录均离线或不可读取。");return ready;
 }
 List<Finding> ScanPage(int key,CancellationToken ct,int[] ids){
  var result=new List<Finding>();int i=key==30?3:key;string root=Scope(i);if(i==5)return CompressionResults(root,ct);
  if(i==4||i==8){foreach(var a in AppsForScan()){ct.ThrowIfCancellationRequested();string capability=String.IsNullOrEmpty(a.Location)?"未登记安装目录":"已登记安装目录";if(i==5&&!Directory.Exists(a.Location))continue;
    result.Add(new Finding{Name=a.Name,Category=i==4?(a.Name=="Steam"?"厂商入口":"传统软件"):capability,Size=a.Estimated,Path=a.Location,Value=a,Detail="登记日期："+(a.Date??"未知")+" · 大小为登记估算值 · "+(a.Publisher??"发布者未知")+" · "+capability+"。"+(i==4?"传统安装路径不能证明可直接移动；系统包单独核验。":i==8?"预览会核对 Windows Installer 标识或当前用户的独立卸载程序。其余项目转到 Windows 已安装应用。":"展开后逐文件检查 NTFS 压缩条件。")});}if(i==4){try{foreach(string line in Lines(WinPS("Get-AppxPackage | Where-Object {!$_.NonRemovable -and !$_.IsFramework -and !$_.IsResourcePackage -and !$_.IsDevelopmentMode} | ForEach-Object {$_.PackageFullName+'|'+$_.InstallLocation}",ct:ct))){var pair=line.Split('|');if(pair.Length==2)result.Add(new Finding{Name=pair[0],Category="Windows 应用包",Path=pair[1],Detail="系统登记包，点击 Windows 包移动选择应用卷；最终支持条件由 Windows 核验。"});}}catch(OperationCanceledException){throw;}catch(Exception ex){unreadable++;Record("应用包查询不可用："+ex.Message);}}return result;}
  if(i==9){var enabled=(PopupRules.Item[])Invoke(new Func<PopupRules.Item[]>(blockers.Active));result.AddRange(enabled.Select(w=>new Finding{Name=w.Title,Category="已启用规则",Path=w.Exe,Value=w,Detail="本次已隐藏 "+w.Hits+" 次，可单独停用并恢复窗口。"}));result.AddRange(PopupRules.Windows().Where(w=>!enabled.Any(x=>PopupRules.Matches(x,w))).Select(w=>new Finding{Name=w.Title,Category=PopupRules.Recognized(w)?"QQ 窗口候选":"可指定窗口",Path=w.Exe,Value=w,Detail="匹配程序、标题和窗口类。只有确认后才启用隐藏规则。"}));return result;}
  if(i==10)return StartupInventory(ct);
  if(i==6){var scopes=FileScopes(root,@"C:\",pages[i].Extra);actualDuplicateScope=String.Join("、",scopes);var entries=new List<Entry>();foreach(var folder in scopes)entries.AddRange(ReadFiles(folder,ct,true));
    SetStage("内容核对","按大小筛选，再逐块核验");int skipped=0;Action<string> warn=msg=>{if(Interlocked.Increment(ref skipped)<=3)Record(msg);};var duplicateRows=Core.Duplicates(entries,pages[i].Prefer,ct,warn,n=>{scanCount="已筛选 "+n.ToString("N0")+" 个同尺寸文件";SetStage("内容核对",scanCount);}).Select(p=>new Finding{Name=Path.GetFileName(p.Source),Category=Group(p.Source),Size=p.Size,Path=p.Source,Plan=p,Detail="内容与保留项逐字节相同。保留："+p.Other}).ToList();unreadable+=skipped;return duplicateRows;}
  if(i==2)return ScanChat(ids[0],ct);
  if(i==3){foreach(var folder in FileScopes(root,Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),null))foreach(var e in ReadFiles(folder,ct,true)){
   if(key!=30&&e.Size<100L*1024*1024)continue;var r=new Finding{Name=Path.GetFileName(e.Path),Category=Group(e.Path),Size=e.Size,Path=e.Path,File=e,Detail="目标卷及余量待核实。"};
   if(key!=30){try{FileStreams.PlainData(e.Path);using(var verify=File.OpenRead(e.Path)){r.SourceChecked=verify.Length==e.Size;}r.Detail="已核验源文件可读及数据流；目标卷、余量及删除权限须执行前核对。";}
    catch(IOException ex){r.Detail="源资格待核实："+ex.Message;}catch(UnauthorizedAccessException){r.Detail="源读取权限不足。";}}
   result.Add(r);}return result;}
  if(i==7){foreach(var e in ReadFiles(root??Environment.GetFolderPath(Environment.SpecialFolder.Recent),ct).Where(f=>Path.GetExtension(f.Path).Equals(".lnk",StringComparison.OrdinalIgnoreCase)))result.Add(FileRow(e,"访问记录","回收最近访问快捷方式，指向的文件保留。"));string recent=root??Environment.GetFolderPath(Environment.SpecialFolder.Recent);foreach(string sub in new[]{"AutomaticDestinations","CustomDestinations"}){string dir=Path.Combine(recent,sub);if(Directory.Exists(dir))foreach(var e in ReadFiles(dir,ct).Where(f=>f.Path.EndsWith("Destinations-ms",StringComparison.OrdinalIgnoreCase)))result.Add(new Finding{Name=Path.GetFileName(e.Path),Path=e.Path,Category="跳转列表",Size=e.Size,Detail="应用跳转列表文件，按文件计数；可能包含固定项目，仅供查看。"});}result.AddRange(BrowserHistoryRows(root,ct));return result;}
  var clean=ScanVolume(root,ct);ReadSystemSpace(ct);return clean;
 }
 IEnumerable<Entry> ReadFiles(string p,CancellationToken ct,bool excludeProtected=false){
  Core.Safe(p);if(excludeProtected&&Protected(p))yield break;if(File.Exists(p)){var single=new FileInfo(p);yield return new Entry{Path=single.FullName,Size=single.Length,Stamp=single.LastWriteTimeUtc.Ticks};yield break;}
  var stack=new Stack<string>();stack.Push(p);int dirsRead=0;
  var roots=new HashSet<string>(ProtectedRoots.Select(Normal),StringComparer.OrdinalIgnoreCase);
  string volume=Path.GetPathRoot(p);roots.Add(Path.Combine(volume,"$Recycle.Bin"));roots.Add(Path.Combine(volume,"System Volume Information"));
  if(excludeProtected&&roots.Any(r=>Core.Under(p,r)))yield break;
  while(stack.Count>0){
   ct.ThrowIfCancellationRequested();string dir=stack.Pop();if((++dirsRead%128)==0){scanCount="已枚举 "+dirsRead.ToString("N0")+" 个目录";SetStage("枚举文件",scanCount);}progress="正在枚举文件目录";
   IEnumerator<FileSystemInfo> items=null;
   try{items=new DirectoryInfo(dir).EnumerateFileSystemInfos().GetEnumerator();}
   catch(IOException){if(dir==p)throw;unreadable++;}catch(UnauthorizedAccessException){if(dir==p)throw;unreadable++;}
   if(items==null)continue;
   using(items){while(true){
    ct.ThrowIfCancellationRequested();Entry entry=null;
    try{if(!items.MoveNext())break;}catch(IOException){if(dir==p)throw;unreadable++;break;}catch(UnauthorizedAccessException){if(dir==p)throw;unreadable++;break;}
    try{var item=items.Current;var attr=item.Attributes;if((attr&(FileAttributes.Offline|FileAttributes.ReparsePoint))!=0)continue;
     if((attr&FileAttributes.Directory)!=0){if(!excludeProtected||!roots.Contains(item.FullName.TrimEnd((char)92)))stack.Push(item.FullName);continue;}
     if(excludeProtected&&(attr&FileAttributes.System)!=0)continue;
     var file=(FileInfo)item;entry=new Entry{Path=file.FullName,Size=file.Length,Stamp=file.LastWriteTimeUtc.Ticks};
    }catch(IOException){unreadable++;}catch(UnauthorizedAccessException){unreadable++;}
    if(entry!=null)yield return entry;
   }}
  }
 }
 static Finding FileRow(Entry e,string kind,string reason){return new Finding{Name=Path.GetFileName(e.Path),Category=kind,Size=e.Size,Path=e.Path,File=e,Detail=reason,Plan=new Plan{Source=e.Path,Size=e.Size,Stamp=e.Stamp,Kind=kind,Other=reason}};}
 static string Group(string p){var ext=Path.GetExtension(p).ToLowerInvariant();foreach(var pair in new[]{new[]{"图片",".jpg .jpeg .png .gif .bmp .webp .heic"},new[]{"视频",".mp4 .mkv .avi .mov .wmv"},new[]{"音频",".wav .mp3 .amr .ogg .flac .m4a"},new[]{"文档",".pdf .doc .docx .xls .xlsx .txt .ppt .pptx"},new[]{"压缩包",".zip .7z .rar .tar .gz"},new[]{"安装包",".msi .exe .msix"}})if(pair[1].Split(' ').Contains(ext))return pair[0];return "其他";}
 static IEnumerable<string> ProtectedRoots{get{return new[]{Environment.GetFolderPath(Environment.SpecialFolder.Windows),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),AppDomain.CurrentDomain.BaseDirectory}.Where(x=>!String.IsNullOrEmpty(x));}}
 static bool Protected(string p){return ProtectedRoots.Any(x=>Core.Under(p,x));}
 void External(string msg,string target){Process.Start(target);progress=msg;if(active>0&&active<11)pages[active].Detail.Text=msg;}
 void ExternalBrowser(string exe,string uri){foreach(var hive in new[]{Registry.CurrentUser,Registry.LocalMachine})using(var key=hive.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\App Paths\"+exe)){if(key==null)continue;string path=(key.GetValue("") as string??"").Trim('"');if(File.Exists(path)){string app=exe=="msedge.exe"?"Edge":"Chrome";string hint="如果浏览器只显示新标签页，请在 "+app+" 窗口按 Ctrl+Shift+Delete 打开清除浏览数据选项。";Process.Start(path,uri);pages[7].Detail.Text=hint+" 浏览器会让你选择时间范围和处理内容。";progress="已向 "+app+" 发送设置页请求";return;}}MessageBox.Show("未识别已登记的浏览器");}
 void EnableRules(){var wins=pages[9].Rows.Where(f=>f.Marked&&f.Category!="已启用规则"&&f.Value is PopupRules.Item).Select(f=>(PopupRules.Item)f.Value).ToList();if(wins.Count>0&&Confirm("本次运行期间隐藏选中的 "+wins.Count+" 个匹配窗口？可用停止并恢复撤销。")){foreach(var w in wins)blockers.Enable(w);ScanMany(new[]{9});}}
 void AppRoute(int i){var f=Selected(i);if(f==null){progress="请先选中软件";return;}if(f.Name=="Steam")External("将打开 Steam 存储管理","steam://open/storage");else External("未确认 "+f.Name+" 支持直接移动。请先备份配置、项目和许可证，再到 Windows 已安装应用核对重装方式","ms-settings:appsfeatures");}
}
}
