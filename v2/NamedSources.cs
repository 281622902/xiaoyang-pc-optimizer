using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
namespace DiskKeeper {
partial class Desktop {
 static readonly string[] SourceProducts={"网易云音乐","QQ","百度网盘","Google Chrome","Microsoft Edge",".NET 原生程序集映像"};
 IEnumerable<string> KnownRootsFor(string source){
  var l=locations;
  switch(source){
   case "网易云音乐":return new[]{Path.Combine(l.Local,@"Netease\CloudMusic")};
   case "QQ":return new[]{Path.Combine(l.Roaming,@"Tencent\QQ"),Path.Combine(l.Local,@"Tencent\QQ")};
   case "百度网盘":return new[]{Path.Combine(l.Roaming,@"BaiduNetdisk"),Path.Combine(l.Local,@"Baidu\BaiduNetdisk")};
   case "Google Chrome":return new[]{Path.Combine(l.Local,@"Google\Chrome\User Data")};
   case "Microsoft Edge":return new[]{Path.Combine(l.Local,@"Microsoft\Edge\User Data")};
   default:return new[]{Path.Combine(l.Win,"assembly")};
  }
 }
 static bool WithinKnown(string p,string root){return (p.TrimEnd((char)92)+"\\").StartsWith(root.TrimEnd((char)92)+"\\",StringComparison.OrdinalIgnoreCase);}
 IEnumerable<CleanSection> NamedSections(List<Finding> all){
  if(inventory==null)yield break;
  foreach(string product in SourceProducts){
   var matches=inventory.Buckets.Where(x=>x.Value.Origin.Measured&&x.Value.Origin.Source.StartsWith(product,StringComparison.OrdinalIgnoreCase)).ToList();
   var roots=KnownRootsFor(product).Where(p=>Core.Under(p,inventory.Scope)||Core.Under(inventory.Scope,p)).ToArray();
   bool limited=roots.Any(p=>inventory.Blocked.Any(b=>WithinKnown(b,p)||WithinKnown(p,b)));
   var keys=new HashSet<string>(matches.Select(x=>x.Key));var files=all.Where(f=>keys.Contains(f.OriginKey)).ToList();
   string detail=product=="QQ"?"聊天附件和消息库保留。":product=="百度网盘"?"同步目录和离线下载保留。":product=="网易云音乐"?"下载音乐和个人资料保留。":product.StartsWith(".NET")?"Windows 运行时组件，只读展示。":"缓存与个人资料分开。书签、密码、Cookie 和登录信息保留。";
   string status=limited?"部分位置不可读":matches.Count>0?"已盘点":roots.Length==0?"不在本次范围":"未发现已知位置";
   long bytes=matches.Sum(x=>x.Value.DisplayBytes),count=matches.Sum(x=>x.Value.DisplayCount);
   string measure=status+(matches.Count==0?"":" · "+Core.Bytes(bytes)+" / "+count+" 个");
   yield return new CleanSection{Group="指定软件与组件",Source=product,Files=files,Bytes=matches.Count==0?(long?)null:bytes,Measure=measure,
    Caption=measure+"\n"+detail+" 本项汇总下列已识别来源，发现容量只统计一次。\n"+String.Join("\n",matches.Select(x=>x.Value.Origin.Source+"　"+Core.Bytes(x.Value.DisplayBytes))),
    Examples=matches.SelectMany(x=>x.Value.Examples).Take(60).ToList()};
  }
 }
}
}

