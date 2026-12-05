using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;
using System.Security.Cryptography.X509Certificates;
using System.Web.Script.Serialization;
using Microsoft.Win32;
namespace DiskKeeper {
class Installed {
 public RegistryHive Hive;public string KeyName;public string UserUninstaller,Registration,DisplayIcon, Name, Publisher, Location, Modify, ProductCode, Date;public long Estimated=-1;
 public override string ToString(){return Name+"  ·  "+Publisher;}
 public static IEnumerable<Installed> Read(){
  var list=new List<Installed>();
  foreach(var hive in new[]{RegistryHive.CurrentUser,RegistryHive.LocalMachine})foreach(var view in new[]{RegistryView.Registry64,RegistryView.Registry32}){
   try{using(var root=RegistryKey.OpenBaseKey(hive,view))using(var apps=root.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall")){
    if(apps==null)continue;foreach(string id in apps.GetSubKeyNames()){try{using(var k=apps.OpenSubKey(id)){if(k==null)continue;
     string name=k.GetValue("DisplayName") as string;if(String.IsNullOrWhiteSpace(name))continue;
     Guid code;string msi=Convert.ToString(k.GetValue("WindowsInstaller"))=="1"&&Guid.TryParse(id,out code)?code.ToString("B"):null;long kb;long size=long.TryParse(Convert.ToString(k.GetValue("EstimatedSize")),out kb)&&kb>=0?kb*1024:-1;list.Add(new Installed{Hive=hive,KeyName=id,UserUninstaller=hive==RegistryHive.CurrentUser?k.GetValue("UninstallString",null,RegistryValueOptions.DoNotExpandEnvironmentNames) as string:null,Registration=hive+"|"+id,DisplayIcon=k.GetValue("DisplayIcon") as string,Estimated=size,Date=k.GetValue("InstallDate") as string,ProductCode=msi,Name=name,Publisher=k.GetValue("Publisher") as string,Location=((k.GetValue("InstallLocation") as string)??"").Trim('"'),Modify=k.GetValue("ModifyPath") as string});}}catch(System.Security.SecurityException){}}
   }}catch(UnauthorizedAccessException){}
  }return list.GroupBy(x=>x.Registration+"\n"+x.Name+"\n"+x.Location,StringComparer.OrdinalIgnoreCase).Select(x=>x.First()).OrderBy(x=>x.Name);
 }
}
static class Evidence {
 public static readonly string[] Terms={"Windows temporary files","Windows shared DLL components","Microsoft Edge cache","Microsoft Visual C++ Redistributable","Windows Installer cache","Windows app package move"};
 public static string Local(string path){
  var s=new StringBuilder(path);var i=new FileInfo(path);var v=FileVersionInfo.GetVersionInfo(path);
  var app=Installed.Read().Where(a=>Path.IsPathRooted(a.Location)&&Core.Under(path,a.Location)).OrderByDescending(a=>a.Location.Length).FirstOrDefault();
  s.AppendLine().AppendLine("安装目录匹配："+(app==null?"未知":app.Name+" · "+app.Location)).AppendLine("产品元数据："+(v.ProductName??"未知")+"   发布者字段："+(v.CompanyName??"未知"));
  try{var c=new X509Certificate2(X509Certificate.CreateFromSignedFile(path));s.AppendLine("嵌入签名证书："+c.Subject+"（未验证信任链及目录签名）");}catch(System.Security.Cryptography.CryptographicException){s.AppendLine("嵌入签名：未检出可读取证书");}
  string assoc=null;if(i.Extension.Length>0){using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\"+i.Extension+@"\UserChoice"))if(key!=null)assoc=key.GetValue("ProgId") as string;
   if(assoc==null)using(var key=Registry.ClassesRoot.OpenSubKey(i.Extension))if(key!=null)assoc=key.GetValue("") as string;}
  s.AppendLine("默认打开方式（关联标识）："+(assoc??"未知")).AppendLine("创建此文件的软件：未知");
  s.AppendLine("共享组件："+(i.Extension.Equals(".dll",StringComparison.OrdinalIgnoreCase)?"动态库，依赖它的程序未知":"未知"));
  return s.AppendLine("用途："+(Core.Temporary(path,i.LastWriteTimeUtc.Ticks)?"符合七天前临时目录 .tmp 规则，仍可能被应用使用":"无可验证的缓存用途")).ToString();
 }
 public static string Online(string term){
  if(!Terms.Contains(term))throw new InvalidOperationException();
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;var req=(HttpWebRequest)WebRequest.Create("https://learn.microsoft.com/api/search?locale=zh-cn&$top=4&search="+Uri.EscapeDataString(term));req.Timeout=10000;req.ReadWriteTimeout=10000;
  using(var resp=req.GetResponse())using(var sr=new StreamReader(resp.GetResponseStream())){
   var data=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(sr.ReadToEnd());var s=new StringBuilder("查询日期 "+DateTime.Now.ToString("yyyy-MM-dd")+" · Microsoft Learn\n");
   foreach(Dictionary<string,object> row in (System.Collections.IEnumerable)data["results"]){s.AppendLine(Convert.ToString(row["title"])).AppendLine(Convert.ToString(row["url"])).AppendLine((row.ContainsKey("description")?Convert.ToString(row["description"]):"来源未提供摘要")).AppendLine();}
   return s.Append("文档说明公开产品用途。本文件的创建者及删除影响仍须本机证据确认。").ToString();
  }
 }
}
}




