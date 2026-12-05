using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
namespace DiskKeeper {
partial class Desktop {
 sealed class BrowserCounts {public long Visits,Downloads;public bool Measured;}
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_open_v2(byte[] path,out IntPtr db,int flags,IntPtr vfs);
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_close(IntPtr db);
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_prepare_v2(IntPtr db,byte[] sql,int length,out IntPtr stmt,IntPtr tail);
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_step(IntPtr stmt);
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern long sqlite3_column_int64(IntPtr stmt,int column);
 [DllImport("winsqlite3.dll",CallingConvention=CallingConvention.Cdecl)]static extern int sqlite3_finalize(IntPtr stmt);
 static byte[] Utf8z(string text){return System.Text.Encoding.UTF8.GetBytes(text+"\0");}
 static long CountRows(IntPtr db,string sql){IntPtr stmt;int status=sqlite3_prepare_v2(db,Utf8z(sql),-1,out stmt,IntPtr.Zero);try{if(status!=0||sqlite3_step(stmt)!=100)throw new IOException("数据库版本或只读查询不适用");return sqlite3_column_int64(stmt,0);}finally{if(stmt!=IntPtr.Zero)sqlite3_finalize(stmt);}}
 static BrowserCounts CountBrowser(string path){
  Core.Safe(path);using(var guard=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
   foreach(string side in new[]{"-wal","-journal"}){var f=new FileInfo(path+side);if(f.Exists&&f.Length>0)throw new IOException("存在活动日志，请在浏览器关闭后重新统计");}
   IntPtr db;var uri=new Uri(path).AbsoluteUri+"?immutable=1";int status=sqlite3_open_v2(Utf8z(uri),out db,1|0x40,IntPtr.Zero);try{if(status!=0)throw new IOException("无法只读打开历史数据库");return new BrowserCounts{Visits=CountRows(db,"SELECT COUNT(*) FROM visits"),Downloads=CountRows(db,"SELECT COUNT(*) FROM downloads"),Measured=true};}finally{if(db!=IntPtr.Zero)sqlite3_close(db);}
  }
 }
 IEnumerable<Finding> BrowserHistoryRows(string scope,CancellationToken ct){
  string baseFolder=scope??Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
  foreach(var pair in new[]{new[]{"Google Chrome",@"Google\Chrome\User Data"},new[]{"Microsoft Edge",@"Microsoft\Edge\User Data"}}){
   string location=Path.Combine(baseFolder,pair[1]);if(!Directory.Exists(location))continue;string[] profiles;
   try{Core.Safe(location);profiles=Directory.GetDirectories(location);}catch(IOException){unreadable++;continue;}catch(UnauthorizedAccessException){unreadable++;continue;}
   foreach(var dir in profiles){ct.ThrowIfCancellationRequested();var path=Path.Combine(dir,"History");if(!File.Exists(path))continue;var f=new Finding{Name=pair[0]+" · "+Path.GetFileName(dir),Category="浏览器隐私",Path=path,Size=-1};try{var counts=CountBrowser(path);f.Value=counts;f.Detail="浏览记录 "+counts.Visits+" 条 · 下载记录 "+counts.Downloads+" 条。清理请使用浏览器自己的设置。";}catch(Exception ex){if(!(ex is IOException||ex is UnauthorizedAccessException||ex is DllNotFoundException||ex is EntryPointNotFoundException))throw;unreadable++;f.Value=new BrowserCounts();f.Detail="条数未核实："+ex.Message;}yield return f;}
  }
 }
 static readonly string[] PrivacyGroups={"Windows 运行痕迹","软件使用痕迹","浏览器记录","高危隐私"};
 static string PrivacyGroup(Finding f){return f.Value is BrowserCounts?"浏览器记录":f.Category=="跳转列表"?"软件使用痕迹":"Windows 运行痕迹";}
 static long PrivacyCount(IEnumerable<Finding> rows){return rows.Sum(f=>f.Value is BrowserCounts?((BrowserCounts)f.Value).Visits+((BrowserCounts)f.Value).Downloads:1L);}
}
}