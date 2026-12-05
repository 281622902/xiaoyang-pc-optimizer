using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Windows.Forms;
partial class PageProbe {
 static partial void Other(string stage){if(stage.StartsWith("wx")||stage.StartsWith("qq"))Chat(stage);else Later(stage);}
 static partial void Later(string stage);
 [System.Runtime.InteropServices.DllImport("kernel32",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]static extern bool CreateHardLink(string file,string old,IntPtr reserved);
 static void Chat(string stage){
  bool wx=stage.StartsWith("wx");int id=wx?21:22;string name=wx?"微信":"QQ";
  if(stage=="wx-link"){var dir=Directory.CreateDirectory(Path.Combine(root,"共享验收",Guid.NewGuid().ToString("N"))).FullName;string firstDir=Directory.CreateDirectory(Path.Combine(dir,@"xwechat_files\wxid_A\msg\file")).FullName;string secondDir=Directory.CreateDirectory(Path.Combine(dir,@"xwechat_files\wxid_B\msg\file")).FullName;var aFile=Path.Combine(firstDir,"样本.txt");File.WriteAllText(aFile,"shared");Check(CreateHardLink(Path.Combine(secondDir,"另一名称.txt"),aFile,IntPtr.Zero),"fixture hard link created");Set(Page(2),"Scope",dir);Only(21);Btn("一键扫描").PerformClick();Idle();var set=(IList)F(((IDictionary)F(form,"snapshots"))[21],"Rows");Check(set.Count==1&&F(set[0],"Plan")==null,"shared attachment counted once and protected");return;}
  if(!stage.EndsWith("-live")){
   foreach(var a in wx?new[]{"wxid_A","wxid_B"}:new[]{"10001","10002"}){
    var dir=Path.Combine(root,wx?"xwechat_files":"Tencent Files",a,wx?@"msg\file":"FileRecv");Directory.CreateDirectory(dir);File.WriteAllText(Path.Combine(dir,a.EndsWith("A")||a.EndsWith("1")?"红样本.txt":"蓝样本.txt"),"test");
   }}
  Only(id);Btn("一键扫描").PerformClick();Idle();var snap=((IDictionary)F(form,"snapshots"))[id];
  var rows=((IList)F(snap,"Rows")).Cast<object>().ToList();
  Console.WriteLine("source="+name+" state="+F(snap,"State")+" accounts="+rows.Select(x=>F(x,"Account")).Distinct().Count()+" files="+rows.Count+" bytes="+rows.Sum(x=>(long)F(x,"Size")));
  foreach(var group in rows.GroupBy(x=>(string)F(x,"Category")))Console.WriteLine("type="+group.Key+" count="+group.Count()+" bytes="+group.Sum(x=>(long)F(x,"Size")));
  Check((string)F(snap,"State")=="扫描完成"||(string)F(snap,"State")=="部分可读","resolved data root");Call(form,"OpenCard",id);Pump(80);
  Check((int)F(form,"active")==2,"correct rail section");if(stage.EndsWith("-live")){if(!wx){var accounts=(ComboBox)F(form,"chatAccount");accounts.SelectedItem="程序共享（只读）";Pump(60);var listRead=(ListView)F(Page(2),"List");Check(listRead.Items.Count>0,"shared cache is visible");listRead.Items[0].Checked=true;Pump(50);Check(!listRead.Items[0].Checked&&!Btn("预览勾选项").Enabled,"cache cannot be selected or processed");}return;}
  ListView list=(ListView)F(Page(2),"List");var combo=(ComboBox)F(form,"chatAccount");Check(combo.Items.Count==2&&list.Items.Count==1,"one account at a time");list.Items[0].Checked=true;string first=list.Items[0].Text;combo.SelectedIndex=1;Pump(40);Check(list.Items.Count==1&&!list.Items[0].Checked,"other account not selected");list.Items[0].Checked=true;Btn("预览勾选项").PerformClick();Pump(30);
  var review=All(form).OfType<TextBox>().Single(t=>t.Visible&&t.ReadOnly&&t.Multiline);Check(!review.Text.Contains(first),"no cross-account preview");Btn("返回结果").PerformClick();Hover(combo);Save(wx?"03-微信样本":"04-QQ样本");}
}