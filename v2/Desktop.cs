using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace DiskKeeper {
class Finding {
 public string IconPath,RuntimeState,StartupState,MediaType,Account,Name,Category,Path,Detail,OriginKey,Identity;public bool Recommended,SourceChecked; public Plan Plan;public Entry File;public object Value;public long Size=-1;public bool Marked;
}
class WorkspacePage {
 public DataGridView Table;public Button Prev,Next;public string Filter,ResultCaption;public int Offset;public List<Finding> DisplayRows;public bool AppendQueued;public bool PendingRender,Filling;public Panel Panel;public ListView List; public Label Summary,Detail;public FlowLayoutPanel Tools;
 public List<Finding> Rows=new List<Finding>(); public string Scope,Prefer,Extra,Journal;public TextBox Search;
}
partial class Desktop:Form {
 static readonly string[] Titles={"首页","C 盘清理","微信 QQ 专清","大文件搬家","软件搬家","软件压缩","重复文件清理","隐私清理","软件卸载","弹窗拦截","启动项管理","操作记录"};
 static readonly string[] Marks={"⌂","◫","▣","⇄","▤","▧","▥","◇","⊟","⊘","◷","≡"};
 static readonly Color Green=Color.FromArgb(14,117,98), Dark=Color.FromArgb(26,52,53), Light=Color.FromArgb(231,246,240);
 readonly WorkspacePage[] pages=new WorkspacePage[Titles.Length];readonly Button[] nav=new Button[Titles.Length];
 readonly Panel body=new Panel{Dock=DockStyle.Fill};readonly Label status=new Label();readonly ListBox history=new ListBox();
 readonly Dictionary<int,CheckBox> cards=new Dictionary<int,CheckBox>();readonly Dictionary<int,Label> notes=new Dictionary<int,Label>();
 readonly MonitorPanel monitor;readonly PopupRules blockers;readonly string initial;CancellationTokenSource job;bool exit,closeAfterJob,readOnlyJob,abandonRead;int active;volatile string progress="就绪";
 CapacityDial dial;Label disk,headline;Meter meter;Button cancel,homeScanButton;System.Windows.Forms.Timer clock=new System.Windows.Forms.Timer();
 public Desktop(string root=null){initial=root;Text="小杨电脑优化";Font=new Font("Microsoft YaHei UI",9F);ForeColor=Dark;BackColor=Color.White;ClientSize=new Size(1060,670);MinimumSize=new Size(760,510);StartPosition=FormStartPosition.CenterScreen;
  monitor=new MonitorPanel(this,()=>{exit=true;Close();});blockers=new PopupRules(Record);
  var shell=Grid(2,2);shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,196));shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));shell.RowStyles.Add(new RowStyle(SizeType.Absolute,33));Controls.Add(shell);
  var rail=new FlowLayoutPanel{Dock=DockStyle.Fill,BackColor=Color.FromArgb(246,250,249),FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(9,9,3,6),Margin=Padding.Empty};
  var brand=new TableLayoutPanel{ColumnCount=1,RowCount=3,Width=174,Height=94,Margin=Padding.Empty};
  brand.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));foreach(int h in new[]{44,24,22})brand.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
  var logo=new PictureBox{Image=BrandArt.Draw(80),SizeMode=PictureBoxSizeMode.Zoom,Size=new Size(40,40),Anchor=AnchorStyles.None};
  var version=System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
  brand.Controls.Add(logo,0,0);brand.Controls.Add(new Label{Text="小杨电脑优化",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleCenter,ForeColor=Dark,Font=new Font(Font.FontFamily,10,FontStyle.Bold)},0,1);
  brand.Controls.Add(new Label{Text="版本：V"+version,Dock=DockStyle.Fill,TextAlign=ContentAlignment.TopCenter,ForeColor=Color.DimGray,Font=new Font(Font.FontFamily,8.5f)},0,2);
  rail.Controls.Add(brand);Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  for(int i=0;i<Titles.Length;i++){int page=i;var b=Act(Marks[i]+"    "+Titles[i],()=>Go(page),false,true);b.AccessibleName=Titles[i];b.TextAlign=ContentAlignment.MiddleLeft;b.AutoSize=false;b.Size=new Size(142,39);b.Margin=new Padding(0,1,0,1);rail.Controls.Add(NavRow(page,b));nav[i]=b;}
  shell.Controls.Add(rail,0,0);shell.Controls.Add(body,1,0);var foot=Grid(2,1);foot.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));foot.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));foot.RowStyles.Add(new RowStyle(SizeType.Percent,100));status.Dock=DockStyle.Fill;status.AutoEllipsis=true;status.TextAlign=ContentAlignment.MiddleLeft;foot.Controls.Add(status);cancel=Act("取消任务",RequestCancel,true);cancel.Visible=false;foot.Controls.Add(cancel);shell.Controls.Add(foot,0,1);shell.SetColumnSpan(foot,2);
  WindowControls(brand);BuildScanPanel();Home();for(int i=1;i<=10;i++)MakePage(i);var logs=new Panel{Dock=DockStyle.Fill,Padding=new Padding(16)};history.Dock=DockStyle.Fill;history.HorizontalScrollbar=true;StyleHistory();logs.Controls.Add(history);var histTools=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true};logs.AccessibleName="操作记录";histTools.Controls.Add(Act("读取历史记录",()=>{ReloadHistory();}));logs.Controls.Add(histTools);pages[11]=new WorkspacePage{Panel=logs};body.Controls.Add(logs);Go(0);
  clock.Interval=300;clock.Tick+=(o,e)=>{string next=job!=null&&job.IsCancellationRequested?(closeAfterJob?"正在取消，任务停止后退出…":"正在取消，请稍候…"):progress;if(status.Text!=next)status.Text=next;if(scanPanel.Visible&&job!=null&&!job.IsCancellationRequested)RefreshScanPanel();if(batchActive&&job!=null&&!job.IsCancellationRequested&&currentModule!=null)headline.Text=currentModule+"　"+scanElapsed.Elapsed.TotalSeconds.ToString("0")+" 秒　"+scanCount;};clock.Start();
  Resize+=(o,e)=>{if(monitor.Enabled&&WindowState==FormWindowState.Minimized)Hide();};FormClosing+=(o,e)=>{if(!exit&&monitor.Enabled&&e.CloseReason==CloseReason.UserClosing){Hide();monitor.NotifyHidden();e.Cancel=true;return;}if(job!=null&&!abandonRead){if(!closeAfterJob&&readOnlyJob)ScheduleReadExit();closeAfterJob=true;RequestCancel();e.Cancel=true;}};FormClosed+=(o,e)=>{clock.Dispose();monitor.Dispose();blockers.Dispose();foreach(var icon in workIcons.Values)icon.Dispose();rowIcons.Dispose();foreach(var image in marks.Values)image.Dispose();};
 }
 static TableLayoutPanel Grid(int c,int r){return new TableLayoutPanel{ColumnCount=c,RowCount=r,Dock=DockStyle.Fill,Margin=Padding.Empty,Padding=Padding.Empty};}
 Button Act(string title,Action fn,bool primary=false,bool navigation=false){Button b=navigation?new Button():new RoundedButton();b.Text=title;b.AutoSize=true;b.AutoSizeMode=AutoSizeMode.GrowAndShrink;b.FlatStyle=FlatStyle.Flat;b.Padding=new Padding(7,3,7,3);b.Margin=new Padding(2);b.ForeColor=primary?Color.White:Green;b.BackColor=primary?Green:Color.FromArgb(235,245,240);b.Cursor=Cursors.Hand;b.FlatAppearance.MouseOverBackColor=primary?Color.FromArgb(20,138,113):Color.FromArgb(215,236,226);b.FlatAppearance.MouseDownBackColor=primary?Color.FromArgb(11,91,76):Color.FromArgb(196,222,210);b.FlatAppearance.BorderSize=0;b.Click+=(s,e)=>{try{if(job!=null&&!(navigation&&readOnlyJob)&&b!=cancel&&b!=scanCancel&&!(batchActive&&b==homeScanButton)){progress="请等待当前任务完成，或点击取消任务";return;}fn();}catch(Exception ex){MessageBox.Show(this,ex.Message,Text);}};return b;}
 static Label Caption(string s,int size){return new Label{Text=s,AutoSize=true,Font=new Font("Microsoft YaHei UI",size,FontStyle.Bold),ForeColor=Dark,Margin=new Padding(2,6,4,8)};}
 internal void Go(int page){bool showProgress=!presentingScan&&job!=null&&readOnlyJob&&scanPanel.Visible&&page==Module(currentId);active=page;for(int i=0;i<pages.Length;i++)if(pages[i]!=null){pages[i].Panel.Visible=i==page;nav[i].BackColor=i==page?Light:Color.FromArgb(246,250,249);nav[i].Parent.BackColor=nav[i].BackColor;nav[i].FlatAppearance.MouseOverBackColor=i==page?Color.FromArgb(208,235,226):Color.FromArgb(232,243,239);nav[i].FlatAppearance.MouseDownBackColor=nav[i].BackColor;}pages[page].Panel.BringToFront();if(showProgress)scanPanel.BringToFront();if(!presentingScan&&pages[page].PendingRender){pages[page].PendingRender=false;if(page==1&&cleanScanned)RebuildCategories();else Render(pages[page]);}if(!presentingScan){if(page==0)Disk();else SyncStatus(page);}}
 void Disk(){try{var d=new DriveInfo("C");double ratio=(double)(d.TotalSize-d.AvailableFreeSpace)/d.TotalSize;disk.Text="系统盘 C:     可用 "+Core.Bytes(d.AvailableFreeSpace)+"   /   总计 "+Core.Bytes(d.TotalSize);dial.Ratio=ratio;dial.Invalidate();meter.Ratio=ratio;meter.Invalidate();}catch(IOException){disk.Text="系统盘容量暂不可用";}}
 void Home(){var panel=new Panel{Dock=DockStyle.Fill,Padding=new Padding(20),AutoScroll=true};pages[0]=new WorkspacePage{Panel=panel};body.Controls.Add(panel);var g=Grid(1,5);g.Dock=DockStyle.Top;g.AutoSize=true;g.AutoSizeMode=AutoSizeMode.GrowAndShrink;g.Height=618;g.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));foreach(int n in new[]{56,60,366,65,66})g.RowStyles.Add(new RowStyle(SizeType.Absolute,n));panel.Controls.Add(g);
  var title=Grid(2,1);title.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));title.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));title.Controls.Add(Caption("电脑空间管理",21));var scan=Act("一键扫描",()=>{if(job!=null)RequestCancel();else StartHomeSelection();},true);homeScanButton=scan;scan.Font=new Font(Font.FontFamily,12,FontStyle.Bold);scan.Anchor=AnchorStyles.Right;scan.Padding=new Padding(20,6,20,6);var entryButtons=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=false};entryButtons.Controls.Add(scan);startProcessing=Act("立即处理",()=>OpenCard(1),true);startProcessing.Font=scan.Font;startProcessing.Padding=scan.Padding;startProcessing.Visible=false;entryButtons.Controls.Add(startProcessing);title.Controls.Add(entryButtons);g.Controls.Add(title,0,0);var d=new Panel{Dock=DockStyle.Fill,BackColor=Light,Padding=new Padding(12,4,12,8)};disk=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft};meter=new Meter{Dock=DockStyle.Bottom,Height=6};d.Controls.Add(disk);d.Controls.Add(meter);g.Controls.Add(d,0,1);
  var grid=Grid(3,4);for(int i=0;i<3;i++)grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,33.333f));for(int i=0;i<4;i++)grid.RowStyles.Add(new RowStyle(SizeType.Percent,25));var middle=Grid(2,1);middle.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));middle.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,0));middle.Controls.Add(grid,0,0);dial=new CapacityDial{Dock=DockStyle.Fill,BackColor=Light,Margin=new Padding(8,6,0,3)};middle.Controls.Add(dial,1,0);middle.Resize+=(o,e)=>{bool wide=middle.ClientSize.Width>=1260;middle.ColumnStyles[1].Width=wide?172:0;dial.Visible=wide;};g.Controls.Add(middle,0,2);
  int[] ids={1,21,22,3,7,5,9,4,6,8,10,11};string[] names={"C 盘清理","微信专清","QQ 专清","大文件搬家","隐私清理","软件压缩","弹窗拦截","软件搬家","重复文件清理","软件卸载","启动项管理","操作记录"};string[] info={"临时文件与图形缓存","查找微信附件与媒体","查找 QQ 附件与媒体","查找 100 MiB 以上文件","查看最近访问记录","评估已登记的安装目录","查看已启用的窗口规则","核对安装位置与移动方式","按内容核对副本","枚举卸载信息","读取登录项、服务与任务","读取已有操作历史"};
  for(int i=0;i<ids.Length;i++){int id=ids[i],p=id>20?2:id;var card=Grid(2,2);card.Margin=new Padding(2,6,5,2);card.Padding=new Padding(9,2,6,2);card.BackColor=Color.FromArgb(244,249,247);card.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));card.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));card.RowStyles.Add(new RowStyle(SizeType.Absolute,Math.Max(34,Font.Height+16)));card.RowStyles.Add(new RowStyle(SizeType.Percent,100));var chk=new CheckBox{Text=names[i],Checked=true,AutoSize=true,Anchor=AnchorStyles.Left,Font=new Font(Font,FontStyle.Bold)};cards[id]=chk;var note=new Label{Text=info[i],AutoEllipsis=true,Dock=DockStyle.Fill,ForeColor=Color.DimGray};notes[id]=note;card.Controls.Add(chk,0,0);card.Controls.Add(note,0,1);card.SetColumnSpan(note,2);var open=Act("前往处理",()=>OpenCard(id));open.AutoSize=false;open.Padding=Padding.Empty;open.Size=new Size(TextRenderer.MeasureText(open.Text,open.Font).Width+20,Math.Max(27,open.Font.Height+8));open.Margin=Padding.Empty;open.Anchor=AnchorStyles.Right;card.Controls.Add(open,1,0);WireHomeCard(card,chk,note,id);grid.Controls.Add(card,i%3,i/3);}
  Action reflow=()=>{int slot=Math.Max(240,Font.Height*15);int cols=Math.Max(1,Math.Min(3,grid.ClientSize.Width/slot));int rowCount=(ids.Length+cols-1)/cols;if(grid.ColumnCount!=cols){grid.SuspendLayout();var all=grid.Controls.Cast<Control>().ToArray();grid.Controls.Clear();grid.ColumnCount=cols;grid.RowCount=rowCount;grid.ColumnStyles.Clear();grid.RowStyles.Clear();for(int j=0;j<cols;j++)grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/cols));for(int j=0;j<rowCount;j++)grid.RowStyles.Add(new RowStyle(SizeType.Percent,100f/rowCount));for(int j=0;j<all.Length;j++)grid.Controls.Add(all[j],j%cols,j/cols);grid.ResumeLayout();}int h=Math.Max(98,Font.Height*5+18);foreach(RowStyle style in grid.RowStyles){style.SizeType=SizeType.Absolute;style.Height=h;}grid.MinimumSize=new Size(0,rowCount*h);g.RowStyles[2].Height=rowCount*h;};middle.SizeChanged+=(o,e)=>reflow();grid.SizeChanged+=(o,e)=>reflow();panel.FontChanged+=(o,e)=>reflow();
  var bar=new FlowLayoutPanel{Dock=DockStyle.Fill,Padding=new Padding(0,12,0,0)};headline=new Label{Text="文件扫描默认 C、D 盘 · C 盘清理仅盘点 C 盘",AutoSize=true,Margin=new Padding(10,12,0,0)};bar.Controls.Add(headline);g.Controls.Add(bar,0,3);
  var tools=new FlowLayoutPanel{Dock=DockStyle.Fill};tools.Controls.Add(Act("资源监控",()=>{if(monitor.Enabled)monitor.Stop();else monitor.Start();}));if(MemoryTool.Available)tools.Controls.Add(Act("系统内存清理",MemoryTool.Open));tools.Controls.Add(Act("操作记录",()=>Go(11)));g.Controls.Add(tools,0,4);
 }
 void MakePage(int i){var v=new WorkspacePage();var panel=new Panel{Dock=DockStyle.Fill,Padding=new Padding(15,23,15,12),BackColor=Color.White};v.Panel=panel;pages[i]=v;body.Controls.Add(panel);
  int shift=i==2||i==10?1:0;var layout=Grid(1,5+shift);if(shift>0)layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));layout.RowStyles.Add(new RowStyle(SizeType.Absolute,73));panel.Controls.Add(layout);var pageTitle=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true};panel.AccessibleName=Titles[i];pageTitle.Margin=Padding.Empty;pageTitle.MinimumSize=Size.Empty;if(i==1){cleanDiskLabel=new Label{AutoSize=true,Padding=new Padding(2,16,0,2)};pageTitle.Controls.Add(cleanDiskLabel);}layout.Controls.Add(pageTitle,0,0);if(i==10)layout.Controls.Add(StartupFilterBar(v),0,1);
  v.Tools=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink};layout.Controls.Add(v.Tools,0,1+shift);v.Tools.Controls.Add(Act("重新扫描",()=>ScanMany(new[]{i}),true));if(i==1){v.Tools.Controls.Clear();MakeCleanHeader(layout,pageTitle,v);}else if(i>=2&&i<=8){v.Tools.Controls.Clear();MakeTaskHeader(i,layout,pageTitle,v);}else{pageTitle.Visible=false;PageTools(i,v);}
  var strip=Grid(2,1);strip.Height=32;strip.AutoSize=true;strip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));strip.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,145));v.Summary=new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,Text="尚未扫描"};v.Search=new TextBox{Dock=DockStyle.Fill,AccessibleName="筛选结果"};v.Search.TextChanged+=(o,e)=>{v.Offset=0;Render(v);};strip.Controls.Add(v.Summary);strip.Controls.Add(v.Search);layout.Controls.Add(strip,0,2+shift);
  v.List=new ListView{View=System.Windows.Forms.View.Details,Dock=DockStyle.Fill,CheckBoxes=i!=4&&i!=10,FullRowSelect=true,HideSelection=false,MultiSelect=false,BorderStyle=BorderStyle.FixedSingle};BindRows(i,v);foreach(var c in ColumnsFor(i))v.List.Columns.Add(c);v.List.Resize+=(s,e)=>{int w=v.List.ClientSize.Width;v.List.Columns[0].Width=Math.Max(115,w*30/100);v.List.Columns[1].Width=104;v.List.Columns[2].Width=i==10?Math.Max(166,w/4):80;v.List.Columns[3].Width=Math.Max(150,w-v.List.Columns[0].Width-v.List.Columns[2].Width-115);};v.List.DoubleClick+=(s,e)=>{try{Details(i);}catch(Exception ex){MessageBox.Show(this,ex.Message);}};v.List.ItemCheck+=(s,e)=>{if((i==2||i==7)&&e.Index>=0&&e.Index<v.List.Items.Count){var row=v.List.Items[e.Index].Tag as Finding;if(row!=null&&row.Plan==null)e.NewValue=CheckState.Unchecked;}};v.List.ItemChecked+=(s,e)=>{var f=e.Item.Tag as Finding;if(f!=null){f.Marked=e.Item.Checked;if(i==1&&!renderingClean)RememberChoice(f);if(!v.Filling)UpdatePageActions(i);}};v.List.SelectedIndexChanged+=(s,e)=>{var f=Selected(i);if(f!=null)v.Detail.Text=f.Detail+Environment.NewLine+f.Path;if(!v.Filling)UpdatePageActions(i);};layout.Controls.Add(i==1?CategoryLayout(v):UsesWorkTable(i)?BuildWorkTable(i,v):(Control)v.List,0,3+shift);
  v.Detail=new Label{Dock=DockStyle.Fill,Padding=new Padding(8),BackColor=Light,AutoEllipsis=true,Text=Hints[i]};layout.Controls.Add(i==2?ChatFooter(v):i==3||i==4?MoveFooter(i,v):i==5||i==6?FileToolsFooter(i,v):(Control)v.Detail,0,4+shift);AddResultControls(i,v);UpdatePageActions(i);
 }
 static readonly string[] Hints={"","扫描旧临时文件及着色器缓存。空间分析可查看文件归属。","按本机配置发现聊天目录。","先查看大文件，再给勾选项选择迁移目标。","选择软件查看可用证据和受支持的移动入口。","选择安装目录，再预览将要压缩的普通文件。","按大小、指纹和实际字节核对，默认保留一份。","最近访问快捷方式可预览后送回收站。","选择软件核对发布者与卸载方式。","按精确窗口规则拦截，本次运行有效。","查看启动应用、计划任务和系统服务。"};
 Finding Selected(int i){if(pages[i].Table!=null){var r=pages[i].Table.CurrentRow;return r==null?null:r.Tag as Finding;}var l=pages[i].List;return l==null||l.SelectedItems.Count==0?null:l.SelectedItems[0].Tag as Finding;}
 void Render(WorkspacePage v){if(v==pages[1])renderingClean=true;try{FillResults(v);}finally{if(v==pages[1])renderingClean=false;}}
 internal void Results(int i,List<Finding> rows){var v=pages[i];v.Rows=rows;v.Offset=0;v.Journal=null;if(batchActive)v.PendingRender=true;else if(i==1&&cleanScanned)RebuildCategories();else Render(v);v.Detail.Text=rows.Count==0?"当前范围未找到匹配项。 "+Hints[i]:Hints[i];}
 static bool Confirm(string s){return MessageBox.Show(s,"小杨电脑优化",MessageBoxButtons.OKCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.OK;}
 void Record(string s){if(InvokeRequired){Invoke((Action)(()=>Record(s)));return;}string entry=DateTime.Now.ToString("HH:mm:ss")+"  "+s;history.Items.Insert(0,entry);MeasureHistory(entry);if(!batchActive&&finished.ContainsKey(11)){var r=snapshots[11];r.Rows.Insert(0,new Finding{Name=entry,Category="操作记录",Path="",Detail=entry});r.Text=CardText(11,r.Rows);notes[11].Text=r.Text;UpdateBadges();}}
 async void ScheduleReadExit(){
  var closingJob=job;await Task.Delay(1500);
  if(!IsDisposed&&closeAfterJob&&readOnlyJob&&ReferenceEquals(job,closingJob)){abandonRead=true;Close();}
 }
 void RequestCancel(){
  if(job==null)return;
  status.Text=progress=closeAfterJob?"正在取消，任务停止后退出…":"正在取消，请稍候…";
  if(batchActive){headline.Text=progress;homeScanButton.Text="正在取消";homeScanButton.Enabled=false;}
  ring.StopSpin();if(scanPanel.Visible){scanMessage.Text=progress;scanCancel.Enabled=false;}cancel.Text="正在取消";cancel.Enabled=false;job.Cancel();
 }
 async void Run(Action<CancellationToken> fn,bool readOnly=false,Func<string> outcome=null){
  if(job!=null)return;
  var source=new CancellationTokenSource();job=source;readOnlyJob=readOnly;body.Enabled=batchActive||scanPanel.Visible;cancel.Text="取消任务";cancel.Enabled=true;cancel.Visible=true;
  if(batchActive){homeScanButton.Text="取消扫描";homeScanButton.Enabled=true;}
  try{await Task.Run(()=>fn(source.Token));progress=outcome!=null?outcome():source.IsCancellationRequested?"已取消":"任务完成";}
  catch(OperationCanceledException){progress="已取消";}
  catch(Exception ex){progress="任务未完成："+ex.Message;UI(()=>Record(progress));}
  finally{try{UI(()=>{if(!ReferenceEquals(job,source))return;cancel.Visible=false;body.Enabled=true;homeScanButton.Enabled=true;status.Text=progress;job=null;if(closeAfterJob){exit=true;Close();}});}finally{source.Dispose();}}
 }
 void UI(Action a){if(abandonRead||IsDisposed||Disposing)return;try{if(InvokeRequired)Invoke(a);else a();}catch(ObjectDisposedException){if(!abandonRead)throw;}catch(InvalidOperationException){if(!abandonRead)throw;}}
 string Pick(string prompt){using(var f=new FolderBrowserDialog{Description=prompt})return f.ShowDialog(this)==DialogResult.OK?f.SelectedPath:null;}
 [STAThread]public static void Main(string[] args){Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new Desktop(args.Length==1&&Directory.Exists(args[0])?Path.GetFullPath(args[0]):null));}
}
class Meter:Control {public double Ratio;protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(Color.FromArgb(210,224,219));using(var b=new SolidBrush(Color.FromArgb(31,158,124)))e.Graphics.FillRectangle(b,0,0,(int)(Width*Ratio),Height);}}
}















