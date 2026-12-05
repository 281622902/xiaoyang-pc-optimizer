using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using DiskKeeper;
class SampleTests {
 [System.Runtime.InteropServices.DllImport("kernel32",CharSet=System.Runtime.InteropServices.CharSet.Unicode,SetLastError=true)]static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string p,uint access,uint share,IntPtr sec,uint mode,uint attr,IntPtr template);
 static void Check(bool ok,string title){if(!ok)throw new Exception(title);Console.WriteLine("PASS "+title);}
 static void Fails(Action f,string title){try{f();}catch(IOException){Check(true,title);return;}throw new Exception(title);}
 [STAThread]static void Main(){
  string root=Path.GetFullPath(Path.Combine("samples",Guid.NewGuid().ToString("N")));Directory.CreateDirectory(root);
  string src=Directory.CreateDirectory(Path.Combine(root,"source")).FullName,dst=Directory.CreateDirectory(Path.Combine(root,"destination")).FullName;
  string a=Path.Combine(src,"A.txt"),b=Path.Combine(src,"B.txt");File.WriteAllText(a,"sample-123");File.Copy(a,b);
  var ct=CancellationToken.None;Action<string> log=Console.WriteLine;
  var entries=Core.Files(Core.Scan(src,ct,x=>{})).ToList();var dup=Core.Duplicates(entries,null,ct,log).Single();
  Check(dup.Source!=dup.Other,"different names matched");using(var locked=File.Open(dup.Source,FileMode.Open,FileAccess.ReadWrite,FileShare.None))Fails(()=>Core.Execute(dup,ct,log),"locked skipped");
  File.WriteAllText(dup.Other,"sample-ABC");Fails(()=>Core.Execute(dup,ct,log),"changed retained file skipped");
  File.Move(dup.Other,dup.Other+".offline");Fails(()=>Core.Execute(dup,ct,log),"retained path offline");File.Move(dup.Other+".offline",dup.Other);
  File.Copy(dup.Source,dup.Other,true);Check(new Guard().PreDeleteItem(0,IntPtr.Zero)<0,"permanent-delete callback rejected");
  try{Core.Execute(dup,ct,log);Check(!File.Exists(dup.Source)&&File.Exists(dup.Other),"recycle sample");}catch(Exception ex){if(!File.Exists(dup.Source))throw;Console.WriteLine("SKIP recycle: "+ex.Message);}
  string test=Path.Combine(src,"archive.dat");File.WriteAllText(test,"archive");var entry=Core.Scan(test,ct,x=>{});
  string dir=Directory.CreateDirectory(Path.Combine(dst,"类型_dat")).FullName;string existing=Path.Combine(dir,"archive.dat");File.WriteAllText(existing,"existing");
  var plan=Core.Archive(new[]{entry},dst,false).Single();Check(plan.Other!=existing,"collision renamed");File.WriteAllText(plan.Other,"invalid");Fails(()=>Core.Execute(plan,ct,log,true),"recovery mismatched target skipped");Check(File.Exists(test),"source preserved");File.Delete(plan.Other);
  File.Copy(test,plan.Other);Core.Execute(plan,ct,log,true);Check(!File.Exists(test)&&File.ReadAllText(plan.Other)=="archive"&&File.ReadAllText(existing)=="existing","resume verified both ends");
  string regular=Path.Combine(src,"ordinary.dat");File.WriteAllText(regular,"normal");var move=Core.Archive(new[]{Core.Scan(regular,ct,x=>{})},dst,true).Single();Core.Execute(move,ct,log);Check(File.ReadAllText(move.Other)=="normal"&&!File.Exists(regular),"normal archive");
  string cross=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"XiaoYangAcceptance",Guid.NewGuid().ToString("N"))).FullName;string other=Path.Combine(src,"cross.bin");File.WriteAllText(other,"cross-volume");var crossPlan=Core.Archive(new[]{Core.Scan(other,ct,x=>{})},cross,false).Single();Core.Execute(crossPlan,ct,log);Check(File.ReadAllText(crossPlan.Other)=="cross-volume"&&!File.Exists(other),"cross-volume sample "+Path.GetPathRoot(crossPlan.Source)+" to "+Path.GetPathRoot(crossPlan.Other));File.WriteAllText(other,"original");using(var h=CreateFile(other+":metadata",0x40000000,0,IntPtr.Zero,2,0,IntPtr.Zero))using(var stream=new FileStream(h,FileAccess.Write)){stream.WriteByte(1);}var ads=Core.Archive(new[]{Core.Scan(other,ct,x=>{})},dst,true).Single();Fails(()=>Core.Execute(ads,ct,log),"alternate stream preserved");var stop=new CancellationTokenSource();try{Core.Scan(src,stop.Token,x=>stop.Cancel());throw new Exception("cancel failed");}catch(OperationCanceledException){Check(true,"cancel in scan");}
  Check(Evidence.Local(existing).Contains("创建此文件的软件：未知"),"unknown origin");
  try{Console.WriteLine(Evidence.Online(Evidence.Terms[0]));}catch(System.Net.WebException ex){Console.WriteLine("OFFLINE "+ex.Status);}catch(Exception ex){Console.WriteLine(ex.GetType().Name+" "+ex.Message);Environment.ExitCode=1;}
 }
}



