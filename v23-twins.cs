using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Windows.Forms;
partial class PageProbe{
 static void TwinProbe(){
 var phase=Environment.GetEnvironmentVariable("XY_TWIN_PHASE");var dir=Path.Combine(distribution,"合成对照");var token=File.ReadAllText(Path.Combine(dir,"实验标识.txt")).Trim();
 string sub="XY-Scope-"+token;Go(1);var started=DateTimeOffset.Now;Btn("重新扫描").PerformClick();Idle();Console.WriteLine("scan "+started.ToString("o")+" -> "+DateTimeOffset.Now.ToString("o"));
 var inv=F(form,"inventory");var found=((IDictionary)F(inv,"Buckets")).Values.Cast<object>().ToList();var tree=(TreeView)F(form,"cleanTree");
 foreach(string src in new[]{"Windows 资源管理器数据","Windows 缩略图缓存","Windows 图标缓存"}){
 var b=found.Single(x=>(string)F(F(x,"Origin"),"Source")==src);var node=tree.Nodes.Find(src,true).Single();var box=All(form).OfType<CheckBox>().Single(x=>x.AccessibleName==src+" 勾选");Console.WriteLine(src+" bytes="+F(b,"Bytes")+" files="+F(b,"Count")+" checkEnabled="+box.Enabled+" selected="+box.Checked+" label="+node.Text);Check(!box.Enabled&&!box.Checked,"read-only source "+src);
 }
 var target=All(form).OfType<Label>().First(x=>x.Text=="Windows 资源管理器数据"&&x.Visible);Click(target);
 var info=(Label)F(form,"infoText");var sampleLines=info.Text.Split('\n').Where(line=>line.Contains(sub+"\\")).Select(line=>line.Substring(line.IndexOf(sub))).ToList();
 foreach(var line in sampleLines)Console.WriteLine("visible "+line.Trim());Check(info.Visible,"real detail pane visible");string[] expected=phase=="db"?new[]{"db"}:phase=="both"?new[]{"db","bin"}:phase=="bin"?new[]{"bin"}:new string[0];Check(expected.Length==sampleLines.Count&&expected.All(ext=>sampleLines.Any(s=>s.Trim().EndsWith("."+ext))),"individual visible sample paths exactly match "+phase);
 var all=(IList)F(Page(1),"Rows");Check(!all.Cast<object>().Any(x=>((string)F(x,"Path")??"").Contains(sub+"\\")),"none of the synthetic objects in cleanup candidates");Console.WriteLine("candidateCount="+all.Count+" selectedBytes="+all.Cast<object>().Where(x=>(bool)F(x,"Marked")).Sum(x=>(long)F(x,"Size")));
 var cap=F(form,"snapshots") as IDictionary;if(cap.Contains(1))Console.WriteLine(F(cap[1],"Text"));
 }
}
