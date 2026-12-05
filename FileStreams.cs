using System;
using System.IO;
using System.Runtime.InteropServices;
namespace DiskKeeper {
static class FileStreams {
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct StreamInfo{public long Length;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=296)]public string Name;}
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr FindFirstStreamW(string name,int level,out StreamInfo stream,uint flags);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool FindNextStreamW(IntPtr handle,out StreamInfo stream);
 [DllImport("kernel32.dll")]static extern bool FindClose(IntPtr handle);
 public static void PlainData(string file){
  var attributes=File.GetAttributes(file);if((attributes&(FileAttributes.Encrypted|FileAttributes.Offline|FileAttributes.SparseFile|FileAttributes.ReparsePoint))!=0)throw new IOException("跳过加密、稀疏、离线或链接文件");
  StreamInfo item;IntPtr handle=FindFirstStreamW(file,0,out item,0);if(handle==new IntPtr(-1)){if(Marshal.GetLastWin32Error()==38)return;throw new IOException("无法核验文件数据流");}
  try{do{if(item.Name!="::$DATA")throw new IOException("含附加数据流，保留文件");}while(FindNextStreamW(handle,out item));if(Marshal.GetLastWin32Error()!=38)throw new IOException("无法读取全部数据流");}finally{FindClose(handle);}
 }
}
}
