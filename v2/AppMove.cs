using System;
using System.Text;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Windows.Forms;
using System.Drawing;
namespace DiskKeeper {
partial class Desktop {
 static string WinPS(string command,string package=null,string store=null,System.Threading.CancellationToken ct=default(System.Threading.CancellationToken)){
  string script="$ErrorActionPreference='Stop';[Console]::OutputEncoding=[Text.UTF8Encoding]::new($false);"+command;
  var info=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),"-NoProfile -NonInteractive -EncodedCommand "+Convert.ToBase64String(Encoding.Unicode.GetBytes(script))){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8};
  if(package!=null)info.EnvironmentVariables["DISKKEEPER_PACKAGE"]=package;if(store!=null)info.EnvironmentVariables["DISKKEEPER_STORE"]=store;
  using(var proc=Process.Start(info)){var errors=proc.StandardError.ReadToEndAsync();var stdout=proc.StandardOutput.ReadToEndAsync();while(!proc.WaitForExit(75)){if(ct.IsCancellationRequested){try{proc.Kill();}catch(InvalidOperationException){}proc.WaitForExit();ct.ThrowIfCancellationRequested();}}ct.ThrowIfCancellationRequested();string output=stdout.Result;if(proc.ExitCode!=0)throw new IOException(errors.Result);return output.Trim();}
 }
 static string[] Lines(string data){return data.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);}
}
}


