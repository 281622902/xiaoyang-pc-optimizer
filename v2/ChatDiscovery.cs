using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Text;
namespace DiskKeeper {
partial class Desktop {
 sealed class MediaFolder {public string Path,Account,Kind;}
 IEnumerable<string> WeChatDataRoots(){
  var candidates=new List<string>{Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)};
  var cfg=Path.Combine(locations.Roaming,@"Tencent\xwechat\config");
  if(Directory.Exists(cfg)){Core.Safe(cfg);foreach(var file in new DirectoryInfo(cfg).EnumerateFiles("*.ini").Take(64)){
   if(file.Length==0||file.Length>4096||(file.Attributes&(FileAttributes.ReparsePoint|FileAttributes.Offline))!=0)continue;
   try{string p=File.ReadAllText(file.FullName).Trim().TrimEnd('\0');if(p.Length>3&&p[1]==':'&&p.IndexOfAny(new[]{'\r','\n','\0'})<0&&new DriveInfo(p.Substring(0,1)).DriveType==DriveType.Fixed)candidates.Add(p);}
   catch(IOException){unreadable++;}catch(UnauthorizedAccessException){unreadable++;}catch(ArgumentException){}
  }}
  return candidates;
 }
 static IEnumerable<string> ProductRoots(IEnumerable<string> parents,string[] known){
  return parents.SelectMany(p=>known.Contains(Path.GetFileName(p.TrimEnd('\\')),StringComparer.OrdinalIgnoreCase)?new[]{p}:known.Select(n=>Path.Combine(p,n)))
   .Where(Directory.Exists).Select(Path.GetFullPath).Distinct(StringComparer.OrdinalIgnoreCase);
 }
 string commonChatDocuments=Environment.GetFolderPath(Environment.SpecialFolder.CommonDocuments);
 IEnumerable<string> QQDataRoots(){
  var roots=ProductRoots(new[]{Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)},new[]{"Tencent Files"}).ToList();
  string cfg=Path.Combine(commonChatDocuments,@"Tencent\QQ\UserDataInfo.ini");
  if(File.Exists(cfg)){Core.Safe(cfg);var info=new FileInfo(cfg);if(info.Length<=65536){
   byte[] bytes=File.ReadAllBytes(cfg);string config;
   if(bytes.Length>=2&&bytes[0]==255&&bytes[1]==254)config=Encoding.Unicode.GetString(bytes);
   else{try{config=new UTF8Encoding(false,true).GetString(bytes);}catch(DecoderFallbackException){config=Encoding.GetEncoding(936).GetString(bytes);}}
   var settings=config.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries).Select(s=>s.Trim().TrimStart('\uFEFF').Split(new[]{'='},2)).Where(p=>p.Length==2).ToList();
   string mode=settings.Where(p=>p[0].Trim().Equals("UserDataSavePathType",StringComparison.OrdinalIgnoreCase)).Select(p=>p[1].Trim()).LastOrDefault();
   var raw=settings.Where(p=>p[0].Trim().Equals("UserDataSavePath",StringComparison.OrdinalIgnoreCase)).Select(p=>p[1].Trim().Trim('"')).LastOrDefault();
   if(mode=="2"&&!String.IsNullOrEmpty(raw)&&raw.Length>3&&raw[1]==':'&&new DriveInfo(raw.Substring(0,1)).DriveType==DriveType.Fixed&&Directory.Exists(raw)){string nested=Path.Combine(raw,"Tencent Files");roots.Add(Directory.Exists(nested)?nested:raw);}
  }}return roots.Distinct(StringComparer.OrdinalIgnoreCase);
 }
 List<MediaFolder> ChatLocations(int id,string manual){
  string[] names=id==21?new[]{"xwechat_files","WeChat Files"}:new[]{"Tencent Files"};
  var roots=manual==null&&id==22?QQDataRoots().ToList():ProductRoots(manual!=null?new[]{manual}:id==21?WeChatDataRoots():new[]{Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)},names).ToList();
  if(manual!=null&&roots.Count==0&&Directory.Exists(manual)&&!new[]{"Tencent Files","WeChat Files","xwechat_files"}.Any(n=>Directory.Exists(Path.Combine(manual,n))))roots.Add(manual);
  var result=new List<MediaFolder>();int number=0;
  foreach(var rootDir in roots){Core.Safe(rootDir);var rootInfo=new DirectoryInfo(rootDir);bool direct=manual!=null&&(id==21?(rootInfo.Name.StartsWith("wxid_",StringComparison.OrdinalIgnoreCase)||Directory.Exists(Path.Combine(rootDir,"msg"))||Directory.Exists(Path.Combine(rootDir,"FileStorage"))):rootInfo.Name.All(Char.IsDigit));var accounts=(direct?new[]{rootInfo}.AsEnumerable():rootInfo.EnumerateDirectories()).Where(d=>(d.Attributes&(FileAttributes.ReparsePoint|FileAttributes.Offline))==0).OrderBy(d=>d.Name,StringComparer.OrdinalIgnoreCase);
   foreach(var a in accounts){
    bool account=id==21?(a.Name.StartsWith("wxid_",StringComparison.OrdinalIgnoreCase)||Directory.Exists(Path.Combine(a.FullName,"FileStorage"))||Directory.Exists(Path.Combine(a.FullName,"msg"))):a.Name.All(Char.IsDigit);
    if(!account&&(manual==null||a.Name.Equals("All Users",StringComparison.OrdinalIgnoreCase)||a.Name.Equals("all_users",StringComparison.OrdinalIgnoreCase)))continue;
    string label="账户 "+(++number);
    int start=result.Count;foreach(string sub in id==21?new[]{@"msg\attach",@"msg\file",@"msg\video",@"FileStorage\Image",@"FileStorage\Video",@"FileStorage\File"}:new[]{"FileRecv","Image","Video","Audio"}){
     string dir=Path.Combine(a.FullName,sub);if(Directory.Exists(dir))result.Add(new MediaFolder{Account=label,Path=dir});
    }
    if(manual!=null&&!account&&result.Count==start)result.Add(new MediaFolder{Account=label,Path=a.FullName});
   }
   if(manual!=null&&!direct&&!names.Contains(rootInfo.Name,StringComparer.OrdinalIgnoreCase)&&result.Count==0)result.Add(new MediaFolder{Account="手选目录",Path=rootDir});
  }
  if(id==22&&manual==null){foreach(string sub in new[]{"webkit_cache","Temp","STemp","AuTemp"}){
   string dir=Path.Combine(locations.Roaming,@"Tencent\QQ",sub);if(Directory.Exists(dir))result.Add(new MediaFolder{Path=dir,Account="程序共享（只读）",Kind=sub=="AuTemp"?"更新辅助文件":"程序缓存"});
  }
   string guild=Path.Combine(locations.Roaming,@"qq_guild\Cache\Cache_Data");
   if(Directory.Exists(guild))result.Add(new MediaFolder{Path=guild,Account="程序共享（只读）",Kind="频道资源缓存"});
  }
  if(roots.Count==0&&result.Count==0){bool registered=Installed.Read().Any(a=>id==21?a.Name=="微信"||a.Name=="WeChat":a.Name=="QQ"||a.Name=="腾讯QQ");throw new IOException(registered?"已发现客户端安装登记，未发现可读取的数据目录。":"未发现客户端安装登记或可读取的数据目录。");}
  return result;
 }
 List<Finding> ScanChat(int id,CancellationToken ct){
  string product=id==21?"微信":"QQ";var found=new List<Finding>();var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var hardLinks=new HashSet<string>();
  foreach(var part in ChatLocations(id,ChatScope(id))){ct.ThrowIfCancellationRequested();foreach(var file in ReadFiles(part.Path,ct)){
   string type=part.Kind??Group(file.Path);if(id==22&&part.Kind==null){string origin=Path.GetFileName(part.Path);if(origin=="Audio"&&type!="音频")type="语音辅助文件";else if(origin=="Video")type="视频";else if(origin=="Image")type="图片";}if(type=="其他"||!seen.Add(file.Path))continue;
   NativeFile identity;bool known;using(var h=CreateFileW(NativePath(file.Path),0,7,IntPtr.Zero,3,0x00200000,IntPtr.Zero)){identity=new NativeFile();known=!h.IsInvalid&&GetFileInformationByHandle(h,out identity);}
   string key=identity.Volume+"-"+identity.IndexHigh+"-"+identity.IndexLow+"-"+identity.CreateHigh+"-"+identity.CreateLow;
   if(known&&identity.Links>1&&!hardLinks.Add(key))continue;if(!known)unreadable++;
   bool ordinary=known&&identity.Links==1&&((FileAttributes)identity.Attr&(FileAttributes.Offline|FileAttributes.ReparsePoint|FileAttributes.System|FileAttributes.ReadOnly|FileAttributes.Encrypted))==0;
   string caption=type;if(id==22&&type=="图片"){if(Core.Under(file.Path,Path.Combine(part.Path,"Group2")))caption="群图片";else if(Core.Under(file.Path,Path.Combine(part.Path,"C2C")))caption="好友图片";}if(id==22&&type=="视频"&&Group(file.Path)=="图片")caption="视频目录缩略图";
   var row=FileRow(file,"聊天附件","送回收站后，聊天中可能无法再打开。");row.MediaType=type;row.Category=product+" · "+caption;row.Account=known&&identity.Links>1?"硬链接共享（只读）":part.Account;row.Plan.ExpectedIdentity=key;if(!ordinary||part.Kind!=null||type=="语音辅助文件"||Group(file.Path)=="其他"){row.Plan=null;row.Detail=part.Kind!=null?"程序共享目录，仅盘点大小。可能含登录会话，不参与聊天清理。":!ordinary?"无法核定为可单独处理的普通文件，仅展示占用。":"媒体目录内的数据库或未知格式，仅展示占用。";}found.Add(row);
  }}return found;
 }
}
}