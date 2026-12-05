using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
partial class PageProbe{
 static void Components(){
  string folder=Directory.CreateDirectory(Path.Combine(root,"普通文件")).FullName;
  string file=Path.Combine(folder,"仅本轮.txt"),payload=new string('X',262144);File.WriteAllText(file,payload);
  Go(5);Set(Page(5),"Scope",folder);Link239();GridClick(5,GridFor(5).Rows[0],4);Idle();Check(ReviewText().Contains(file),"row compression preview");ApproveTest();Btn("确认执行").PerformClick();Idle();Check((File.GetAttributes(file)&FileAttributes.Compressed)!=0&&File.ReadAllText(file)==payload,"actual NTFS compression and contents");
  CancelMenu239(5,"解除文件压缩");
  Call(form,"PreviewDecompression",(object)new[]{file});Idle();Check(ReviewText().Contains(file),"decompression preview");Btn("返回结果").PerformClick();Check((File.GetAttributes(file)&FileAttributes.Compressed)!=0,"return retains compression");
  Call(form,"PreviewDecompression",(object)new[]{file});Idle();ApproveTest();Btn("确认执行").PerformClick();Idle();Check((File.GetAttributes(file)&FileAttributes.Compressed)==0&&File.ReadAllText(file)==payload,"reversed attribute and exact content");Btn("压缩记录").PerformClick();Idle();Check(ReviewText().Contains("完成 解除压缩")&&ReviewText().Contains("完成 压缩"),"both actions in records");Btn("返回结果").PerformClick();
  Call(form,"PreviewDecompression",(object)new[]{file});Idle();Check(!Btn("确认执行").Enabled,"uncompressed input skipped");Btn("返回结果").PerformClick();
  Go(10);Btn("重新扫描").PerformClick();Idle();var tabs=(System.Collections.Generic.List<Button>)F(form,"startupTabs");tabs[4].PerformClick();var grid=GridFor(10);Check(grid.Rows.Count>0,"actual system services");
  var row=grid.Rows.Cast<DataGridViewRow>().First(r=>""+r.Cells[4].Value=="查看详情");bool verified=false;using(var t=new Timer{Interval=100}){t.Tick+=(s,e)=>{var d=Application.OpenForms.Cast<Form>().FirstOrDefault(w=>w.Text=="启动项详情");if(d==null)return;t.Stop();All(d).OfType<Button>().Single(b=>b.Text=="刷新服务状态").PerformClick();var body=All(d).OfType<TextBox>().Single();verified=body.Text.Contains("当前运行状态：")&&body.Text.Contains("依赖的服务：")&&body.Text.Contains((string)F(row.Tag,"Path"));All(d).OfType<Button>().Single(b=>b.Text=="返回").PerformClick();};t.Start();GridClick(10,row,4);}Check(verified,"in-app live service status and dependencies");
 }
}
