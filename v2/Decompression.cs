using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
namespace DiskKeeper {
 partial class Desktop {
  void PickCompressedFiles(){
   using(var dialog=new OpenFileDialog{Title="选择要解除 NTFS 压缩的文件",Multiselect=true}){
    if(dialog.ShowDialog(this)==DialogResult.OK)PreviewDecompression(dialog.FileNames);
   }
  }
  void PreviewDecompression(string[] paths){
   Run(ct=>{
    var plans=new List<Plan>();var lines=new List<string>();
    foreach(var path in paths.Distinct(StringComparer.OrdinalIgnoreCase)){
     ct.ThrowIfCancellationRequested();
     try{
      Core.Safe(path);var f=new FileInfo(path);
      if((f.Attributes&FileAttributes.Compressed)==0){lines.Add("跳过未压缩文件："+path);continue;}
      FileStreams.PlainData(path);
      plans.Add(new Plan{Kind="解除压缩",Source=path,Size=f.Length,Stamp=f.LastWriteTimeUtc.Ticks});
      lines.Add("解除压缩："+path+" · "+Core.Bytes(f.Length));
     }catch(IOException ex){lines.Add("跳过："+path+" · "+ex.Message);}catch(UnauthorizedAccessException ex){lines.Add("跳过："+path+" · "+ex.Message);}
    }
    UI(()=>{var overlay=ReviewPanel(5,lines,"可处理 "+plans.Count+" 个文件",()=>{
     if(!Confirm("解除这 "+plans.Count+" 个文件的 NTFS 压缩？实际磁盘占用可能增加。"))return false;
     Run(token=>{
      int done=0;foreach(var plan in plans){token.ThrowIfCancellationRequested();try{
       var before=Allocation(plan.Source);Core.Execute(plan,token,Record);done++;
       string outcome="完成 解除压缩 "+plan.Source+" · 物理占用 "+Core.Bytes(before)+" → "+Core.Bytes(Allocation(plan.Source));Record(outcome);SaveHistory(outcome);
      }catch(OperationCanceledException){throw;}catch(Exception ex){Record("跳过 "+plan.Source+" · "+ex.Message);}}
      UI(()=>{pages[5].Detail.Text="已解除压缩 "+done+" / "+plans.Count+" 个文件。重新扫描可刷新候选。";});
     });return true;});overlay.Controls.Find("ExecuteReview",true)[0].Enabled=plans.Count>0;});
   },true);
  }
 }
}
