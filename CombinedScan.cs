using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using Microsoft.Win32;
namespace DiskKeeper {
partial class Desktop {
 void Combined(){using(var f=new Form{Text="组合扫描",Size=new Size(460,218),StartPosition=FormStartPosition.CenterParent}){
  var flow=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,Padding=new Padding(12)};f.Controls.Add(flow);var folder=new Button{Text="扫描范围：C:\\",AutoSize=true};string path=@"C:\";folder.Click+=(s,e)=>{string p=Pick("选择一次遍历的范围");if(p!=null){path=p;folder.Text="扫描范围："+p;}};flow.Controls.Add(folder);
  var temp=new CheckBox{Text="临时文件与旧着色器缓存",Checked=true,AutoSize=true};var dup=new CheckBox{Text="同时比对重复文件内容",AutoSize=true};flow.Controls.Add(temp);flow.Controls.Add(dup);
  var scan=new Button{Text="开始只读扫描",AutoSize=true,DialogResult=DialogResult.OK};flow.Controls.Add(scan);if(f.ShowDialog(this)!=DialogResult.OK)return;bool cache=temp.Checked,duplicates=dup.Checked;View(0);
  Work(ct=>{Core.Safe(path);var root=Core.Scan(path,ct,x=>progress=x);var files=Core.Files(root).ToList();var rows=duplicates?Core.Duplicates(files,null,ct,Record):new System.Collections.Generic.List<Plan>();
   // Preserve representatives from every duplicate group, including when a retained file is also a cache candidate.
   var reserved=new System.Collections.Generic.HashSet<string>(rows.SelectMany(p=>new[]{p.Source,p.Other}),StringComparer.OrdinalIgnoreCase);
   if(cache)foreach(var item in files){ct.ThrowIfCancellationRequested();if(reserved.Contains(item.Path))continue;bool shader=Core.Under(item.Path,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"D3DSCache"))&&item.Stamp<DateTime.UtcNow.AddDays(-7).Ticks;
    if(item.Temp||shader)rows.Add(new Plan{Kind=shader?"着色器缓存":"临时文件",Source=item.Path,Stamp=item.Stamp,Size=item.Size,Other=shader?"回收后图形应用可能需要重新编译":"回收后应用可能需重建临时数据"});}
   UI(()=>{tree.Nodes.Clear();var n=Node(root);tree.Nodes.Add(n);n.Expand();ShowPlans(rows);});});}}
 void BrowserPrivacy(string exe,string uri){
  string p=null;foreach(var hive in new[]{Registry.CurrentUser,Registry.LocalMachine})using(var key=hive.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\App Paths\"+exe))if(key!=null){string x=(key.GetValue("") as string??"").Trim('"');if(File.Exists(x)){p=x;break;}}
  if(p==null){MessageBox.Show("未找到已注册的浏览器。可从浏览器设置打开清除浏览数据。");return;}Process.Start(new ProcessStartInfo(p,uri){UseShellExecute=true});}
}

}
