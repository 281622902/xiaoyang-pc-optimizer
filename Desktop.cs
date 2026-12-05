using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Drawing;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace DiskKeeper {
partial class Desktop:Form {
 TabControl tabs=new TabControl();TreeView tree=new TreeView();CheckedListBox plans=new CheckedListBox();TextBox log=new TextBox();
 Label status=new Label();CancellationTokenSource running;string progress="就绪",journal;bool recovering;
 MonitorPanel monitor; bool exiting; FlowLayoutPanel toolbar;TreeNode selected;List<Button> actions=new List<Button>();ListBox apps=new ListBox();Label software=new Label();System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer();
 static string JournalFolder {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"小杨电脑优化","任务");}}
 public Desktop(){
  Text="小杨电脑优化";ClientSize=new Size(1020,640);MinimumSize=new Size(760,480);Font=new Font("Microsoft YaHei UI",9.5f);StartPosition=FormStartPosition.CenterScreen;
  tabs.Dock=DockStyle.Fill;Controls.Add(tabs);toolbar=Bar(this);Button(toolbar,"分析 C 盘",()=>Analyze(@"C:\"));Button(toolbar,"分析目录",()=>{var p=Pick("选择分析目录");if(p!=null)Analyze(p);});Button(toolbar,"查找重复文件",Duplicates);Button(toolbar,"个人文件归档",Archive);Button(toolbar,"恢复归档",Recover);
  monitor=new MonitorPanel(this,()=>{exiting=true;Close();});Button(toolbar,"资源监控",()=>{if(monitor.Enabled)monitor.Stop();else monitor.Start();});Resize+=(o,e)=>{if(monitor.Enabled&&WindowState==FormWindowState.Minimized)Hide();};FormClosed+=(o,e)=>monitor.Dispose();if(MemoryTool.Available)Button(toolbar,"内存清理",MemoryTool.Open);var cancel=Button(toolbar,"取消任务",()=>{if(running!=null)running.Cancel();});actions.Remove(cancel);
  status.Dock=DockStyle.Bottom;status.Height=32;status.Padding=new Padding(8);status.AutoEllipsis=true;Controls.Add(status);
  var space=Page("空间分析");tree.Dock=DockStyle.Fill;space.Controls.Add(tree);tree.BeforeExpand+=(o,e)=>Expand(e.Node);tree.AfterSelect+=(o,e)=>selected=e.Node;
  var tools=Bar(space);Button(tools,"文件归属",ShowEvidence);Button(tools,"预览临时文件",()=>{if(tree.Nodes.Count==0)return;var root=(Entry)tree.Nodes[0].Tag;ShowPlans(Core.Files(root).Where(e=>e.Temp).Select(e=>new Plan{Source=e.Path,Size=e.Size,Stamp=e.Stamp,Kind="临时文件",Other="送回收站，应用可能需重建临时数据"}));});
  var review=Page("操作预览");plans.Dock=DockStyle.Fill;plans.CheckOnClick=true;plans.HorizontalScrollbar=true;review.Controls.Add(plans);var reviewBar=Bar(review);Button(reviewBar,"查看所选文件",Preview);Button(reviewBar,"执行已勾选项",Execute);
  var appPage=Page("软件迁移");apps.Dock=DockStyle.Fill;appPage.Controls.Add(apps);software.Dock=DockStyle.Bottom;software.Height=84;appPage.Controls.Add(software);
  var appTools=Bar(appPage);Button(appTools,"Windows 应用移动",SystemMove);Button(appTools,"读取已装软件",()=>{apps.Items.Clear();apps.Items.AddRange(Installed.Read().Cast<object>().ToArray());});Button(appTools,"系统移动 / 重装入口",()=>{if(Confirm("请先备份配置、项目和许可证。打开系统「已安装的应用」后选中目标应用。有「移动」时由 Windows 执行，否则请核对厂商重装说明。继续？"))Process.Start("ms-settings:appsfeatures");});
  Button(appTools,"预览软件压缩",AppCompression);Button(appTools,"Steam 游戏存储管理",()=>{if(Confirm("打开 Steam 的存储管理，由 Steam 检查可移动的游戏和目标库？"))Process.Start("steam://open/storage");});
  apps.SelectedIndexChanged+=(o,e)=>{var a=apps.SelectedItem as Installed;if(a!=null)software.Text="安装位置："+(String.IsNullOrEmpty(a.Location)?"未登记":a.Location)+"\n迁移能力：待系统或厂商确认。重装前备份配置与项目。\n启动验证：未验证　原项目可读性：未验证";};
  var logs=Page("操作记录");log.Multiline=true;log.ReadOnly=true;log.ScrollBars=ScrollBars.Both;log.Dock=DockStyle.Fill;logs.Controls.Add(log);
  BuildHome();timer.Interval=250;timer.Tick+=(o,e)=>status.Text=progress;timer.Start();FormClosing+=(o,e)=>{if(running!=null){running.Cancel();e.Cancel=true;progress="正在取消，请在任务结束后关闭";}else if(monitor.Enabled&&!exiting&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}};
 }
 TabPage Page(string title){var p=new TabPage(title);tabs.TabPages.Add(p);return p;}
 FlowLayoutPanel Bar(Control c){var p=new FlowLayoutPanel{Dock=DockStyle.Top,Height=46,AutoSize=true,Padding=new Padding(4),BackColor=Color.WhiteSmoke};c.Controls.Add(p);return p;}
 Button Button(FlowLayoutPanel p,string text,Action click){var b=new Button{Text=text,AutoSize=true,Height=31};p.Controls.Add(b);actions.Add(b);b.Click+=(o,e)=>{try{click();}catch(Exception ex){MessageBox.Show(this,ex.Message);}};return b;}
 static bool Confirm(string s){return MessageBox.Show(s,"小杨电脑优化",MessageBoxButtons.OKCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.OK;}
 static string Pick(string s){using(var d=new FolderBrowserDialog{Description=s})return d.ShowDialog()==DialogResult.OK?d.SelectedPath:null;}
 async void Work(Action<CancellationToken> body){if(running!=null)return;running=new CancellationTokenSource();actions.ForEach(b=>b.Enabled=false);progress="处理中…";try{await Task.Run(()=>body(running.Token));progress="任务结束，请查看结果";}catch(OperationCanceledException){progress="已取消";}catch(Exception ex){progress="任务失败："+ex.Message;Record(progress);}finally{running.Dispose();running=null;actions.ForEach(b=>b.Enabled=true);}}
 void UI(Action a){if(InvokeRequired)Invoke(a);else a();}
 void Record(string s){UI(()=>log.AppendText(DateTime.Now.ToString("HH:mm:ss")+"  "+s+Environment.NewLine));}
 public void Analyze(string path){View(0);Work(ct=>{Core.Safe(path);var root=Core.Scan(path,ct,p=>progress=p);UI(()=>{tree.Nodes.Clear();var node=Node(root);tree.Nodes.Add(node);node.Expand();View(0);});});}
 TreeNode Node(Entry e){var n=new TreeNode(Core.Bytes(e.Size)+"   "+(Path.GetFileName(e.Path)==""?e.Path:Path.GetFileName(e.Path))+"   "+e.Note){Tag=e};if(e.Children!=null&&e.Children.Count>0)n.Nodes.Add("…");return n;}
 void Expand(TreeNode n){if(n.Nodes.Count!=1||n.Nodes[0].Tag!=null)return;n.Nodes.Clear();foreach(var e in ((Entry)n.Tag).Children)n.Nodes.Add(Node(e));}
 void ShowPlans(IEnumerable<Plan> seq){var rows=seq.ToArray();recovering=false;journal=null;plans.Items.Clear();plans.Items.AddRange(rows);View(1);Record("候选 "+rows.Length+" 项，逻辑大小 "+Core.Bytes(rows.Sum(p=>p.Size)));}
 void Duplicates(){var roots=new List<string>();do{string p=Pick("选择参与比对的磁盘或目录");if(p==null)return;roots.Add(p);}while(MessageBox.Show("继续添加其他磁盘或目录？","扫描范围",MessageBoxButtons.YesNo)==DialogResult.Yes);
  string prefer=Pick("优先保留此目录中的副本（取消则保留先找到的文件）");Work(ct=>{var entries=new List<Entry>();foreach(string p in roots){Core.Safe(p);entries.AddRange(Core.Files(Core.Scan(p,ct,x=>progress=x)));}var found=Core.Duplicates(entries,prefer,ct,Record);UI(()=>ShowPlans(found));});}
 static bool Protected(string path){return new[]{Environment.SystemDirectory,Environment.GetFolderPath(Environment.SpecialFolder.Windows),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),AppDomain.CurrentDomain.BaseDirectory}.Where(x=>!String.IsNullOrEmpty(x)).Any(x=>Core.Under(path,x));}
 void Archive(){string src=Pick("选择要归档的个人文件目录");if(src==null)return;string dest=Pick("选择归档目标目录");if(dest==null)return;
  if(Protected(src)||Protected(dest)||Core.Under(src,dest)||src==Path.GetPathRoot(src))throw new IOException("请选择独立的个人目录，目标不能是源或源的上级");
  bool byDate=MessageBox.Show("按最后修改年月归档？选「否」按扩展名归档。","归档方式",MessageBoxButtons.YesNo)==DialogResult.Yes;
  Work(ct=>{Core.Safe(src);Core.Safe(dest);var files=Core.Files(Core.Scan(src,ct,x=>progress=x,dest)).Where(e=>!Protected(e.Path));var list=Core.Archive(files,dest,byDate);UI(()=>ShowPlans(list));});}
 static string Encode(string s){return Convert.ToBase64String(Encoding.UTF8.GetBytes(s));}static string Decode(string s){return Encoding.UTF8.GetString(Convert.FromBase64String(s));}
 void Recover(){Directory.CreateDirectory(JournalFolder);using(var d=new OpenFileDialog{InitialDirectory=JournalFolder,Filter="归档任务|*.task"}){if(d.ShowDialog()!=DialogResult.OK)return;if(!Core.Under(d.FileName,JournalFolder))throw new IOException("请选择任务记录目录内的任务");var rows=File.ReadAllLines(d.FileName).Select(line=>line.Split('\t')).Select(x=>new Plan{Kind="归档",Source=Decode(x[0]),Other=Decode(x[1]),Size=long.Parse(x[2]),Stamp=long.Parse(x[3])}).ToList();
  foreach(var r in rows.Where(p=>!File.Exists(p.Source)))Record("源端不存在或无法访问，目标"+(File.Exists(r.Other)?"存在":"缺失")+"，请核对："+r.Source);
  ShowPlans(rows.Where(p=>File.Exists(p.Source)));recovering=true;journal=d.FileName;}}
 void Execute(){var rows=plans.CheckedItems.Cast<Plan>().ToArray();if(rows.Length==0)return;if(!Confirm("执行 "+rows.Length+" 项，预计涉及 "+Core.Bytes(rows.Sum(x=>x.Size))+"？\n副本和临时文件送回收站。归档文件在校验后移除源。"))return;
  bool resume=recovering;string task=journal;Work(ct=>{if(rows[0].Kind=="归档"&&!resume){Directory.CreateDirectory(JournalFolder);task=Path.Combine(JournalFolder,Guid.NewGuid()+".task");File.WriteAllLines(task,rows.Select(p=>Encode(p.Source)+"\t"+Encode(p.Other)+"\t"+p.Size+"\t"+p.Stamp));Record("恢复任务："+task);}
   var before=new Dictionary<string,long>();foreach(var disk in rows.SelectMany(p=>p.Kind=="归档"?new[]{Path.GetPathRoot(p.Source),Path.GetPathRoot(p.Other)}:new[]{Path.GetPathRoot(p.Source)}).Distinct()){try{before[disk]=new DriveInfo(disk).AvailableFreeSpace;}catch(IOException){}}
   long recycled=0;try{foreach(var p in rows){ct.ThrowIfCancellationRequested();progress=p.Source;try{if(p.Kind=="归档"&&(Protected(p.Source)||Protected(p.Other)))throw new IOException("受保护目录");Core.Execute(p,ct,Record,resume);if(p.Kind!="归档"&&p.Kind!="压缩")recycled+=p.Size;Record("完成 "+p.Source);UI(()=>plans.Items.Remove(p));if(task!=null)File.AppendAllText(task+".log","完成 "+p.Source+Environment.NewLine);}catch(OperationCanceledException){throw;}catch(Exception ex){Record("跳过 "+p.Source+" · "+ex.Message);if(task!=null)File.AppendAllText(task+".log",ex.Message+" "+p.Source+Environment.NewLine);}}}
   finally{Record("本次进入回收站的逻辑大小 "+Core.Bytes(recycled));foreach(var v in before)try{Record(v.Key+" 可用空间实测变化 "+(new DriveInfo(v.Key).AvailableFreeSpace-v.Value)+" 字节");}catch(IOException){Record(v.Key+" 已断开");}}
  });}
 void Preview(){var p=plans.SelectedItem as Plan;if(p==null)return;string detail=p.ToString();if(new[]{".txt",".md",".csv",".log"}.Contains(Path.GetExtension(p.Source).ToLowerInvariant()))using(var r=File.OpenText(p.Source)){char[] chars=new char[600];int n=r.Read(chars,0,chars.Length);detail+="\n\n"+new string(chars,0,n);}MessageBox.Show(detail,"文件预览");}
 void ShowEvidence(){if(selected==null)return;var e=(Entry)selected.Tag;if(e.Folder||e.Note!=null)return;string local=Evidence.Local(e.Path);
  using(var f=new Form{Text="文件归属",Size=new Size(760,540),StartPosition=FormStartPosition.CenterParent}){var box=new RichTextBox{Dock=DockStyle.Fill,ReadOnly=true,Text=local};box.LinkClicked+=(s,a)=>{Uri u;if(Uri.TryCreate(a.LinkText,UriKind.Absolute,out u)&&u.Scheme=="https")Process.Start(u.AbsoluteUri);};f.Controls.Add(box);
  var top=Bar(f);var terms=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=270};terms.Items.AddRange(Evidence.Terms);terms.SelectedIndex=0;top.Controls.Add(terms);var b=new Button{Text="联网查询",AutoSize=true};top.Controls.Add(b);
  b.Click+=async(o,a)=>{string t=terms.Text;if(!Confirm("将向 Microsoft Learn 发送公开查询词「"+t+"」。继续？"))return;b.Enabled=false;string result;try{result=await Task.Run(()=>Evidence.Online(t));}catch(Exception ex){result="联网查询不可用："+ex.Message;}if(!f.IsDisposed){box.Text=local+"\n"+result;b.Enabled=true;}};f.ShowDialog(this);}
 }
 [STAThread]public static void Main(string[] args){Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);var main=new Desktop();if(args.Length==1&&Directory.Exists(args[0]))main.Shown+=(o,e)=>main.Analyze(Path.GetFullPath(args[0]));Application.Run(main);}
}
}







