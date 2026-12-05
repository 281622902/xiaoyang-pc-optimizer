using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace DiskKeeper {
sealed class PopupRules:IDisposable {
 delegate bool Visitor(IntPtr h,IntPtr arg);
 [DllImport("user32")]static extern bool EnumWindows(Visitor visit,IntPtr arg);
 [DllImport("user32")]static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder s,int n);
 [DllImport("user32",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,StringBuilder s,int n);
 [DllImport("user32")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32")]static extern bool ShowWindowAsync(IntPtr h,int cmd);
 class Item {public IntPtr H;public string Exe,Title,Class;public int Pid;public string Key{get{return Exe+"\n"+Class+"\n"+Title;}}public override string ToString(){return Path.GetFileName(Exe)+"  ·  "+Title;}}
 readonly Timer timer=new Timer{Interval=3000};readonly Dictionary<string,Item> rules=new Dictionary<string,Item>();readonly Dictionary<IntPtr,Item> hidden=new Dictionary<IntPtr,Item>();readonly Action<string> record;
 public PopupRules(Action<string> log){record=log;timer.Tick+=(s,e)=>{foreach(var i in Windows())if(rules.ContainsKey(i.Key)&&ShowWindowAsync(i.H,0)){hidden[i.H]=i;record("隐藏已指定窗口 "+i);}};}
 static List<Item> Windows(){var list=new List<Item>();int self=Process.GetCurrentProcess().Id;EnumWindows(delegate(IntPtr h,IntPtr unused){if(!IsWindowVisible(h))return true;int pid;GetWindowThreadProcessId(h,out pid);if(pid==self)return true;var title=new StringBuilder(512);GetWindowText(h,title,512);if(title.Length==0)return true;var cls=new StringBuilder(128);GetClassName(h,cls,128);
  try{using(var p=Process.GetProcessById(pid)){string path=p.MainModule.FileName;if(Core.Under(path,Environment.GetFolderPath(Environment.SpecialFolder.Windows)))return true;list.Add(new Item{Pid=pid,H=h,Exe=path,Class=cls.ToString(),Title=title.ToString()});}}catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}catch(ArgumentException){}return true;},IntPtr.Zero);return list;}
 public void Show(Form owner){using(var f=new Form{Text="指定窗口拦截",Size=new Size(700,410),StartPosition=FormStartPosition.CenterParent}){
  var list=new ListBox{Dock=DockStyle.Fill,HorizontalScrollbar=true};var bar=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=52};f.Controls.Add(list);f.Controls.Add(bar);
  Action refresh=()=>{list.Items.Clear();list.Items.AddRange(Windows().Cast<object>().ToArray());};var reload=new Button{Text="重新读取",AutoSize=true};reload.Click+=(s,e)=>refresh();bar.Controls.Add(reload);
  var add=new Button{Text="拦截选中窗口",AutoSize=true};add.Click+=(s,e)=>{var i=list.SelectedItem as Item;if(i==null)return;if(MessageBox.Show("本次运行期间，隐藏此程序标题与窗口类型完全相同的窗口？\n"+i,"指定窗口拦截",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;rules[i.Key]=i;timer.Start();record("启用指定窗口规则："+i);};bar.Controls.Add(add);
  var stop=new Button{Text="全部停用并恢复显示",AutoSize=true};stop.Click+=(s,e)=>{Restore();refresh();};bar.Controls.Add(stop);refresh();f.ShowDialog(owner);}}
 void Restore(){timer.Stop();rules.Clear();foreach(var i in hidden.Values){int pid;GetWindowThreadProcessId(i.H,out pid);if(pid==i.Pid)ShowWindowAsync(i.H,4);}hidden.Clear();}
 public void Dispose(){Restore();timer.Dispose();}
}
}
