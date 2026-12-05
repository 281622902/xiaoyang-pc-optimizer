using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;

namespace DiskKeeper {
partial class Desktop {
 sealed class HomeResult {
  public string State,Text,Note;
  public List<Finding> Rows=new List<Finding>();
 }
 readonly Dictionary<int,HomeResult> snapshots=new Dictionary<int,HomeResult>();
 readonly Dictionary<int,DateTime> finished=new Dictionary<int,DateTime>();
 volatile string currentModule,scanCount;readonly System.Diagnostics.Stopwatch scanElapsed=new System.Diagnostics.Stopwatch();bool batchActive;int unreadable; System.Windows.Forms.Button startProcessing;
 void CommitVolume(List<Finding> rows){inventory=pendingInventory;pendingInventory=null;pageSpace=pendingPage;binSpace=pendingBin;RestoreChoices(rows);cleanScanned=true;}
 HashSet<Tuple<string,string,long,long,string,string,string>> previousFileMarks;
 static Tuple<string,string,long,long,string,string,string> FileMark(Finding f){
  if(f.File==null&&f.Plan==null)return null;
  return Tuple.Create(f.Path,f.Category,f.Size,f.File==null?f.Plan.Stamp:f.File.Stamp,f.Account,f.Plan==null?null:f.Plan.ExpectedIdentity,f.Plan==null?null:f.Plan.Other);
 }
 void SaveFileMarks(){
  previousFileMarks=new HashSet<Tuple<string,string,long,long,string,string,string>>(new[]{2,3,6,7}.SelectMany(i=>pages[i].Rows).Where(f=>f.Marked).Select(FileMark).Where(k=>k!=null));
 }
 void ApplyFileMarks(int page,List<Finding> rows){
  if(previousFileMarks==null||!(page==2||page==3||page==6||page==7))return;
  foreach(var f in rows)if(CanMarkRow(page,f)&&previousFileMarks.Contains(FileMark(f)))f.Marked=true;
 }
 void StartHomeSelection(){
  if(job!=null)return;
  int[] selected=cards.Where(x=>x.Value.Checked).Select(x=>x.Key).ToArray();
  if(selected.Length==0){headline.Text="请先勾选扫描项目；上次结果保留";return;}
  SaveFileMarks();startProcessing.Visible=false;cleanScanned=false;overviewShown=true;while(tileOverview.Controls.Count>0)tileOverview.Controls[0].Dispose();cleanDiskLabel.Text="";buildingTree=true;cleanTree.Nodes.Clear();buildingTree=false;section=null;cleanInfo.Hide();
  foreach(int page in cards.Keys.Select(Module).Where(x=>x!=11).Distinct()){var v=pages[page];foreach(System.Windows.Forms.Control c in v.Panel.Controls.Cast<System.Windows.Forms.Control>().Where(c=>c.Name=="Review").ToList())c.Dispose();v.Search.Clear();Results(page,new List<Finding>());v.Summary.Text="本次未完成扫描";v.Detail.Text=selected.Any(id=>Module(id)==page)?"等待扫描":"本次未勾选，可按需单独扫描。";}
  HomeScan(selected);
 }
 void InvalidateSnapshot(int page){
  if(batchActive)return;bool changed=false;
  foreach(int id in cards.Keys.Where(x=>Module(x)==page)){HomeResult r;if(!snapshots.TryGetValue(id,out r))continue;
   snapshots.Remove(id);finished.Remove(id);notes[id].Text="明细已更新 · 可重新扫描";changed=true;}
  if(changed)UpdateOverview("上次扫描，部分明细已更新");
 }
 IEnumerable<Entry> ScannedFiles(Entry root,CancellationToken ct){
  ct.ThrowIfCancellationRequested();if(root.Note!=null){if(!root.Note.Contains("链接"))unreadable++;}else if(!root.Folder)yield return root;
  if(root.Children!=null)foreach(var child in root.Children)foreach(var file in ScannedFiles(child,ct))yield return file;
 }
 static int Module(int id){return id==21||id==22?2:id;}
 static bool Recyclable(int id){return id==1||id==7||id==21||id==22;}
 static List<Finding> UniqueFiles(IEnumerable<Finding> rows){
  return rows.GroupBy(f=>Path.GetFullPath(f.Path),StringComparer.OrdinalIgnoreCase).Select(g=>g.First()).ToList();
 }
 long DiscoveredSize(){return inventory==null?0:inventory.PageBytes+inventory.BinBytes+inventory.Buckets.Values.Where(b=>b.Origin.Measured).Sum(b=>b.FoundBytes);}
 string CardText(int id,List<Finding> rows){
  int count=rows.Count;long bytes=rows.Where(r=>r.Size>=0).Sum(r=>r.Size);
  if(id==1)return "扫描发现 "+Core.Bytes(DiscoveredSize())+"　·　可处理 "+count+" 项\n已选可清理 "+Core.Bytes(rows.Where(f=>f.Marked).Sum(f=>f.Size));
  if(id==22&&rows.Any(f=>f.Plan==null))return "发现 "+count+" 项 · "+Core.Bytes(bytes)+"\n只读 "+rows.Count(f=>f.Plan==null)+" 项";
  if(id==7)return "已读 "+PrivacyCount(rows)+" 条 · "+rows.Count(r=>r.Plan!=null)+" 个可回收快捷方式"+(rows.Any(f=>f.Value is BrowserCounts&&!((BrowserCounts)f.Value).Measured)?" · 部分未读":"");if(Recyclable(id))return (id==1?"可清理 ":id==7?"访问记录 ":"附件候选 ")+count+" 项 · "+Core.Bytes(bytes);
  if(id==3){var ready=rows.Where(f=>f.SourceChecked).ToList();return "源端通过 "+ready.Count+" 个 · "+Core.Bytes(ready.Sum(f=>f.Size))+"\n待核 "+(count-ready.Count)+" 个 · 目标盘待选";}
  if(id==5){long files=rows.Sum(r=>((CompressionGroup)r.Value).Count);
   return count+" 个目录 · "+files+" 个文件 · "+Core.Bytes(bytes)+(count>0?"\n"+rows.OrderByDescending(r=>r.Size).First().Name:"");}
  if(id==9)return  "已识别 QQ 窗口 "+rows.Count(r=>r.Category=="QQ 窗口候选")+" 项\n可手选 "+rows.Count(r=>r.Category=="可指定窗口")+" 个 · 已设 "+rows.Count(r=>r.Category=="已启用规则")+" 条";
  if(id==6)return count+" 个副本 · "+rows.Where(f=>f.Plan!=null).Select(f=>f.Plan.Other).Distinct(StringComparer.OrdinalIgnoreCase).Count()+" 组";
  if(id==11)return count+" 条已有记录";if(id==8)return count+" 款登记软件";if(id==4){
   if(count==0)return "没有登记的软件候选";
   var portable=rows.Where(r=>r.Category==PortableKind).ToList();
   return "源端已核 "+portable.Count+" 款 · "+Core.Bytes(portable.Sum(r=>r.Size))+"\n"+(count-portable.Count)+" 款资格待核实 · "+rows.Count(r=>r.Size<0)+" 款大小未知";
  }
  return count+" 项";
 }
 void UpdateOverview(string prefix){UpdateBadges();
  var rows=UniqueFiles(snapshots.Where(x=>Recyclable(x.Key)&&finished.ContainsKey(x.Key)).SelectMany(x=>x.Value.Rows).Where(f=>f.Plan!=null));
  bool has=snapshots.Any(x=>Recyclable(x.Key)&&finished.ContainsKey(x.Key));
  headline.Text=prefix+(has?"  ·  可选回收合计 "+rows.Count+" 项 / "+Core.Bytes(rows.Sum(r=>r.Size))+"（按路径去重）":"");
 }
 void OpenCard(int id){
  int page=Module(id);Go(page);if(page==2){SelectChat(id==22?"QQ":"微信");return;}HomeResult r;if(!snapshots.TryGetValue(id,out r))return;
  if(page==11)return;var v=pages[page];
  v.Summary.Text=r.State+" · "+r.Text.Replace("\n","  ");if(page!=1||section==null)v.Detail.Text=String.IsNullOrEmpty(r.Note)?Hints[page]:r.Note;
  if(page==1&&cleanScanned){RefreshMarks();if(overviewShown)Overview();}
 }
 void HomeScan(int[] ids){
  snapshots.Clear();finished.Clear();foreach(var pair in cards){
   bool selected=ids.Contains(pair.Key);var r=new HomeResult{State=selected?"等待扫描":"未勾选",Text=selected?"等待扫描":"本次未勾选"};
   snapshots[pair.Key]=r;notes[pair.Key].Text=r.Text;pair.Value.Enabled=false;
  }
  previousResult="";appInventory=null;currentModule=null;scanCount="";scanElapsed.Restart();batchActive=true;UpdateOverview("正在扫描");
  Run(ct=>{bool cancelled=false;try{
   foreach(int id in ids){ct.ThrowIfCancellationRequested();var r=snapshots[id];UI(()=>{ct.ThrowIfCancellationRequested();currentModule="正在扫描 "+(Array.IndexOf(ids,id)+1)+"/"+ids.Length+" · "+cards[id].Text;scanCount="";r.State="扫描中";notes[id].Text="检测中…";headline.Text=currentModule;ShowScanningPage(id,Array.IndexOf(ids,id),ids.Length);UpdateBadges();});unreadable=0;
    try{List<Finding> rows;int page=Module(id);
     if(id==11)rows=ReadRoundHistory(ct);else if(id==5)rows=CompressionResults(Scope(5),ct);
     else rows=ScanPage(page,ct,new[]{id});
     ct.ThrowIfCancellationRequested();if(Recyclable(id)||id==3)rows=UniqueFiles(rows);
     int skipped=unreadable;UI(()=>{ct.ThrowIfCancellationRequested();if(id==1)CommitVolume(rows);ApplyFileMarks(page,rows);r.Rows=rows;r.State=skipped==0?"扫描完成":"部分可读";r.Text=CardText(id,rows);
      r.Note=skipped>0?"有 "+skipped+" 处不可读取，仅汇总已读取的结果。":(page==11?"本机已有操作记录":Hints[page]);
      if(id==4)r.Note+=" 登记大小仅供参考，未计入可迁空间。";
      if(id==5)r.Note+=" 容量按未压缩候选文件的逻辑大小计算，未预测节省量。";
      CompleteStep(Array.IndexOf(ids,id),cards[id].Text,r.Text);finished[id]=DateTime.Now;notes[id].ForeColor=System.Drawing.Color.FromArgb(170,45,50);notes[id].Text=(skipped>0?"部分可读 · ":"")+r.Text;UpdateOverview("扫描中");
      if(page==11)DisplayHistory(rows);else if(page==2){var combined=snapshots.Where(x=>Module(x.Key)==2&&finished.ContainsKey(x.Key)).SelectMany(x=>x.Value.Rows);Results(page,UniqueFiles(combined));}else Results(page,rows);
     });
    }catch(OperationCanceledException){throw;}catch(Exception ex){UI(()=>{CompleteStep(Array.IndexOf(ids,id),cards[id].Text,"不可用");r.State="不可用";r.Text="不可用";r.Note=ex.Message;notes[id].Text="不可用 · "+ex.Message;Record(Titles[Module(id)]+"："+ex.Message);});}
   }
  }catch(OperationCanceledException){cancelled=true;throw;}finally{UI(()=>{foreach(var id in ids){var r=snapshots[id];if(r.State=="等待扫描"||r.State=="扫描中"){r.Text=r.State="已取消";notes[id].Text=r.Text;}}
    ring.StopSpin();scanPanel.Hide();if(!cancelled&&!closeAfterJob)Go(0);foreach(var c in cards.Values)c.Enabled=true;scanElapsed.Stop();currentModule=null;batchActive=false;homeScanButton.Text="重新扫描";if(cancelled&&active!=0&&active!=11){pages[active].Summary.Text="本次扫描已取消";pages[active].Detail.Text="可返回首页重新扫描。已经完成的模块可从左栏查看。";}startProcessing.Visible=finished.Count>0||!cancelled;UpdateOverview((cancelled?"本次已取消，已完成项保留":snapshots.Values.Any(r=>r.State=="不可用"||r.State=="部分可读")?"扫描结束，部分项目不可用":"扫描完成")+" · "+scanElapsed.Elapsed.TotalSeconds.ToString("0.0")+" 秒");
   });}},true);
 }
}
}







