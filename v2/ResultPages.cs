using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
namespace DiskKeeper {
partial class Desktop {
 const int PageSize=180;const int DetailBatch=2000;
 static string[] ColumnsFor(int page){
  switch(page){
   case 2:return new[]{"附件名称","来源与类型","文件大小","文件位置"};
   case 3:return new[]{"大文件名称","文件类型","源文件大小","原位置"};
   case 4:return new[]{"软件名称","迁移方式","登记大小","安装位置"};
   case 5:return new[]{"软件或文件","压缩条件","涉及大小","安装目录 / 文件"};
   case 6:return new[]{"副本名称","文件类型","副本大小","副本位置"};
   case 7:return new[]{"记录名称","记录来源","记录大小","记录位置"};
   case 8:return new[]{"软件名称","登记日期","登记大小","安装位置"};
   case 9:return new[]{"窗口或规则","规则状态","识别方式","程序来源"};
   case 10:return new[]{"启动项目","启动来源","状态 / 类型","登记位置或名称"};
   default:return new[]{"名称","类别","大小","位置 / 来源"};
  }
 }
 void AddResultControls(int i,WorkspacePage v){
  string[] kinds=null;
  switch(i){
   case 2:ChatTools(v);break;
   case 3:case 6:kinds=new[]{"文档","图片","视频","音频","压缩包","安装包","其他"};break;
   case 4:kinds=new[]{"Windows 应用包","传统软件","厂商入口"};break;
   case 7:break;
   case 5:kinds=new[]{"NTFS 压缩候选","压缩"};break;
   case 9:kinds=new[]{"QQ 窗口候选","可指定窗口","已启用规则"};break;
   case 10:break;
  }
  if(kinds!=null){
   var combo=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=122,AccessibleName=Titles[i]+"分类",Margin=new Padding(3,5,3,1)};
   combo.Items.Add(i==2?"全部聊天来源":"全部分类");combo.Items.AddRange(kinds);combo.SelectedIndex=0;
   combo.SelectedIndexChanged+=(o,e)=>{v.Filter=combo.SelectedIndex==0?null:combo.Text;v.Offset=0;Render(v);};v.Tools.Controls.Add(combo);
  }
  int step=i==6?DuplicateGroupBatch:DetailBatch;v.Prev=Act(i==6?"上一批重复组":"上一批明细",()=>{v.Offset=Math.Max(0,v.Offset-step);Render(v);});
  v.Next=Act(i==6?"下一批重复组":"下一批明细",()=>{v.Offset+=step;Render(v);});v.Prev.Visible=v.Next.Visible=false;v.Tools.Controls.Add(v.Prev);v.Tools.Controls.Add(v.Next);
 }
 void FillResults(WorkspacePage v){
  int page=Array.IndexOf(pages,v);string q=v.Search.Text.Trim();IEnumerable<Finding> query=v==pages[1]&&section!=null?section.Files:v.Rows;
  if(page==10)query=FilterStartup(v);else if(v.Filter!=null)query=query.Where(x=>x.Category.StartsWith(v.Filter,StringComparison.OrdinalIgnoreCase));
  if(page==2){SyncChatAccounts(v);query=CurrentChat(query);}
  if(q.Length!=0)query=query.Where(x=>(x.Name+" "+x.Category+" "+x.Path).IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0);
  var matches=query as List<Finding>??query.ToList();
  if(v.Table!=null){FillWorkTable(page,v,matches);return;}
  v.Offset=Math.Min(v.Offset,Math.Max(0,(matches.Count-1)/DetailBatch*DetailBatch));
  if(page==1)v.Tools.Visible=matches.Count>DetailBatch&&!overviewShown;if(v.Prev!=null){v.Prev.Visible=v.Next.Visible=matches.Count>DetailBatch;v.Prev.Enabled=v.Offset>0;v.Next.Enabled=v.Offset+DetailBatch<matches.Count;}
  v.Filling=true;v.List.BeginUpdate();try{
   v.List.Items.Clear();v.List.Groups.Clear();
   var groups=new Dictionary<string,ListViewGroup>();
   foreach(var f in matches.Skip(v.Offset).Take(DetailBatch)){
    string category=page==8&&f.Value is Installed?(((Installed)f.Value).Date??"未知"):f.Category;
    string measure=f.Value is BrowserCounts?(((BrowserCounts)f.Value).Measured?PrivacyCount(new[]{f})+" 条":"未核实"):page==9?(f.Category=="已启用规则"?"已有规则":"手动指定"):page==10?(f.StartupState??UnknownStartup):f.Size<0?"—":Core.Bytes(f.Size);
    var item=new ListViewItem(new[]{f.Name,category,measure,page==2?f.Account+(f.Plan==null?" · 只读":""):f.Path}){Tag=f,Checked=f.Marked};
    if((page==2||page==7)&&f.Plan==null)item.ForeColor=System.Drawing.Color.DimGray;
    if(page==2||page==3||page==6||page==7||page==9||page==10){ListViewGroup group;if(!groups.TryGetValue(f.Category,out group)){groups[f.Category]=group=new ListViewGroup(f.Category);v.List.Groups.Add(group);}item.Group=group;}
    RowIcon(page,f,item);v.List.Items.Add(item);
   }
  }finally{v.List.EndUpdate();v.Filling=false;}
  v.Summary.Text="结果 "+v.Rows.Count+" 项　·　匹配 "+matches.Count+" 项"+(matches.Count>DetailBatch?"　·　第 "+(1+v.Offset/DetailBatch)+"/"+((matches.Count+DetailBatch-1)/DetailBatch)+" 页":"");
  if(page==2)ChatSummary(v);
  if(page==6&&matches.Count>0)v.Summary.Text+="　·　"+matches.Where(f=>f.Plan!=null).Select(f=>f.Plan.Other).Distinct(StringComparer.OrdinalIgnoreCase).Count()+" 个保留组";
  v.ResultCaption=v.Summary.Text;if(page!=2)UpdatePageActions(page);
 }
}
}
