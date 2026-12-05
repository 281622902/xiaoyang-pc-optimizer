using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Runtime.InteropServices;
namespace DiskKeeper {
partial class Desktop {
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern uint GetCompressedFileSizeW(string file,out uint high);
 static long Allocation(string path){uint high;uint low=GetCompressedFileSizeW(path,out high);return low==uint.MaxValue&&Marshal.GetLastWin32Error()!=0?-1:((long)high<<32)|low;}
 string DataFolder{get{return initial==null?Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"小杨电脑优化"):Path.Combine(initial,".小杨测试记录");}}
 string HistoryFile{get{return Path.Combine(DataFolder,"操作历史.txt");}}
 void SaveHistory(string line){Directory.CreateDirectory(Path.GetDirectoryName(HistoryFile));File.AppendAllText(HistoryFile,DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+" "+line+Environment.NewLine);}
}
}


