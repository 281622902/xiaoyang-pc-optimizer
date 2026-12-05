using System;
using System.Drawing;
using System.Linq;
using System.ServiceProcess;
using System.Windows.Forms;
namespace DiskKeeper {
 partial class Desktop {
  string ReadStartupFacts(Finding row){
   string facts=row.Name+Environment.NewLine+row.Category+" · "+row.StartupState+Environment.NewLine+row.Path+Environment.NewLine+row.Detail;
   if(row.Category!="Windows 服务")return facts;
   try{
    using(var service=new ServiceController(row.Path)){
     facts+="\r\n当前运行状态："+ServiceText(service.Status);
     var deps=service.ServicesDependedOn;
     try{facts+="\r\n依赖的服务："+(deps.Length==0?"无":String.Join("、",deps.Select(d=>d.DisplayName)));}finally{foreach(var dep in deps)dep.Dispose();}
    }
   }catch(InvalidOperationException ex){facts+="\r\n实时读取不可用："+ex.Message;}
    catch(System.ComponentModel.Win32Exception ex){facts+="\r\n实时读取不可用："+ex.Message;}
   return facts;
  }
  void ShowStartupFacts(Finding row){
   using(var dialog=new Form{Text="启动项详情",Size=new Size(640,360),StartPosition=FormStartPosition.CenterParent}){
    var body=new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill,Text=ReadStartupFacts(row)};
    var bar=new FlowLayoutPanel{Dock=DockStyle.Bottom,AutoSize=true};
    if(row.Category=="Windows 服务")bar.Controls.Add(Act("刷新服务状态",()=>body.Text=ReadStartupFacts(row)));
    bar.Controls.Add(Act(StartupRoute(row),()=>OpenStartupManager(row)));var close=Act("返回",()=>dialog.Close());bar.Controls.Add(close);dialog.CancelButton=close;
    dialog.Controls.Add(body);dialog.Controls.Add(bar);dialog.ShowDialog(this);
   }
  }
 }
}
