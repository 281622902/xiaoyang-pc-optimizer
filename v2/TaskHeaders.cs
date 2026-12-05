using System;
using System.Linq;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
namespace DiskKeeper {
partial class Desktop {
 readonly Label[] taskTotals=new Label[9];readonly Button[] moveNow=new Button[9];
 void MakeTaskHeader(int page,TableLayoutPanel layout,Control old,WorkspacePage v){
  layout.Controls.Remove(old);old.Dispose();var head=Grid(2,1);head.AutoSize=true;head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));head.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));layout.Controls.Add(head,0,0);
  var total=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,Text="尚未扫描",Font=new Font(Font.FontFamily,12,FontStyle.Bold),ForeColor=Green};taskTotals[page]=total;head.Controls.Add(total,0,0);
  var bar=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=false,AutoSizeMode=AutoSizeMode.GrowAndShrink};head.Controls.Add(bar,1,0);
  var rescan=new LinkLabel{Text="重新扫描",AutoSize=true,Margin=new Padding(6,10,8,2),LinkColor=Green,TabStop=true};rescan.LinkClicked+=(o,e)=>{if(job==null)ScanMany(new[]{page});};bar.Controls.Add(rescan);
  if(page!=2){var move=Act(page==5?"一键压缩":page==6?"删除所选副本":page==7?"立即清理":page==8?"卸载所选":"立即搬家",()=>{if(page==5)PreviewCompression(v.Rows.Where(r=>r.Marked).ToList());else if(page==4)PreviewSoftware(v.Rows.Where(r=>r.Marked).ToList());else if(page==8)UninstallRows(v.Rows.Where(f=>f.Marked).ToList());else Prepare(page);},true);move.Enabled=false;moveNow[page]=move;bar.Controls.Add(move);}
  if(page!=2&&page!=6)v.Tools.Visible=false;
 }
 void UpdateTaskTotal(int page,WorkspacePage v){
  if(page<2||page>8||taskTotals[page]==null)return;
  var rows=page==2?ChatMatches(v).ToList():v.Rows;long bytes=rows.Where(f=>f.Size>=0).Sum(f=>f.Size);
  taskTotals[page].Text=page==2?chatFilter+"文件　"+Core.Bytes(bytes)+" · "+rows.Count+" 项":page==3?"发现大文件 "+rows.Count+" 个 · "+Core.Bytes(bytes)+"，已选 "+rows.Count(f=>f.Marked)+" 个 · "+Core.Bytes(rows.Where(f=>f.Marked).Sum(f=>f.Size)):"发现可搬家软件 "+rows.Count(f=>f.Category==PortableKind)+" 款，已选择 "+rows.Count(f=>f.Marked)+" 款 · "+rows.Count(f=>f.Category!=PortableKind)+" 款待核";
  if(page==5)taskTotals[page].Text=v.Rows.Any(r=>r.Value is CompressionGroup)?"发现可压缩软件 "+rows.Count+" 款，已选择 "+rows.Count(r=>r.Marked)+" 款":"可压缩文件 "+rows.Count+" 个，已选择 "+rows.Count(r=>r.Marked)+" 个";
  if(page==6)taskTotals[page].Text="重复 "+rows.Where(r=>r.Plan!=null).Select(r=>r.Plan.Other).Distinct(StringComparer.OrdinalIgnoreCase).Count()+" 组 · 副本 "+Core.Bytes(bytes);
  if(page==7)taskTotals[page].Text="发现隐私 "+PrivacyCount(rows)+" 条，已选 "+PrivacyCount(rows.Where(r=>r.Marked&&r.Plan!=null))+" 条"+(rows.Any(r=>r.Value is BrowserCounts&&!((BrowserCounts)r.Value).Measured)?" · 部分未读":"");
  if(page==8)taskTotals[page].Text=rows.Count+" 款软件 · 已知占用 "+Core.Bytes(bytes)+" · 已选 "+rows.Count(r=>r.Marked)+" 款";
  if(page!=2)moveNow[page].Enabled=rows.Any(f=>f.Marked);
 }
 void MoveOptions(int page,Control anchor){
  var menu=new ContextMenuStrip();Action<string,Action> add=(s,fn)=>menu.Items.Add(s,null,(o,e)=>{try{fn();}catch(Exception ex){MessageBox.Show(this,ex.Message,Text);}});
  if(page==3){add("选择扫描范围",()=>{string p=Pick("选择扫描范围");if(p!=null){pages[3].Scope=p;pages[3].Summary.Text="下次扫描："+p;}});add("个人文件归档",()=>{var p=Pick("选择个人源目录");if(p!=null){pages[3].Scope=p;ScanMany(new[]{30});}});add(archiveByMonth?"归档方式：按年月（切换为类型）":"归档方式：按类型（切换为年月）",()=>archiveByMonth=!archiveByMonth);add("文件归属",()=>{var f=Selected(3);if(f!=null&&File.Exists(f.Path))ShowEvidence(f.Path);else MessageBox.Show(this,"请先选中一个文件。",Text);});}
  else{add("添加便携副本",PickPortable);add("厂商 / 重装入口",()=>AppRoute(4));}
  menu.Closed+=(s,e)=>BeginInvoke((Action)(()=>menu.Dispose()));menu.Show(anchor,0,anchor.Height);
 }
 Label duplicateScope;string actualDuplicateScope;
 Control FileToolsFooter(int page,WorkspacePage v){
  var footer=Grid(2,1);footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));var tools=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill,WrapContents=false};footer.Controls.Add(tools,1,0);
  if(page==5){footer.Controls.Add(v.Detail,0,0);var menu=new ContextMenuStrip();Button options=null;options=Act("更多",()=>menu.Show(options,0,options.Height));tools.Controls.Add(options);menu.Items.Add("选择安装目录",null,(s,e)=>{var p=Pick("选择安装目录");if(p!=null){v.Scope=p;ScanMany(new[]{5});}});menu.Items.Add("展开待压缩文件",null,(s,e)=>CompressFiles(false));menu.Items.Add("选择普通文件",null,(s,e)=>CompressFiles(true));menu.Items.Add("解除文件压缩",null,(s,e)=>PickCompressedFiles());options.Disposed+=(s,e)=>menu.Dispose();tools.Controls.Add(Act("压缩记录",()=>OperationHistory(5,"压缩记录","完成 压缩","完成 解除压缩")));}
  else{string pref=Path.Combine(DataFolder,"重复扫描范围.txt");try{if(File.Exists(pref)){var saved=File.ReadAllText(pref);if(Path.IsPathRooted(saved))v.Scope=saved;}}catch(IOException){}catch(UnauthorizedAccessException){}
   duplicateScope=v.Detail;duplicateScope.Text="扫描范围："+(Scope(6)??@"C:\");footer.Controls.Add(v.Detail,0,0);tools.Controls.Add(Act("选择扫描范围",()=>{var p=Pick("选择查重目录");if(p!=null){v.Scope=p;v.Extra=null;Directory.CreateDirectory(DataFolder);File.WriteAllText(pref,p);v.Detail.Text="下次扫描："+p;}}));
   var menu=new ContextMenuStrip();Button more=null;more=Act("更多",()=>menu.Show(more,0,more.Height));tools.Controls.Add(more);menu.Items.Add("添加另一目录",null,(s,e)=>{var p=Pick("选择另一目录");if(p!=null){v.Extra=p;v.Detail.Text="下次附加："+p;}});menu.Items.Add("优先保留目录",null,(s,e)=>{var p=Pick("优先保留目录");if(p!=null){v.Prefer=p;v.Detail.Text="下次优先保留："+p;}});menu.Items.Add("选择全部副本",null,(s,e)=>{foreach(var row in v.Rows)row.Marked=row.Plan!=null;Render(v);});more.Disposed+=(s,e)=>menu.Dispose();}
  return footer;
 }
 bool HasPendingMoves(){
  if(!Directory.Exists(TaskFolder))return false;
  foreach(string task in Directory.EnumerateFiles(TaskFolder,"*.task")){try{var done=File.Exists(task+".log")?File.ReadAllLines(task+".log"):new string[0];if(File.ReadLines(task).Any(line=>{var path=System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(line.Split('\t')[0]));return File.Exists(path)&&!done.Contains("完成 "+path,StringComparer.OrdinalIgnoreCase);}))return true;}catch(IOException){}catch(FormatException){}}
  return false;
 }
}
}
