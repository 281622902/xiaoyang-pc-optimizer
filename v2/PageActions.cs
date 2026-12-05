using System;
using System.Linq;
using System.Windows.Forms;
namespace DiskKeeper {
partial class Desktop {
 void UpdatePageActions(int page){
  if(page<2||page>10)return;
  var v=pages[page];if(v==null||v.Filling||v.Tools==null||v.List==null)return;
  if(page>=2&&page<=8&&(page!=2||chatAccount!=null))UpdateTaskTotal(page,v);if(page==2){if(chatKind!=null&&chatAge!=null)ChatSummary(v);return;}
  var selected=Selected(page);var marked=v.Rows.Where(f=>f.Marked).ToList();
  foreach(var button in v.Tools.Controls.OfType<Button>()){
   switch(button.Text){
    case "预览迁移":case "预览勾选项":button.Enabled=marked.Any(f=>f.Plan!=null||(page==3&&f.File!=null));break;
    case "展开待压缩文件":button.Enabled=(selected!=null&&selected.Value is CompressionGroup)||marked.Any(f=>f.Value is CompressionGroup);break;
    case "预览勾选软件":case "压缩勾选项":button.Enabled=marked.Count>0;break;
    case "预览卸载":button.Enabled=selected!=null||CheckedUninstalls().Count>0;break;
    case "厂商 / 重装入口":button.Enabled=selected!=null&&selected.Value is Installed;break;
    case "启用所选项":case "禁用所选项":bool? on=SwitchState(selected);button.Enabled=on.HasValue&&on.Value==(button.Text=="禁用所选项");break;
    case "拦截勾选窗口":button.Enabled=marked.Any(f=>f.Category!="已启用规则"&&f.Value is PopupRules.Item);break;
    case "停止并恢复":button.Enabled=blockers.Describe().Length>0;break;
   }
  }
 }
}
}
