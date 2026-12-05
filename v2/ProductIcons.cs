using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
namespace DiskKeeper {
partial class Desktop {
 readonly Dictionary<string,Installed> iconRegistrations=new Dictionary<string,Installed>(StringComparer.OrdinalIgnoreCase);
 readonly HashSet<string> realIcons=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 bool readIcons;
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern uint ExtractIconEx(string file,int index,IntPtr[] large,IntPtr[] small,uint count);
 [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr icon);
 static string IconProduct(string s){
  foreach(string name in SourceProducts)if(s.StartsWith(name,StringComparison.OrdinalIgnoreCase))return name;
  if(s.StartsWith("Chrome ",StringComparison.OrdinalIgnoreCase))return "Google Chrome";
  if(s.StartsWith("Edge ",StringComparison.OrdinalIgnoreCase))return "Microsoft Edge";
  return s;
 }
 Bitmap InstalledIcon(string product){
  if(!readIcons){foreach(var app in Installed.Read())if(!iconRegistrations.ContainsKey(app.Name))iconRegistrations.Add(app.Name,app);readIcons=true;}
  Installed a;if(!iconRegistrations.TryGetValue(product,out a)&&!(product=="QQ"&&iconRegistrations.TryGetValue("腾讯QQ",out a)))return null;
  string spec=(a.DisplayIcon??"").Trim();int index=0,comma=spec.LastIndexOf(',');
  if(comma>=0&&int.TryParse(spec.Substring(comma+1),out index))spec=spec.Substring(0,comma);
  string exe=product=="QQ"?"QQ.exe":product=="网易云音乐"?"cloudmusic.exe":product=="百度网盘"?"BaiduNetdisk.exe":null;
  foreach(string raw in new[]{spec,exe!=null&&!String.IsNullOrWhiteSpace(a.Location)?Path.Combine(a.Location,exe):null,product=="QQ"&&!String.IsNullOrWhiteSpace(a.Location)?Path.Combine(a.Location,"Bin","QQ.exe"):null}){
   if(String.IsNullOrWhiteSpace(raw))continue;
   try{var file=Environment.ExpandEnvironmentVariables(raw.Trim().Trim('"'));
    if(file.Length<3||file[1]!=':'||new DriveInfo(file.Substring(0,1)).DriveType!=DriveType.Fixed||!File.Exists(file))continue;
    var large=new IntPtr[1];try{if(ExtractIconEx(file,raw==spec?index:0,large,null,1)>0&&large[0]!=IntPtr.Zero){using(var icon=Icon.FromHandle(large[0]))return icon.ToBitmap();}}
    finally{if(large[0]!=IntPtr.Zero)DestroyIcon(large[0]);}
   }catch(IOException){}catch(UnauthorizedAccessException){}catch(ArgumentException){}
  }return null;
 }
}
}