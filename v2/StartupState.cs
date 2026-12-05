using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.ServiceProcess;
using System.Threading;
using System.Xml.Linq;
using Microsoft.Win32;
namespace DiskKeeper {
partial class Desktop {
 const string UnknownStartup="无法确定 · 配置未读";
 sealed class TaskSwitch {public string Path;public bool Enabled;}
 const string RunRegistry=@"Software\Microsoft\Windows\CurrentVersion\Run";
 List<Finding> StartupInventory(CancellationToken ct){
  var list=StartupLinks().ToList();CollectLogin(list,ct);
  foreach(var svc in ServiceController.GetServices())using(svc){
   ct.ThrowIfCancellationRequested();var f=new Finding{Name=svc.DisplayName,Category="Windows 服务",Path=svc.ServiceName,StartupState=UnknownStartup,Detail="服务配置不可读。"};
   try{using(var key=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\"+svc.ServiceName)){
    if(key!=null){int mode=Convert.ToInt32(key.GetValue("Start",-1));bool delayed=Convert.ToInt32(key.GetValue("DelayedAutoStart",0))==1;bool trigger=key.GetSubKeyNames().Contains("TriggerInfo",StringComparer.OrdinalIgnoreCase);
     f.StartupState=mode==2?(delayed?"已启用 · 延迟自动":"已启用 · 开机自动"):mode==3?(trigger?"已启用 · 条件触发":"已启用 · 按需"):mode==4?"已禁用":mode==0||mode==1?"已启用 · 引导阶段":UnknownStartup;
     f.IconPath=LocalProgramPath(key.GetValue("ImagePath") as string);f.Detail="服务 "+svc.ServiceName+"，Start="+mode+"。"+(mode==3?"按需配置不会仅因开机就运行。":"")+" 服务启动方式请通过服务控制台管理。";try{f.RuntimeState=ServiceText(svc.Status);}catch(InvalidOperationException){f.RuntimeState="状态不可读";}
    }
   }}catch(System.Security.SecurityException){unreadable++;}catch(UnauthorizedAccessException){unreadable++;}catch(InvalidOperationException){unreadable++;}
   list.Add(f);
  }
  CollectTasks(list,ct);CollectPackageStartup(list,ct);return list;
 }
 static string ServiceText(ServiceControllerStatus state){
  switch(state){case ServiceControllerStatus.Running:return "正在运行";case ServiceControllerStatus.Stopped:return "已停止";case ServiceControllerStatus.Paused:return "已暂停";case ServiceControllerStatus.StartPending:return "启动中";case ServiceControllerStatus.StopPending:return "停止中";case ServiceControllerStatus.PausePending:return "暂停中";case ServiceControllerStatus.ContinuePending:return "恢复中";default:return "状态不可读";}
 }
 static dynamic Scheduler(){Type t=Type.GetTypeFromProgID("Schedule.Service",true);dynamic x=Activator.CreateInstance(t);x.Connect();return x;}
 static void ReleaseCom(object o){if(o!=null&&Marshal.IsComObject(o))Marshal.ReleaseComObject(o);}
 static bool OwnedTask(XElement xml,string path){
  if(path.StartsWith(@"\Microsoft\",StringComparison.OrdinalIgnoreCase))return false;
  var principal=xml.Descendants().FirstOrDefault(e=>e.Name.LocalName=="Principal");if(principal==null)return false;
  string user=(string)principal.Elements().FirstOrDefault(e=>e.Name.LocalName=="UserId");
  string level=(string)principal.Elements().FirstOrDefault(e=>e.Name.LocalName=="RunLevel");
  using(var identity=WindowsIdentity.GetCurrent())return level!="HighestAvailable"&&(String.Equals(user,identity.Name,StringComparison.OrdinalIgnoreCase)||String.Equals(user,identity.User.Value,StringComparison.OrdinalIgnoreCase));
 }
 static string TriggerName(string name){switch(name){case "BootTrigger":return "开机";case "LogonTrigger":return "登录";case "TimeTrigger":case "CalendarTrigger":return "定时";case "IdleTrigger":return "空闲";case "EventTrigger":return "事件";case "SessionStateChangeTrigger":return "会话变更";case "RegistrationTrigger":return "注册时";default:return "其他条件";}}
 void CollectTasks(List<Finding> list,CancellationToken ct){
  dynamic svc=null;try{svc=Scheduler();var todo=new Stack<string>();todo.Push(@"\");while(todo.Count>0){
   ct.ThrowIfCancellationRequested();dynamic folder=null,children=null,tasks=null;
   try{folder=svc.GetFolder(todo.Pop());children=folder.GetFolders(0);for(int i=1;i<=children.Count;i++){dynamic child=children[i];try{todo.Push((string)child.Path);}finally{ReleaseCom((object)child);}}
    tasks=folder.GetTasks(1);for(int i=1;i<=tasks.Count;i++){ct.ThrowIfCancellationRequested();dynamic t=tasks[i];try{
     string path=t.Path;var entry=new Finding{Name=t.Name,Category="计划任务",Path=path,StartupState=UnknownStartup,Detail="任务定义不可读取。"};list.Add(entry);
     try{bool enabled=t.Enabled;entry.StartupState=(enabled?"已启用":"已禁用")+" · 触发条件未读";XElement xml=XElement.Parse((string)t.Xml);var triggers=xml.Elements().FirstOrDefault(x=>x.Name.LocalName=="Triggers");
      var enabledTriggers=triggers==null?new string[0]:triggers.Elements().Where(x=>!x.Elements().Any(y=>y.Name.LocalName=="Enabled"&&(string)y=="false")).Select(x=>TriggerName(x.Name.LocalName)).Distinct().ToArray();
      string conditions=enabledTriggers.Length==0?"无启用触发器":String.Join(" / ",enabledTriggers);entry.StartupState=(enabled?"已启用":"已禁用")+" · "+conditions;
      entry.IconPath=LocalProgramPath((string)xml.Descendants().FirstOrDefault(x=>x.Name.LocalName=="Command"));bool owned=OwnedTask(xml,path);entry.Detail="任务计划程序："+entry.StartupState+"。执行还取决于电源、账户和其他任务条件。"+(owned?"可切换此用户任务。":(path.StartsWith(@"\Microsoft\",StringComparison.OrdinalIgnoreCase)?"Windows 命名空间中的系统任务，请在任务计划程序核对。":"此任务的主体或提升级别超出当前用户普通任务范围，请在任务计划程序核对。"));if(owned)entry.Value=new TaskSwitch{Path=path,Enabled=enabled};
     }catch(COMException){unreadable++;}catch(UnauthorizedAccessException){unreadable++;}
    }finally{ReleaseCom((object)t);}}
   }catch(COMException){unreadable++;}catch(UnauthorizedAccessException){unreadable++;}finally{ReleaseCom((object)tasks);ReleaseCom((object)children);ReleaseCom((object)folder);}
  }}catch(COMException){unreadable++;}catch(UnauthorizedAccessException){unreadable++;}finally{ReleaseCom((object)svc);}
 }
 void SetUserTask(TaskSwitch row,bool enable){
  dynamic svc=null,folder=null,task=null,check=null;try{
   svc=Scheduler();int pos=row.Path.LastIndexOf('\\');folder=svc.GetFolder(pos==0?@"\":row.Path.Substring(0,pos));string name=row.Path.Substring(pos+1);
   task=folder.GetTask(name);if(!OwnedTask(XElement.Parse((string)task.Xml),(string)task.Path)||(bool)task.Enabled!=row.Enabled)throw new IOException("任务资格或状态已变化，请重新扫描。");
   task.Enabled=enable;check=folder.GetTask(name);if((bool)check.Enabled!=enable)throw new IOException("系统未确认任务状态，请刷新后核对。");
  }finally{ReleaseCom((object)check);ReleaseCom((object)task);ReleaseCom((object)folder);ReleaseCom((object)svc);}
 }
}
}