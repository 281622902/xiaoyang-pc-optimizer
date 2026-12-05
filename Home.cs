using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Diagnostics;
namespace DiskKeeper {
partial class Desktop {
 PopupRules blockers; Panel home;Label capacity;ProgressBar used;FlowLayoutPanel navigation;
 void BuildHome(){
  blockers=new PopupRules(Record);FormClosed+=(o,e)=>blockers.Dispose();navigation=new FlowLayoutPanel{Dock=DockStyle.Left,Width=152,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(10,20,8,0),BackColor=Color.FromArgb(230,244,240)};
  navigation.Controls.Add(new Label{Text="小杨电脑优化",Font=new Font(Font.FontFamily,14,FontStyle.Bold),Height=55,Width=128,ForeColor=Color.FromArgb(20,85,70)});
  Nav("磁盘概览",()=>{tabs.Hide();toolbar.Hide();home.Show();home.BringToFront();Summary();});
  Nav("空间分析",()=>View(0));Nav("操作预览",()=>View(1));Nav("软件管理",()=>View(2));Nav("操作记录",()=>View(3));Nav("系统工具",()=>View(4));Nav("关于",()=>MessageBox.Show("小杨电脑优化 1.0 预览版\nWindows 本地空间与资源管理工具","关于小杨电脑优化"));
  home=new Panel{Dock=DockStyle.Fill,Padding=new Padding(32),BackColor=Color.White};
  var stack=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true};home.Controls.Add(stack);
  stack.Controls.Add(new Label{Text="磁盘概览",Font=new Font(Font.FontFamily,24,FontStyle.Bold),Height=62,Width=380});
  capacity=new Label{AutoSize=true,Margin=new Padding(4,8,4,6)};used=new ProgressBar{Width=390,Height=10};stack.Controls.Add(capacity);stack.Controls.Add(used);Summary();
  var cards=new FlowLayoutPanel{Width=560,Height=210,Margin=new Padding(0,26,0,8)};
  Card(cards,"分析 C 盘",()=>Analyze(@"C:\"));Card(cards,"查找重复文件",Duplicates);Card(cards,"个人文件归档",Archive);Card(cards,"软件迁移",()=>View(2));stack.Controls.Add(cards);
  var extra=new FlowLayoutPanel{Width=570,Height=82};Button(extra,"组合扫描",Combined);Button(extra,"分析其他目录",()=>{var p=Pick("选择分析目录");if(p!=null)Analyze(p);});Button(extra,"恢复归档",Recover);Button(extra,"资源监控",()=>{if(monitor.Enabled)monitor.Stop();else monitor.Start();});if(MemoryTool.Available)Button(extra,"内存清理",MemoryTool.Open);stack.Controls.Add(extra);
  var workspace=new Panel{Dock=DockStyle.Fill};Controls.Remove(tabs);Controls.Remove(toolbar);workspace.Controls.Add(tabs);workspace.Controls.Add(toolbar);workspace.Controls.Add(home);var frame=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=2,Margin=Padding.Empty,Padding=Padding.Empty};frame.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,152));frame.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));frame.RowStyles.Add(new RowStyle(SizeType.Percent,100));frame.RowStyles.Add(new RowStyle(SizeType.Absolute,32));frame.Controls.Add(navigation,0,0);frame.Controls.Add(workspace,1,0);frame.Controls.Add(status,0,1);frame.SetColumnSpan(status,2);Controls.Add(frame);tabs.Hide();toolbar.Hide();home.BringToFront();
  var utilities=Page("系统工具");var grid=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,Padding=new Padding(12)};utilities.Controls.Add(grid);
  Card(grid,"临时文件与回收站",()=>Process.Start("ms-settings:storagesense"));Card(grid,"微信 / QQ 媒体",Media);Card(grid,"最近访问记录",Recent);Card(grid,"着色器缓存",Shader);Card(grid,"大文件搬家",LargeFiles);Card(grid,"Edge 浏览数据",()=>BrowserPrivacy("msedge.exe","edge://settings/clearBrowserData"));Card(grid,"Chrome 浏览数据",()=>BrowserPrivacy("chrome.exe","chrome://settings/clearBrowserData"));Card(grid,"Internet 属性",()=>Process.Start("inetcpl.cpl"));
  Card(grid,"Windows 隐私设置",()=>Process.Start("ms-settings:privacy"));Card(grid,"启动应用",()=>Process.Start("ms-settings:startupapps"));Card(grid,"计划任务",()=>Process.Start("taskschd.msc"));Card(grid,"系统与应用服务",()=>Process.Start("services.msc"));Card(grid,"指定弹窗拦截",()=>blockers.Show(this));Card(grid,"通知管理",()=>Process.Start("ms-settings:notifications"));Card(grid,"软件卸载",()=>Process.Start("ms-settings:appsfeatures"));Card(grid,"NTFS 文件压缩",Compression);
 }
 void Nav(string text,Action action){var b=Button(navigation,text,action);b.Width=124;b.AutoSize=false;b.Height=39;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.BackColor=Color.FromArgb(230,244,240);b.TextAlign=ContentAlignment.MiddleLeft;}
 void Card(FlowLayoutPanel p,string t,Action a){var b=Button(p,t,a);b.AutoSize=false;b.Size=new Size(218,70);b.Margin=new Padding(4,4,12,8);b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderColor=Color.FromArgb(184,215,209);b.BackColor=Color.FromArgb(243,249,247);b.ForeColor=Color.FromArgb(22,82,70);b.Font=new Font(Font.FontFamily,12);}
 void View(int i){if(home!=null)home.Hide();tabs.Show();toolbar.Show();tabs.SelectedIndex=i;}
 void Summary(){try{var d=new DriveInfo("C");capacity.Text="系统盘 C:     可用 "+Core.Bytes(d.AvailableFreeSpace)+"  /  总计 "+Core.Bytes(d.TotalSize);used.Value=(int)(100*(d.TotalSize-d.AvailableFreeSpace)/d.TotalSize);}catch(IOException){capacity.Text="C 盘不可用";}}
 void Media(){var p=Pick("选择微信或 QQ 的个人媒体目录");if(p==null)return;var exts=new[]{".jpg",".jpeg",".png",".gif",".mp4",".mov",".mp3",".wav",".amr",".pdf",".docx",".zip"};
  Work(ct=>{Core.Safe(p);var rows=Core.Files(Core.Scan(p,ct,x=>progress=x)).Where(x=>exts.Contains(Path.GetExtension(x.Path).ToLowerInvariant())).Select(x=>new Plan{Kind="聊天附件",Source=x.Path,Stamp=x.Stamp,Size=x.Size,Other="送回收站，聊天中可能无法再打开"}).ToList();UI(()=>ShowPlans(rows));});}
 void Recent(){var p=Environment.GetFolderPath(Environment.SpecialFolder.Recent);Work(ct=>{var rows=Core.Files(Core.Scan(p,ct,x=>progress=x)).Where(e=>Path.GetExtension(e.Path).Equals(".lnk",StringComparison.OrdinalIgnoreCase)).Select(e=>new Plan{Kind="访问记录",Source=e.Path,Size=e.Size,Stamp=e.Stamp,Other="回收最近使用快捷方式"}).ToList();UI(()=>ShowPlans(rows));});}
 void Compression(){using(var d=new OpenFileDialog{Title="选择要应用 NTFS 压缩的普通文件",Multiselect=true}){if(d.ShowDialog()!=DialogResult.OK)return;var rows=d.FileNames.Select(p=>new FileInfo(p)).Select(i=>new Plan{Kind="压缩",Source=i.FullName,Size=i.Length,Stamp=i.LastWriteTimeUtc.Ticks,Other="使用 Windows NTFS 压缩，可通过文件属性撤销"});ShowPlans(rows);}}
}
}





