using System;
using System.IO;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace DiskKeeper {
class MonitorPanel:IDisposable {
 readonly Form owner,widget;readonly TableLayoutPanel strip;readonly Label[] values=new Label[7];readonly ToolTip tips=new ToolTip();readonly ToolStripMenuItem adapters=new ToolStripMenuItem("选择显卡");int chosen,revision;bool sampling;readonly NotifyIcon tray;readonly Timer timer;
 FormWindowState lastVisibleState=FormWindowState.Normal;
 GraphicsMemory gpu; ulong idle,kernel,user;bool measured;Point drag;
 [StructLayout(LayoutKind.Sequential)]struct Memory{public uint size,load;public ulong physical,available,page,freePage,virtualTotal,virtualFree,extended;}
 [DllImport("kernel32")]static extern bool GlobalMemoryStatusEx(ref Memory data);
 [DllImport("kernel32")]static extern bool GetSystemTimes(out ulong idle,out ulong kernel,out ulong user);
 public MonitorPanel(Form main,Action quit){owner=main;widget=new Form{Text="资源监控",Size=new Size(320,166),FormBorderStyle=FormBorderStyle.FixedToolWindow,ShowInTaskbar=false,TopMost=true,StartPosition=FormStartPosition.Manual,Location=new Point(Screen.PrimaryScreen.WorkingArea.Right-340,Screen.PrimaryScreen.WorkingArea.Top+24)};
  owner.Resize+=(s,e)=>{if(owner.WindowState!=FormWindowState.Minimized)lastVisibleState=owner.WindowState;};
  widget.FormBorderStyle=FormBorderStyle.None;widget.BackColor=Color.FromArgb(28,40,50);widget.ForeColor=Color.White;
  strip=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=2,ColumnCount=7,Padding=new Padding(5,3,5,3)};widget.Controls.Add(strip);
  string[] titles={"内存","GPU 利用率","GPU 温度","专用显存","共享显存","C 盘剩余","CPU 利用率"};
  string[] icons={"\uE964","\uE9D9","\uE9CA","\uE950","\uE968","\uEDA2","\uE950"};
  int[] widths={145,92,83,172,172,149,90};
  int total=10;for(int col=0;col<titles.Length;col++){
   int width=(int)Math.Ceiling(widths[col]*widget.Font.Height/14d);total+=width;strip.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,width));
   var head=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,Margin=Padding.Empty};var icon=new Label{AutoSize=true,Text=icons[col],Font=new Font("Segoe MDL2 Assets",9),ForeColor=Color.FromArgb(111,220,192),Margin=new Padding(3,3,2,0)};
   var title=new Label{Text=titles[col],AutoSize=true,Margin=new Padding(0,1,0,0)};head.Controls.Add(icon);head.Controls.Add(title);strip.Controls.Add(head,col,0);
   var value=new Label{Text="采样中",Dock=DockStyle.Fill,Margin=new Padding(3,0,0,0),TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};strip.Controls.Add(value,col,1);values[col]=value;
   foreach(Control control in new Control[]{head,icon,title,value})WireDrag(control);
  }
  strip.RowStyles.Add(new RowStyle(SizeType.Percent,50));strip.RowStyles.Add(new RowStyle(SizeType.Percent,50));WireDrag(strip);
  var area=Screen.FromControl(owner).WorkingArea;widget.ClientSize=new Size(Math.Min(total,area.Width),widget.Font.Height*2+14);widget.Location=new Point(area.Right-widget.Width,area.Top+24);
  var menu=new ContextMenuStrip();menu.Items.Add("打开主窗口",null,(s,e)=>Open());menu.Items.Add("显示 / 隐藏浮窗",null,(s,e)=>{if(widget.Visible)widget.Hide();else widget.Show();});menu.Items.Add("停止监控并打开主窗口",null,(s,e)=>{Open();Stop();});menu.Items.Add("彻底退出",null,(s,e)=>quit());
  if(MemoryTool.Available)menu.Items.Add("系统内存清理…",null,(s,e)=>MemoryTool.Open());menu.Items.Add(adapters);widget.ContextMenuStrip=menu;tray=new NotifyIcon{Text="小杨电脑优化 · 资源监控",Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath)??SystemIcons.Application,ContextMenuStrip=menu};tray.DoubleClick+=(s,e)=>Open();widget.FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;widget.Hide();}};
  timer=new Timer{Interval=3000};timer.Tick+=(s,e)=>Sample();widget.VisibleChanged+=(s,e)=>{measured=false;revision++;if(widget.Visible){gpu=new GraphicsMemory();ConfigureAdapters();Sample();timer.Start();}else{timer.Stop();gpu=null;}};
 }
 public bool Enabled{get{return tray.Visible;}}
 public void NotifyHidden(){tray.ShowBalloonTip(2500,"小杨电脑优化","主窗口已收起。右击托盘图标可打开主窗口或彻底退出。",ToolTipIcon.Info);}
 public void Open(){var state=owner.WindowState==FormWindowState.Minimized?lastVisibleState:owner.WindowState;owner.Show();owner.WindowState=state;owner.Activate();}
 public void Start(){tray.Visible=true;widget.Show();}
 public void Stop(){timer.Stop();widget.Hide();tray.Visible=false;}
 void WireDrag(Control c){c.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left)drag=new Point(Cursor.Position.X-widget.Left,Cursor.Position.Y-widget.Top);};c.MouseMove+=(s,e)=>{if(e.Button==MouseButtons.Left)widget.Location=new Point(Cursor.Position.X-drag.X,Cursor.Position.Y-drag.Y);};}
 void ConfigureAdapters(){while(adapters.DropDownItems.Count>0)adapters.DropDownItems[0].Dispose();var names=gpu.Names;chosen=Math.Min(chosen,Math.Max(0,names.Length-1));adapters.Enabled=names.Length>0;
  for(int i=0;i<names.Length;i++){int index=i;var item=new ToolStripMenuItem("GPU "+i+" · "+names[i]){Checked=i==chosen};item.Click+=(s,e)=>{chosen=index;revision++;ConfigureAdapters();Sample();};adapters.DropDownItems.Add(item);}
  for(int i=1;i<=4;i++){values[i].Text=names.Length>0?"采样中":"不可用";tips.SetToolTip(values[i],names.Length>0?"GPU "+chosen+" · "+names[chosen]:"未识别适配器");}
  ((Label)((FlowLayoutPanel)strip.GetControlFromPosition(1,0)).Controls[1]).Text="GPU "+chosen+" 利用率";
 }
 async void Sample(){string cpu="采样中",memory="不可用",disk="不可用";ulong i,k,u;if(GetSystemTimes(out i,out k,out u)){ulong total=k-kernel+u-user;if(measured&&total>0)cpu=(100d*(1d-(double)(i-idle)/total)).ToString("0")+"%";idle=i;kernel=k;user=u;measured=true;}else cpu="不可用";
  var m=new Memory();m.size=(uint)Marshal.SizeOf(m);if(GlobalMemoryStatusEx(ref m))memory=Core.Bytes((long)(m.physical-m.available))+" / "+Core.Bytes((long)m.physical);
  try{var d=new DriveInfo("C");disk=Core.Bytes(d.AvailableFreeSpace)+" / "+Core.Bytes(d.TotalSize);}catch(IOException){}catch(UnauthorizedAccessException){}
  values[0].Text=memory;values[5].Text=disk;values[6].Text=cpu;
  if(sampling||gpu==null)return;sampling=true;int generation=revision,index=chosen;var reader=gpu;
  try{var r=await System.Threading.Tasks.Task.Run(()=>reader.Sample(index));if(revision==generation&&!widget.IsDisposed&&widget.Visible){values[1].Text=r.Load;values[2].Text=r.Heat;values[3].Text=r.Dedicated;values[4].Text=r.Shared;}}
  catch(Exception){if(revision==generation&&!widget.IsDisposed)for(int j=1;j<=4;j++)values[j].Text="不可用";}
  finally{sampling=false;}
 }
 public void Dispose(){Stop();widget.Dispose();tray.Dispose();timer.Dispose();tips.Dispose();}
}
}





