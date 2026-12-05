using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Collections.Generic;
using System.Management;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace DiskKeeper {
partial class Desktop {
 sealed class CleanSection {
  public long? Bytes;public string Group,Source,Caption,Action,Measure;public List<string> Examples;public List<Finding> Files=new List<Finding>();
 }
 TreeView cleanTree;Panel cleanInfo;Label infoText;Button sectionAction;bool buildingTree;CleanSection section;
 string pageSpace="尚未查询",binSpace="尚未查询";bool cleanScanned;
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern int SHQueryRecycleBinW(string path,IntPtr info);
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern int SHEmptyRecycleBinW(IntPtr owner,string path,uint flags);
 static string BinUsage(){long ignored;return BinUsage(out ignored);}
 static string BinUsage(out long bytes){bytes=-1;int offset=IntPtr.Size==8?8:4;int size=offset+16;IntPtr buffer=Marshal.AllocHGlobal(size);
  try{Marshal.WriteInt32(buffer,size);int hr=SHQueryRecycleBinW(@"C:\",buffer);if(hr!=0)return "无法读取容量和数量";bytes=Marshal.ReadInt64(buffer,offset);return Marshal.ReadInt64(buffer,offset+8)+" 项 · "+Core.Bytes(Marshal.ReadInt64(buffer,offset));}finally{Marshal.FreeHGlobal(buffer);}}
 [StructLayout(LayoutKind.Sequential)]struct PageFileData{public uint Size,Reserved;public UIntPtr Total,InUse,Peak;}
 delegate bool PageCallback(IntPtr unused,ref PageFileData data,[MarshalAs(UnmanagedType.LPWStr)]string path);
 [DllImport("psapi.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]static extern bool EnumPageFilesW(PageCallback visitor,IntPtr unused);
 void ReadSystemSpace(System.Threading.CancellationToken ct){
  ct.ThrowIfCancellationRequested();bool whole=pendingInventory.Scope.TrimEnd((char)92).Equals("C:",StringComparison.OrdinalIgnoreCase);if(!whole){pendingBin=pendingPage="本次目录范围未包含系统盘整体";return;}long bin;pendingBin=BinUsage(out bin);pendingInventory.BinBytes=whole?Math.Max(0,bin):0;ct.ThrowIfCancellationRequested();
  var entries=new List<string>();
  bool ok=EnumPageFilesW(delegate(IntPtr unused,ref PageFileData data,string path){
   if(ct.IsCancellationRequested)return false;
   if(path.StartsWith(@"\??\"))path=path.Substring(4);
   if(path.StartsWith(@"C:\",StringComparison.OrdinalIgnoreCase)){long bytes=(long)data.Total.ToUInt64()*Environment.SystemPageSize;if(whole)pendingInventory.PageBytes+=bytes;entries.Add(path+"  "+Core.Bytes(bytes));}
   return true;
  },IntPtr.Zero);
  ct.ThrowIfCancellationRequested();pendingPage=!ok?"系统查询不可用":entries.Count==0?"系统未报告 C 盘分页文件":String.Join("、",entries);
 }
 Control CategoryLayout(WorkspacePage v){
  var split=new SplitContainer{Dock=DockStyle.Fill,SplitterWidth=5};split.Size=new Size(760,320);split.Panel1MinSize=80;split.Panel2MinSize=110;split.SplitterDistance=250;
  cleanTree=new TreeView{Dock=DockStyle.Fill,HideSelection=false,ShowNodeToolTips=true,ItemHeight=25,BorderStyle=BorderStyle.FixedSingle};
  var icons=new ImageList{ImageSize=new Size(16,16),ColorDepth=ColorDepth.Depth32Bit};foreach(var icon in new[]{SystemIcons.Application,SystemIcons.Information,SystemIcons.Shield,SystemIcons.WinLogo,SystemIcons.Question})icons.Images.Add(icon);cleanTree.ImageList=icons;cleanTree.Disposed+=(o,e)=>icons.Dispose();split.Panel1.Controls.Add(cleanTree);
  split.Panel2.Controls.Add(v.List);cleanInfo=new Panel{Dock=DockStyle.Fill,Padding=new Padding(16),BackColor=Color.White,Visible=false};var box=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoScroll=true,FlowDirection=FlowDirection.TopDown,WrapContents=false};infoText=new Label{AutoSize=true,MaximumSize=new Size(420,0)};sectionAction=Act("打开",SystemSectionAction);box.Controls.Add(infoText);box.Controls.Add(sectionAction);cleanInfo.Controls.Add(box);split.Panel2.Controls.Add(cleanInfo);
  split.Resize+=(o,e)=>{if(split.Width>=360)split.SplitterDistance=Math.Min(278,split.Width*41/100);infoText.MaximumSize=new Size(Math.Max(100,split.Panel2.Width-48),0);};
  cleanTree.AfterSelect+=(o,e)=>{if(buildingTree)return;ShowSection(e.Node.Tag as CleanSection);};drill=split;categoryHost=new Panel{Dock=DockStyle.Fill};categoryHost.Controls.Add(split);tileOverview=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,BackColor=Color.White};categoryHost.Controls.Add(tileOverview);categoryHost.Resize+=(sender,args)=>{foreach(var row in tileOverview.Controls.OfType<FlowLayoutPanel>())SizeSourceRow(row);};return categoryHost;
 }
 static string Family(string kind){if(kind.Contains("缓存"))return "缓存文件";if(kind.Contains("临时"))return "临时文件";if(kind=="错误报告")return "日志与诊断";return "其他文件";}
 static string SourceName(string kind){switch(kind){case "着色器缓存":return "DirectX 着色器";case "临时文件":return "用户 Temp · 创建软件未知";case "系统临时文件":return "Windows Temp · 创建软件未知";case "错误报告":return "Windows 错误报告";default:return kind;}}
 static string Total(List<Finding> rows){return rows.Count+" 项 · "+Core.Bytes(rows.Sum(f=>f.Size));}
 void RebuildCategories(){
  if(cleanTree==null)return;var all=pages[1].Rows;string old=cleanTree.SelectedNode==null?"":cleanTree.SelectedNode.Name;buildingTree=true;cleanTree.BeginUpdate();try{
   cleanTree.Nodes.Clear();var root=new TreeNode("全部可清理项   "+Total(all),0,0){Name="all"};cleanTree.Nodes.Add(root);
   var groups=new List<CleanSection>();groups.AddRange(NamedSections(all));if(inventory!=null){
    var idx=all.ToLookup(f=>f.OriginKey);foreach(var item in inventory.Buckets){var x=item.Value;groups.Add(new CleanSection{Group=x.Origin.Group,Source=x.Origin.Source,Bytes=x.DisplayBytes,Caption=x.Origin.Why,Files=idx[item.Key].ToList(),Measure=x.Partial&&x.DisplayCount==0?"未读到文件 · 范围受限":(x.Partial?"部分可读 · ":"")+x.DisplayCount+" 个 · "+Core.Bytes(x.DisplayBytes)+(x.Origin.Measured?" · 已计发现":" · 盘面构成"),Examples=x.Examples});}
    groups.Add(new CleanSection{Group="范围与例外",Source="扫描范围与去重",Caption="范围："+inventory.Scope+"\n所在卷实占："+Core.Bytes(inventory.VolumeUsed)+"；已归类去重逻辑量："+Core.Bytes(inventory.Bytes)+"。\n重复硬链接 "+inventory.HardLinks+" 个；不可访问或标识不可读 "+inventory.Misses+" 处；跳过 "+inventory.Skipped+" 处。示例最多 80 条。",Examples=inventory.Omissions});
   }
   groups.Add(new CleanSection{Group="虚拟内存",Source="Windows 分页文件",Measure=(pageSpace.StartsWith("C:",StringComparison.OrdinalIgnoreCase)?pageSpace.Substring(pageSpace.LastIndexOf("  ")+2):"容量未报告"),Caption=pageSpace+"\n系统管理的虚拟内存磁盘占用，不计入清理。",Action="打开系统性能设置"});
   groups.Add(new CleanSection{Group="回收站",Source="C 盘回收站",Measure=binSpace,Caption=binSpace+"\n已经回收的文件；清空后不能从回收站恢复。",Action="单独清空 C 盘回收站"});
   groups.Add(new CleanSection{Group="应用程序",Source="已安装软件",Caption="由软件卸载页读取登记信息；安装大小不计入垃圾。",Action="进入软件卸载页"});
   groups.Add(new CleanSection{Group="应用程序",Source="应用残留 · 未评估",Caption="尚无可核实的卸载残留规则，未估算容量。"});
   foreach(string family in new[]{"指定软件与组件","缓存文件","临时文件","虚拟内存","回收站","应用程序","系统相关","备份文件","个人文件","其他或未知","范围与例外"}){
    var parts=groups.Where(x=>x.Group==family).ToList();if(parts.Count==0){if(family!="备份文件"&&family!="缓存文件"&&family!="临时文件")continue;parts.Add(new CleanSection{Group=family,Source="本次范围无已知匹配",Caption="未发现已登记的来源，不推测其他文件用途。"});}var files=parts.SelectMany(x=>x.Files).ToList();
    var parent=new TreeNode(family+(files.Count>0?"   "+Total(files):""),1,1){Name=family,Tag=new CleanSection{Group=family,Files=files,Caption=files.Count>0?"在右侧核对并勾选文件。":"选择下方系统项查看读数和操作。"}};
    cleanTree.Nodes.Add(parent);foreach(var item in parts){int icon=item.Files.Count>0?(family=="缓存文件"?0:1):family=="应用相关"?4:2;
     string metric=item.Measure??(item.Source=="C 盘回收站"?binSpace:"");var child=new TreeNode(item.Source+(metric.Length>0?"   "+metric:""),icon,icon){Name=item.Source,Tag=item,ToolTipText=item.Caption};parent.Nodes.Add(child);}
    parent.Expand();
   }var match=cleanTree.Nodes.Find(old.Length==0?"all":old,true);cleanTree.SelectedNode=match.Length>0?match[0]:root;
  }finally{cleanTree.EndUpdate();buildingTree=false;}ShowSection(cleanTree.SelectedNode.Tag as CleanSection);RefreshMarks();DrawTiles();
 }
 void ShowSection(CleanSection selectedSection){section=selectedSection;var v=pages[1];bool meta=section!=null&&section.Files.Count==0;cleanInfo.Visible=meta;
  if(meta){cleanInfo.BringToFront();infoText.Text=(section.Source??section.Group)+"  "+section.Measure+"\n\n"+section.Caption+(section.Examples==null?"":"\n\n本次记录（最多 60 个文件示例）\n"+String.Join("\n",section.Examples));sectionAction.Visible=section.Action!=null;sectionAction.Text=section.Action??"";}else v.List.BringToFront();
  Render(v);if(v.Detail!=null)v.Detail.Text=section==null?"可清理项按来源归类。系统管理项不计入可回收量。":section.Caption;
 }
 void SystemSectionAction(){if(section==null)return;if(section.Group=="回收站"){
   if(!Confirm("永久清空当前用户在 C 盘回收站中的全部项目？\n此操作独立于文件勾选，无法通过回收站还原。"))return;
   int hr=SHEmptyRecycleBinW(Handle,@"C:\",0);binSpace=BinUsage();Record("C 盘回收站返回 "+hr+"，当前 "+binSpace);RebuildCategories();
  }else if(section.Group=="虚拟内存")External("将打开 Windows 性能选项，可在高级页面查看虚拟内存配置",Path.Combine(Environment.SystemDirectory,"SystemPropertiesPerformance.exe"));else if(section.Group=="应用程序")Go(8);
 }
}
}




