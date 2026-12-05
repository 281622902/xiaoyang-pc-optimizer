using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace DiskKeeper {
partial class Desktop {
 static readonly string[] StartupGroups={"全部启动项","应用启动","计划任务","应用软件服务","系统关键服务","来源待核实"};
 readonly List<Button> startupTabs=new List<Button>();
 int startupGroup;
 static Bitmap ComputerIcon(){
  using(var stream=typeof(Desktop).Assembly.GetManifestResourceStream("ComputerDisc.png"))
  using(var picture=new Bitmap(stream))return new Bitmap(picture);
 }
 Control StartupFilterBar(WorkspacePage page){
  var bar=new FlowLayoutPanel{AutoSize=true,Dock=DockStyle.Fill,WrapContents=true,Margin=Padding.Empty};
  for(int i=0;i<StartupGroups.Length;i++){
   int group=i;
   var button=Act(StartupGroups[i],()=>{startupGroup=group;page.Offset=0;page.Detail.Text="";Render(page);});
   button.AccessibleName=StartupGroups[i];startupTabs.Add(button);bar.Controls.Add(button);
   button.Visible=i<5;button.BackColor=i==0?Green:Light;button.ForeColor=i==0?Color.White:Dark;
  }
  return bar;
 }
 static int StartupType(Finding row){
  if(row.Category=="计划任务")return 2;
  if(row.Category!="Windows 服务")return 1;
  if(String.IsNullOrEmpty(row.IconPath))return 5;
  var windows=Environment.GetFolderPath(Environment.SpecialFolder.Windows)+Path.DirectorySeparatorChar;
  return row.IconPath.StartsWith(windows,StringComparison.OrdinalIgnoreCase)?4:3;
 }
 IEnumerable<Finding> FilterStartup(WorkspacePage v){
  var counts=new int[StartupGroups.Length];
  foreach(var f in v.Rows)counts[StartupType(f)]++;
  counts[0]=v.Rows.Count;
  if(startupGroup==5&&counts[5]==0)startupGroup=0;
  for(int i=0;i<startupTabs.Count;i++){
   var b=startupTabs[i];bool active=i==startupGroup;b.Text=StartupGroups[i]+" ("+counts[i]+")";
   b.Visible=i!=5||counts[i]>0;b.BackColor=active?Green:Light;b.ForeColor=active?Color.White:Dark;
   b.FlatAppearance.MouseOverBackColor=active?Green:Color.FromArgb(215,236,226);
  }
  return startupGroup==0?v.Rows:v.Rows.Where(f=>StartupType(f)==startupGroup);
 }
 static string StartupFile(Finding row){return File.Exists(row.Path)?row.Path:File.Exists(row.IconPath)?row.IconPath:null;}
 static string StartupRoute(Finding f){
  return f.Category=="Windows 服务"?"服务管理 ↗":f.Category=="计划任务"?"任务管理 ↗":"启动设置 ↗";
 }
 static string StartupReason(Finding f){
  if(f.Category=="Windows 服务")return "服务配置由服务控制台管理";
  if(f.Category=="计划任务")return f.Path.StartsWith(@"\Microsoft\",StringComparison.OrdinalIgnoreCase)?"Windows 系统任务":"任务主体、权限或定义受限";
  if(f.Category=="打包应用登录")return "登录授权由 Windows 管理";
  if((f.Detail??"").Contains("共享登录"))return "所有用户共享的登录配置";
  if((f.Detail??"").Contains("系统状态标志"))return "批准记录含系统状态标志";
  return (f.StartupState??"读取受限")+" · "+f.Detail;
 }
 void OpenStartupManager(Finding f){
  string target=f.Category=="Windows 服务"?"services.msc":f.Category=="计划任务"?"taskschd.msc":"ms-settings:startupapps";
  External(f.Name+"\n"+f.Detail+"\n打开"+StartupRoute(f).Replace(" ↗","")+"，可在系统窗口核对该项。",target);
 }
}
}
